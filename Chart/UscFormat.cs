using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace OpenSekaiTraceTool
{
    /// <summary>USC（Universal Sekai Chart）读写。算法按 WebSekai / Next-SEKAI 公开实现移植。</summary>
    public static class UscFormat
    {
        // 音符类型表：(category, noteBaseType)
        private static readonly (int cat, int type) Tap = (0, 1);
        private static readonly (int cat, int type) Flick = (3, 3);
        private static readonly (int cat, int type) Trace = (4, 11);
        private static readonly (int cat, int type) TraceFlick = (8, 4);
        private static readonly (int cat, int type) Start = (1, 2);
        private static readonly (int cat, int type) TraceStart = (6, 8);
        private static readonly (int cat, int type) HiddenStart = (7, 9);
        private static readonly (int cat, int type) Step = (2, 5);
        private static readonly (int cat, int type) HiddenStep = (13, 6);
        private static readonly (int cat, int type) End = (1, 1);
        private static readonly (int cat, int type) FlickEnd = (3, 3);
        private static readonly (int cat, int type) TraceEnd = (4, 11);
        private static readonly (int cat, int type) TraceFlickEnd = (8, 4);
        private static readonly (int cat, int type) HiddenEnd = (5, 12);
        private static readonly (int cat, int type) GuideStart = (9, 10);
        private static readonly (int cat, int type) GuideStep = (11, 14);
        private static readonly (int cat, int type) GuideEnd = (9, 13);

        private static double Beat(int ticks) => Math.Round(ticks / (double)ChartScore.TicksPerBeat, 9);
        private static int Tick(double beat) => (int)Math.Round(beat * ChartScore.TicksPerBeat);

        // ---------------------------------------------------------------- 导出
        public static void Save(string path, ChartScore score, ChartMeta meta)
        {
            var objects = new JsonArray();
            var warn = new List<string>();

            // BPM
            var bpms = score.Events.Where(e => e.EventType == 0).OrderBy(e => e.Ticks).ToList();
            if (bpms.Count == 0) bpms.Add(new ChartEvent { Ticks = 0, EventType = 0, ChangeValue = "120" });
            if (bpms[0].Ticks > 0) bpms.Insert(0, new ChartEvent { Ticks = 0, EventType = 0, ChangeValue = bpms[0].ChangeValue });
            foreach (var b in bpms)
                objects.Add(new JsonObject { ["type"] = "bpm", ["beat"] = Beat(b.Ticks), ["bpm"] = Num(b.ChangeValue) });

            // 变速组（按 speedRatio 分组）
            var speeds = new List<double> { 1 };
            int GroupIndex(double s)
            {
                int i = speeds.FindIndex(x => Math.Abs(x - s) < 1e-9);
                if (i < 0) { speeds.Add(s); i = speeds.Count - 1; }
                return i;
            }
            var tsEvents = score.Events.Where(e => e.EventType == 1).OrderBy(e => e.Ticks).ToList();
            if (score.Events.Any(e => e.EventType == 3 && e.ChangeValue != "4/4")) warn.Add(L.T("cv2_w_sig"));
            if (score.Events.Any(e => e.EventType == 2 && Num(e.ChangeValue) != 1)) warn.Add(L.T("cv2_w_vol"));

            // 先把所有音符号进 speed 组
            var noteGroup = new Dictionary<ChartNote, int>();
            foreach (var n in score.Notes) noteGroup[n] = GroupIndex(n.SpeedRatio <= 0 ? 1 : n.SpeedRatio);

            // 音符
            var byId = score.Notes.ToDictionary(n => n.Id);
            foreach (var n in score.Notes.OrderBy(n => n.Ticks).ThenBy(n => n.Id))
            {
                if (n.PreviousConnectionId != -1) continue;
                if (n.NextConnectionId == -1)
                {
                    if (n.NoteBaseType != 1 && n.NoteBaseType != 3 && n.NoteBaseType != 4 && n.NoteBaseType != 11
                        && !IsHiddenNote(n) && n.NoteBaseType != 5)
                    { warn.Add(L.T("cv2_w_single", n.Id, n.NoteBaseType)); continue; }
                    var o = new JsonObject
                    {
                        ["type"] = "single",
                        ["beat"] = Beat(n.Ticks),
                        ["timeScaleGroup"] = noteGroup[n],
                        ["lane"] = LaneOf(n),
                        ["size"] = SizeOf(n),
                        ["trace"] = IsTrace(n),
                        ["critical"] = n.Type == 1
                    };
                    if (IsHiddenNote(n)) o["hidden"] = true;
                    else if (IsFlick(n)) o["direction"] = DirName(n.Direction);
                    objects.Add(o);
                    continue;
                }

                // 组成长条链
                var chain = new List<ChartNote> { n };
                var cur = n;
                int guard = 0;
                while (cur.NextConnectionId != -1)
                {
                    if (!byId.TryGetValue(cur.NextConnectionId, out var nx)) break;
                    chain.Add(nx); cur = nx;
                    if (++guard > 10000) break;
                }
                objects.Add(BuildSlide(chain, noteGroup, warn));
            }

            // 时间变速组
            for (int i = 0; i < speeds.Count; i++)
            {
                var changes = new JsonArray();
                if (i > 0 || tsEvents.Count > 0)
                {
                    foreach (var e in tsEvents)
                        changes.Add(new JsonObject { ["beat"] = Beat(e.Ticks), ["timeScale"] = Math.Round(Num(e.ChangeValue) * speeds[i], 9) });
                }
                if (speeds[i] != 1 && !tsEvents.Any(e => e.Ticks == 0))
                    changes.Insert(0, new JsonObject { ["beat"] = 0, ["timeScale"] = speeds[i] });
                objects.Add(new JsonObject { ["type"] = "timeScaleGroup", ["changes"] = changes });
            }

            var root = new JsonObject
            {
                ["usc"] = new JsonObject
                {
                    ["objects"] = objects,
                    ["offset"] = Math.Round(meta.OffsetMs / 1000.0, 9)
                },
                ["version"] = 2
            };
            File.WriteAllText(path, root.ToJsonString(), new UTF8Encoding(false));
            Warnings = warn;
        }

        public static List<string> Warnings = new();

        private static JsonObject BuildSlide(List<ChartNote> chain, Dictionary<ChartNote, int> groups, List<string> warn)
        {
            var start = chain[0];
            bool guide = start.NoteBaseType == 10;
            bool crit = start.Type == 1;
            int g = groups[start];

            if (!guide)
            {
                int last = chain.Count - 1;
                for (int i = 0; i < chain.Count; i++)
                {
                    int t = chain[i].NoteBaseType;
                    bool ok = i == 0 ? (t == 2 || t == 8 || t == 9)
                            : i == last ? (t == 1 || t == 3 || t == 4 || t == 11 || t == 12)
                            : (t == 5 || t == 6);
                    if (!ok) warn.Add(L.T("cv2_w_slide", chain[i].Id, t));
                }
            }

            var conns = new JsonArray();
            if (guide)
            {
                var mid = new JsonArray();
                foreach (var c in chain)
                    mid.Add(new JsonObject
                    {
                        ["beat"] = Beat(c.Ticks),
                        ["timeScaleGroup"] = groups[c],
                        ["lane"] = LaneOf(c),
                        ["size"] = SizeOf(c),
                        ["ease"] = EaseName(c.NoteLineType),
                        ["critical"] = c.Type == 1,
                        ["category"] = c.Category
                    });
                return new JsonObject
                {
                    ["type"] = "guide",
                    ["color"] = crit ? "yellow" : "green",
                    ["fade"] = "out",
                    ["midpoints"] = mid
                };
            }

            int lastIdx = chain.Count - 1;
            for (int i = 0; i < chain.Count; i++)
            {
                var c = chain[i];
                var node = new JsonObject
                {
                    ["beat"] = Beat(c.Ticks),
                    ["timeScaleGroup"] = groups[c],
                    ["lane"] = LaneOf(c),
                    ["size"] = SizeOf(c)
                };
                if (IsHiddenNote(c)) node["hidden"] = true;
                if (i == 0)
                {
                    node["type"] = "start";
                    node["judgeType"] = IsTrace(c) ? "trace" : "normal";
                    node["critical"] = c.Type == 1 || crit;
                    node["ease"] = EaseName(c.NoteLineType);
                    if (c.NoteBaseType == 9) { node["type"] = "start"; node["judgeType"] = "none"; }
                    conns.Add(node);
                }
                else if (i == lastIdx)
                {
                    node["type"] = "end";
                    node["judgeType"] = IsTrace(c) ? "trace" : "normal";
                    node["critical"] = c.Type == 1 || crit;
                    if (IsFlick(c)) node["direction"] = DirName(c.Direction);
                    if (c.NoteBaseType == 12) node["judgeType"] = "none";
                    conns.Add(node);
                }
                else
                {
                    if (c.IsSkip)
                    {
                        conns.Add(new JsonObject
                        {
                            ["type"] = "attach",
                            ["beat"] = Beat(c.Ticks),
                            ["timeScaleGroup"] = groups[c],
                            ["critical"] = crit,
                            ["lane"] = LaneOf(c),
                            ["size"] = SizeOf(c)
                        });
                    }
                    else
                    {
                        node["type"] = "tick";
                        node["critical"] = crit;
                        node["ease"] = EaseName(c.NoteLineType);
                        conns.Add(node);
                    }
                }
            }
            return new JsonObject
            {
                ["type"] = "slide",
                ["critical"] = crit,
                ["connections"] = conns
            };
        }

        private static double LaneOf(ChartNote n) => Math.Round(n.LaneStart - ChartScore.LaneCount / 2.0 + n.LaneWidth / 2.0, 9);
        private static double SizeOf(ChartNote n) => Math.Round(n.LaneWidth / 2.0, 9);
        private static bool IsTrace(ChartNote n) => n.NoteBaseType == 4 || n.NoteBaseType == 8 || n.NoteBaseType == 11;
        private static bool IsFlick(ChartNote n) => n.NoteBaseType == 3 || n.NoteBaseType == 4;
        private static bool IsHiddenNote(ChartNote n) => n.NoteBaseType == 6 || n.NoteBaseType == 9 || n.NoteBaseType == 12;
        private static string DirName(int d) => d == 1 ? "left" : d == 2 ? "right" : "up";
        private static string EaseName(int t) => t == 1 ? "out" : t == 2 ? "in" : "linear";
        private static double Num(string s) => double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : 0;

        // ---------------------------------------------------------------- 导入
        private class UNode
        {
            public double Beat, Left, Size;
            public int Group;
            public string NoteType = "default";   // default / trace / anchor / damage / forceTick / forceNonTick
            public bool IsCritical, IsAttached, IsSeparator, IsFake;
            public int Cat;
            public string Flick = "none";
            public string Ease = "linear";
            public string ConnectorType = "active";  // active / guide / damage / fake
            public bool ConnectorCritical;
            public int Id;
        }

        public static void Load(string path, out ChartScore score, out ChartMeta meta)
        {
            var root = JsonNode.Parse(File.ReadAllText(path, Encoding.UTF8)) as JsonObject ?? throw new Exception(L.T("cv2_err_badjson"));
            var obj = root["usc"] as JsonObject ?? root;
            int ver = ChartScore.GetInt(root, "version", 1);
            if (ver != 1 && ver != 2) throw new Exception(L.T("cv2_err_uscversion", ver));
            if (obj["objects"] is not JsonArray objects) throw new Exception(L.T("cv2_err_badusc"));

            var warn = new List<string>();
            meta = new ChartMeta { OffsetMs = ChartScore.GetDouble(obj, "offset") * 1000, Title = Path.GetFileNameWithoutExtension(path) };

            var bpms = new List<(double beat, double bpm)>();
            var groups = new List<List<(double beat, double timeScale)>>();
            var slides = new List<List<UNode>>();
            foreach (var it in objects)
            {
                if (it is not JsonObject o) continue;
                string type = o["type"]?.GetValue<string>() ?? "";
                switch (type)
                {
                    case "bpm":
                        bpms.Add((D(o, "beat"), D(o, "bpm")));
                        break;
                    case "timeScale":
                        if (groups.Count == 0) groups.Add(new());
                        groups[0].Add((D(o, "beat"), D(o, "timeScale")));
                        break;
                    case "timeScaleGroup":
                    {
                        var g = new List<(double, double)>();
                        if (o["changes"] is JsonArray ch)
                            foreach (var c in ch)
                                if (c is JsonObject co) g.Add((D(co, "beat"), D(co, "timeScale")));
                        groups.Add(g);
                        break;
                    }
                    case "single":
                    {
                        var n = new UNode
                        {
                            Beat = D(o, "beat"),
                            Left = D(o, "lane") - D(o, "size"),
                            Size = D(o, "size") * 2,
                            Group = GroupOf(o, groups.Count),
                            NoteType = (o["hidden"]?.GetValue<bool>() ?? false) ? "anchor"
                                     : (o["trace"]?.GetValue<bool>() ?? false) ? "trace" : "default",
                            IsCritical = o["critical"]?.GetValue<bool>() ?? false,
                            Flick = FlickOf(o["direction"]?.GetValue<string>())
                        };
                        slides.Add(new List<UNode> { n });
                        break;
                    }
                    case "damage":
                    {
                        warn.Add(L.T("cv2_w_damage"));
                        break;
                    }
                    case "slide":
                    {
                        if (o["connections"] is not JsonArray conns || conns.Count < 2) throw new Exception(L.T("cv2_err_badslide"));
                        bool crit = o["critical"]?.GetValue<bool>() ?? false;
                        bool active = o["active"]?.GetValue<bool>() ?? true;
                        var list = new List<UNode>();
                        int last = conns.Count - 1;
                        for (int i = 0; i < conns.Count; i++)
                        {
                            if (conns[i] is not JsonObject c) continue;
                            string ct = c["type"]?.GetValue<string>() ?? "";
                            bool isAttach = ct == "attach";
                            string jt = c["judgeType"]?.GetValue<string>() ?? ((c["trace"]?.GetValue<bool>() ?? false) ? "trace" : "normal");
                            string noteType = ct switch
                            {
                                "start" or "end" => jt == "trace" ? "trace" : jt == "none" ? "anchor" : "default",
                                "ignore" => "anchor",
                                "tick" => (c["trace"]?.GetValue<bool>() ?? false) ? "trace" : (ver == 2 && c["critical"] is null ? "anchor" : "default"),
                                "attach" => (ver == 2 && c["critical"] is null) ? "anchor" : "default",
                                _ => "default"
                            };
                            if (c["hidden"]?.GetValue<bool>() ?? false) noteType = "anchor";
                            var n = new UNode
                            {
                                Beat = D(c, "beat"),
                                Left = isAttach && c["lane"] is null ? 0 : D(c, "lane") - D(c, "size"),
                                Size = isAttach && c["lane"] is null ? 0 : D(c, "size") * 2,
                                Group = GroupOf(c, groups.Count),
                                NoteType = noteType,
                                IsAttached = isAttach,
                                IsCritical = c["critical"] is JsonValue cv && cv.TryGetValue<bool>(out var cb) ? cb : crit,
                                Flick = ct == "end" ? FlickOf(c["direction"]?.GetValue<string>()) : "none",
                                ConnectorType = active ? "active" : "guide",
                                ConnectorCritical = crit,
                                IsSeparator = !active && i < last,
                                Ease = (ct == "end" || isAttach) ? "linear" : EaseOf(c["ease"]?.GetValue<string>())
                            };
                            list.Add(n);
                        }
                        slides.Add(list);
                        break;
                    }
                    case "guide":
                    {
                        if (o["midpoints"] is not JsonArray mids || mids.Count < 2) throw new Exception(L.T("cv2_err_badguide"));
                        bool yellow = (o["color"]?.GetValue<string>() ?? "green") == "yellow";
                        var list = new List<UNode>();
                        foreach (var m in mids)
                        {
                            if (m is not JsonObject mo) continue;
                            list.Add(new UNode
                            {
                                Beat = D(mo, "beat"),
                                Left = D(mo, "lane") - D(mo, "size"),
                                Size = D(mo, "size") * 2,
                                Group = GroupOf(mo, groups.Count),
                                NoteType = "anchor",
                                ConnectorType = "guide",
                                ConnectorCritical = yellow,
                                IsCritical = mo["critical"]?.GetValue<bool>() ?? yellow,
                                Cat = ChartScore.GetInt(mo, "category"),
                                Ease = EaseOf(mo["ease"]?.GetValue<string>())
                            });
                        }
                        slides.Add(list);
                        break;
                    }
                    default:
                        warn.Add(L.T("cv2_w_unknown", type));
                        break;
                }
            }
            if (bpms.Count == 0) throw new Exception(L.T("cv2_err_nobpm"));
            if (groups.Count == 0) groups.Add(new());

            // ---- 转成 MusicScore ----
            var result = new ChartScore();
            int nextId = 1;
            bpms.Sort((a, b) => a.beat.CompareTo(b.beat));
            if (bpms[0].beat > 0) bpms.Insert(0, (0, bpms[0].bpm));
            foreach (var (beat, bpm) in bpms)
                result.Events.Add(new ChartEvent { Id = nextId++, Ticks = Tick(beat), EventType = 0, ChangeValue = Fmt(bpm) });
            result.Events.Add(new ChartEvent { Id = nextId++, Ticks = 0, EventType = 3, ChangeValue = "4/4" });

            // 主变速组 = 音符最多的组
            var counts = new int[groups.Count];
            foreach (var s in slides) foreach (var n in s) counts[Math.Clamp(n.Group, 0, groups.Count - 1)]++;
            int main = 0;
            for (int i = 1; i < counts.Length; i++) if (counts[i] > counts[main]) main = i;
            foreach (var (beat, ts) in groups[main].OrderBy(x => x.beat))
                if (beat >= 0) result.Events.Add(new ChartEvent { Id = nextId++, Ticks = Tick(beat), EventType = 1, ChangeValue = Fmt(ts) });

            var allSegs = new List<List<ChartNote>>();
            foreach (var slide in slides)
            {
                if (slide.Count == 1)
                {
                    var n = slide[0];
                    if (n.Beat < 0 || n.IsFake) { warn.Add(L.T("cv2_w_skipnote")); continue; }
                    if (n.NoteType == "anchor")
                    {
                        var an = MakeNote(ref nextId, n, HiddenStep, warn);
                        if (an != null)
                        {
                            an.NoteLineType = 0;
                            allSegs.Add(new List<ChartNote> { an });
                        }
                        continue;
                    }
                    var single = MakeNote(ref nextId, n, SingleType(n), warn);
                    if (single == null) continue;
                    allSegs.Add(new List<ChartNote> { single });
                    continue;
                }
                Interpolate(slide);
                // 按 connectorType 切段
                int from = 0;
                for (int i = 1; i <= slide.Count; i++)
                {
                    if (i < slide.Count && !slide[i].IsSeparator) continue;
                    var seg = slide.GetRange(from, i - from);
                    from = i;
                    if (seg.Count < 2) continue;
                    string kind = seg[0].ConnectorType;
                    if (kind == "active") BuildActiveChain(seg, ref nextId, result, allSegs, warn);
                    else if (kind == "guide") BuildGuideChain(seg, ref nextId, allSegs);
                    else warn.Add(L.T("cv2_w_fakeseg"));
                }
            }

            // 连接关系
            foreach (var seg in allSegs)
            {
                for (int i = 0; i < seg.Count; i++)
                {
                    seg[i].PreviousConnectionId = i == 0 ? -1 : seg[i - 1].Id;
                    seg[i].NextConnectionId = i == seg.Count - 1 ? -1 : seg[i + 1].Id;
                    result.Notes.Add(seg[i]);
                }
            }
            result.Notes = result.Notes.OrderBy(n => n.Ticks).ThenBy(n => n.Id).ToList();
            result.TicksMax = result.Notes.Count == 0 ? 0 : result.Notes.Max(n => n.Ticks);
            score = result;
            Warnings = warn;
        }

        private static void BuildActiveChain(List<UNode> seg, ref int nextId, ChartScore result, List<List<ChartNote>> allSegs, List<string> warn)
        {
            var start = seg[0];
            var end = seg[^1];
            bool crit = start.ConnectorCritical;
            var chain = new List<ChartNote>();

            bool badStart = IsAnchorLike(start);
            var s = MakeNote(ref nextId, start, badStart ? HiddenStart : (start.NoteType == "trace" ? TraceStart : Start), warn, crit);
            if (s == null) return;
            s.NoteLineType = EaseCode(start.Ease);
            chain.Add(s);

            for (int i = 1; i < seg.Count - 1; i++)
            {
                var m = seg[i];
                if (m.IsAttached && IsAnchorLike(m)) continue;
                var mid = MakeNote(ref nextId, m, IsAnchorLike(m) ? HiddenStep : Step, warn, crit);
                if (mid == null) continue;
                mid.IsSkip = m.IsAttached;
                mid.NoteLineType = mid.IsSkip ? 0 : EaseCode(m.Ease);
                chain.Add(mid);
            }

            bool flick = end.Flick != "none";
            var tailTuple = IsAnchorLike(end) ? HiddenEnd : end.NoteType == "trace" ? (flick ? TraceFlickEnd : TraceEnd) : (flick ? FlickEnd : End);
            var e = MakeNote(ref nextId, end, tailTuple, warn, crit || end.IsCritical);
            if (e == null) return;
            e.NoteLineType = EaseCode(end.Ease);
            if (flick && !IsAnchorLike(end)) e.Direction = DirCode(end.Flick);
            chain.Add(e);
            allSegs.Add(chain);
        }

        private static void BuildGuideChain(List<UNode> seg, ref int nextId, List<List<ChartNote>> allSegs)
        {
            bool crit = seg[0].ConnectorCritical;
            var chain = new List<ChartNote>();
            for (int i = 0; i < seg.Count; i++)
            {
                var tuple = i == 0 ? GuideStart : i == seg.Count - 1 ? GuideEnd : GuideStep;
                if (seg[i].Cat == 9 || seg[i].Cat == 10) tuple = (seg[i].Cat, tuple.Item2);
                var n = MakeNote(ref nextId, seg[i], tuple, new List<string>(), seg[i].IsCritical);
                if (n == null) continue;
                n.IsSkip = seg[i].IsAttached;
                n.NoteLineType = n.IsSkip || i == seg.Count - 1 ? 0 : EaseCode(seg[i].Ease);
                chain.Add(n);
            }
            if (chain.Count >= 2) allSegs.Add(chain);
        }

        private static ChartNote MakeNote(ref int id, UNode u, (int cat, int type) tuple, List<string> warn, bool critical = false)
        {
            if (u.Beat < 0) return null;
            double g = u.Left + ChartScore.LaneCount / 2.0;
            double e = g + u.Size;
            int ls = (int)Math.Round(g);
            int le = (int)Math.Round(e) - 1;
            if (ls < 0 || le > ChartScore.LaneCount - 1)
            {
                warn.Add(L.T("cv2_w_outlane"));
                ls = Math.Clamp(ls, 0, ChartScore.LaneCount - 1);
                le = Math.Clamp(le, ls, ChartScore.LaneCount - 1);
            }
            if (le < ls) le = ls;
            return new ChartNote
            {
                Id = id++,
                Ticks = Tick(u.Beat),
                LaneStart = ls,
                LaneEnd = le,
                Category = tuple.cat,
                NoteBaseType = tuple.type,
                Type = (u.IsCritical || critical) ? 1 : 0,
                Direction = u.Flick != "none" ? DirCode(u.Flick) : 0,
                SpeedRatio = 1
            };
        }

        private static (int, int) SingleType(UNode n)
        {
            bool flick = n.Flick != "none";
            if (n.NoteType == "trace") return flick ? TraceFlick : Trace;
            return flick ? Flick : Tap;
        }

        private static bool IsAnchorLike(UNode n) => n.NoteType == "anchor" || n.NoteType == "damage" || n.IsFake;

        /// <summary>把 attach 节点的位置按缓动插值出来</summary>
        private static void Interpolate(List<UNode> list)
        {
            for (int i = 1; i < list.Count - 1; i++)
            {
                if (!list[i].IsAttached || list[i].Size > 0) continue;
                int head = i - 1;
                int tail = i + 1;
                var h = list[head];
                var t = list[tail];
                double p = h.Beat == t.Beat ? 0.5 : (list[i].Beat - h.Beat) / (t.Beat - h.Beat);
                double k = EaseValue(h.Ease, p);
                list[i].Left = h.Left + (t.Left - h.Left) * k;
                list[i].Size = h.Size + (t.Size - h.Size) * k;
            }
        }

        private static double EaseValue(string ease, double t) => ease switch
        {
            "in" => t * t,
            "out" => 1 - (1 - t) * (1 - t),
            "inOut" => t < 0.5 ? 2 * t * t : 1 - (-2 * t + 2) * (-2 * t + 2) / 2,
            "outIn" => t < 0.5 ? 0.5 - 0.5 * (1 - 2 * t) * (1 - 2 * t) : 0.5 + 0.5 * (2 * t - 1) * (2 * t - 1),
            "none" => 0,
            _ => t
        };

        private static int EaseCode(string ease) => ease switch { "in" => 2, "out" => 1, _ => 0 };
        private static int DirCode(string d) => d switch { "upLeft" => 1, "upRight" => 2, _ => 0 };
        private static string FlickOf(string d) => d switch { "left" => "upLeft", "right" => "upRight", "up" => "up", _ => "none" };
        private static string EaseOf(string e) => e switch { "in" => "in", "out" => "out", "inOut" => "inOut", "outIn" => "outIn", "none" => "none", _ => "linear" };

        private static int GroupOf(JsonObject o, int count)
        {
            int g = ChartScore.GetInt(o, "timeScaleGroup");
            return count == 0 ? 0 : Math.Clamp(g, 0, count - 1);
        }

        private static double D(JsonObject o, string key) => ChartScore.GetDouble(o, key);

        private static string Fmt(double v) => (Math.Abs(v - Math.Round(v)) < 1e-9 ? ((long)Math.Round(v)).ToString() : v.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture));
    }
}






