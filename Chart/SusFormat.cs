using System.Globalization;
using System.Text;

namespace OpenSekaiTraceTool
{
    /// <summary>SUS 谱面读写（PJSK 常用的 Ched / WebSekai 格式）。算法按 WebSekai 公开实现移植。</summary>
    public static class SusFormat
    {
        private const int TPB = 480;
        private const int UnitMeasure = 1920; // 4/4 一小节

        public static List<string> Warnings = new();

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private static string N(double v)
        {
            if (Math.Abs(v - Math.Round(v)) < 1e-9) return ((long)Math.Round(v)).ToString(Inv);
            return v.ToString("0.#######", Inv);
        }

        // ===================================================== 导出
        private class Lane
        {
            public int Bar;
            public string Channel = "";
            public SortedDictionary<int, string> Values = new();
            public SortedDictionary<int, double> Speeds = new();
        }

        public static void Save(string path, ChartScore score, ChartMeta meta)
        {
            var warn = new List<string>();
            var lines = new List<string>();

            // ---- 小节 ----
            int maxTick = score.Notes.Count > 0 ? score.Notes.Max(n => n.Ticks) : 0;
            foreach (var e in score.Events) maxTick = Math.Max(maxTick, e.Ticks);

            var sigs = score.Events.Where(e => e.EventType == 3).OrderBy(e => e.Ticks).ToList();
            var bars = new List<(int tick, int len)>();
            int f = 0, m = UnitMeasure, li = 0;
            while (f <= maxTick)
            {
                while (li < sigs.Count && sigs[li].Ticks <= f)
                {
                    var e = sigs[li++];
                    if (e.Ticks != f) warn.Add(L.T("cv2_w_sigat"));
                    var parts = e.ChangeValue.Split('/');
                    double s1 = ParseD(parts[0], 4), i1 = parts.Length > 1 ? ParseD(parts[1], 4) : 4;
                    int mm = (int)Math.Round(UnitMeasure * s1 / i1);
                    if (mm < 1) mm = UnitMeasure;
                    m = mm;
                }
                bars.Add((f, m));
                f += m;
                if (bars.Count > 1000) { warn.Add(L.T("cv2_w_bars")); break; }
            }
            if (bars.Count == 0) bars.Add((0, UnitMeasure));

            // ---- 头部 ----
            lines.Add($"#TITLE \"{Clean(meta.Title, warn)}\"");
            lines.Add($"#DESIGNER \"{Clean(meta.Artist, warn)}\"");
            lines.Add($"#WAVEOFFSET {N(-meta.OffsetMs / 1000.0)}");
            lines.Add("#REQUEST \"ticks_per_beat 480\"");
            lines.Add("");
            for (int i = 0; i < bars.Count; i++)
                if (i == 0 || bars[i].len != bars[i - 1].len)
                    lines.Add($"#{i:000}02: {N(bars[i].len / (double)TPB)}");

            // ---- 放置器 ----
            var lanes = new List<Lane>();
            var laneMap = new Dictionary<string, Lane>();

            (int bar, int off) BarOf(int tick)
            {
                int lo = 0, hi = bars.Count - 1;
                while (lo < hi)
                {
                    int mid = (lo + hi + 1) / 2;
                    if (bars[mid].tick <= tick) lo = mid; else hi = mid - 1;
                }
                return (lo, tick - bars[lo].tick);
            }

            void Place(int tick, string channel, string value, double speed = 1)
            {
                var (bar, off) = BarOf(tick);
                string baseKey = bar + ":" + channel;
                string key = baseKey;
                int suffix = 0;
                Lane lane;
                while (laneMap.TryGetValue(key, out lane) &&
                       lane.Values.TryGetValue(off, out var exist) &&
                       !(exist == value && Math.Abs(lane.Speeds[off] - speed) < 1e-9))
                {
                    key = baseKey + ":" + (++suffix);
                    if (suffix > 40) { warn.Add(L.T("cv2_w_toomany")); return; }
                }
                if (!laneMap.TryGetValue(key, out lane))
                {
                    lane = new Lane { Bar = bar, Channel = channel };
                    laneMap[key] = lane;
                    lanes.Add(lane);
                }
                lane.Values[off] = value;
                lane.Speeds[off] = speed;
            }

            // ---- BPM ----
            var bpmEvents = score.Events.Where(e => e.EventType == 0).OrderBy(e => e.Ticks).ToList();
            if (bpmEvents.Count == 0) bpmEvents.Add(new ChartEvent { Ticks = 0, EventType = 0, ChangeValue = "120" });
            if (bpmEvents[0].Ticks != 0)
                bpmEvents.Insert(0, new ChartEvent { Ticks = 0, EventType = 0, ChangeValue = bpmEvents[0].ChangeValue });

            var bpmIds = new Dictionary<double, string>();
            foreach (var e in bpmEvents)
            {
                double v = ParseD(e.ChangeValue, 120);
                if (!bpmIds.TryGetValue(v, out var id))
                {
                    if (bpmIds.Count >= 1295) { warn.Add(L.T("cv2_w_bpm")); continue; }
                    id = B36(bpmIds.Count + 1, 2);
                    bpmIds[v] = id;
                    lines.Add($"#BPM{id}: {N(v)}");
                }
                Place(e.Ticks, "08", id);
            }

            // ---- 变速 / 音量 ----
            var ts = score.Events.Where(e => e.EventType == 1).OrderBy(e => e.Ticks).ToList();
            if (ts.Count > 0)
            {
                var segs = ts.Select(e =>
                {
                    var (bar, off) = BarOf(e.Ticks);
                    return $"{bar}'{off}:{N(ParseD(e.ChangeValue, 1))}";
                });
                lines.Add($"#TIL00: \"{string.Join(", ", segs)}\"");
                lines.Add("#HISPEED 00");
                lines.Add("#MEASUREHS 00");
            }
            var vol = score.Events.Where(e => e.EventType == 2).OrderBy(e => e.Ticks).ToList();
            if (vol.Count > 0)
            {
                var segs = vol.Select(e =>
                {
                    var (bar, off) = BarOf(e.Ticks);
                    return $"{bar}'{off}:{N(ParseD(e.ChangeValue, 1))}";
                });
                lines.Add($"#VOLUME: \"{string.Join(", ", segs)}\"");
            }

            // ---- 音符 ----
            var byId = score.Notes.ToDictionary(n => n.Id);
            var chains = new List<List<ChartNote>>();
            var inChain = new HashSet<int>();
            foreach (var n in score.Notes.OrderBy(x => x.Ticks).ThenBy(x => x.Id))
            {
                if (n.PreviousConnectionId != -1) continue;
                if (n.NextConnectionId == -1) continue;
                var chain = new List<ChartNote> { n };
                inChain.Add(n.Id);
                var cur = n;
                int guard = 0;
                while (cur.NextConnectionId != -1)
                {
                    if (!byId.TryGetValue(cur.NextConnectionId, out var nx)) break;
                    chain.Add(nx); inChain.Add(nx.Id); cur = nx;
                    if (++guard > 20000) break;
                }
                chains.Add(chain);
            }

            var criticalMarks = new HashSet<string>();

            void S(ChartNote note, string channelPart, string value, string suffix = "", double speed = 1)
            {
                string laneChar = B36(note.LaneStart + 2, 1);
                string val = value + B36(note.LaneWidth, 1);
                Place(note.Ticks, channelPart + laneChar + suffix, val, speed);
            }

            string Key(ChartNote n) => n.Ticks + ":" + n.LaneStart;

            bool F(ChartNote n) => n.NoteBaseType == 4 || n.NoteBaseType == 8 || n.NoteBaseType == 11;
            bool HasDir(ChartNote n) => n.NoteBaseType == 3 || n.NoteBaseType == 4;
            string DirCode(ChartNote n) => n.Direction == 1 ? "3" : n.Direction == 2 ? "4" : "1";
            string EaseCode(ChartNote n) => n.NoteLineType == 2 ? "2" : "6";

            // 独立音符
            foreach (var n in score.Notes.OrderBy(x => x.Ticks).ThenBy(x => x.Id))
            {
                if (inChain.Contains(n.Id)) continue;
                if (n.NoteBaseType != 0 && n.NoteBaseType != 1 && n.NoteBaseType != 3 &&
                    n.NoteBaseType != 4 && n.NoteBaseType != 11)
                {
                    warn.Add(L.T("cv2_w_sustype", n.Id, n.NoteBaseType));
                    continue;
                }
                if (HasDir(n) && n.NoteLineType != 0) warn.Add(L.T("cv2_w_flickdir"));
                if (n.IsSkip) warn.Add(L.T("cv2_w_skip"));

                string code = F(n) ? "5" : "1";
                if (n.Type == 1) { code = Next(code); criticalMarks.Add(Key(n)); }
                S(n, "1", code);
                if (HasDir(n)) S(n, "5", DirCode(n));
            }

            // 长条
            chains.Sort((a, b) => a[0].Ticks.CompareTo(b[0].Ticks) != 0
                ? a[0].Ticks.CompareTo(b[0].Ticks) : a[0].Id.CompareTo(b[0].Id));
            var streamEnds = new List<List<(int s, int e)>>();
            var chainSpeeds = chains.ToDictionary(c => c[0].Id, c => c[0].SpeedRatio <= 0 ? 1 : c[0].SpeedRatio);

            foreach (var chain in chains)
            {
                var start = chain[0];
                var end = chain[^1];
                bool guide = start.NoteBaseType == 10;
                bool crit = start.Type == 1;

                // 类型检查
                for (int i = 0; i < chain.Count; i++)
                {
                    int t = chain[i].NoteBaseType;
                    bool first = i == 0, last = i == chain.Count - 1;
                    bool ok = guide
                        ? (first ? t == 10 : last ? t == 13 : t == 14)
                        : (first ? (t == 2 || t == 8 || t == 9)
                           : last ? (t == 1 || t == 3 || t == 4 || t == 11 || t == 12)
                           : (t == 5 || t == 6));
                    if (!ok) warn.Add(L.T("cv2_w_slide", chain[i].Id, t));
                }

                // 分到一条通道（最多 36 条）
                int chainMin = chain.Min(x => x.Ticks);
                int chainMax = chain.Max(x => x.Ticks);
                int idx = streamEnds.FindIndex(list => list.All(iv => iv.e < chainMin || iv.s > chainMax));
                if (idx == -1)
                {
                    if (streamEnds.Count >= 36) { warn.Add(L.T("cv2_w_streams")); continue; }
                    idx = streamEnds.Count;
                    streamEnds.Add(new List<(int s, int e)>());
                }
                streamEnds[idx].Add((chainMin, chainMax));

                string chan = guide ? "9" : "3";
                string suffix = B36(idx, 1);
                double speed = chainSpeeds[start.Id];
                S(start, chan, "1", suffix, speed);

                bool hidden = start.NoteBaseType == 9;
                bool easeOnStart = start.NoteLineType != 0;
                bool removeHead = hidden || start.NoteBaseType == 12;
                if (easeOnStart) S(start, "5", EaseCode(start), "", speed);

                int headCode = guide ? 7 : F(start) ? 5 : 1;
                if (crit && !criticalMarks.Contains(Key(start))) { headCode++; criticalMarks.Add(Key(start)); }
                if (headCode > 1) S(start, "1", headCode.ToString(), "", speed);

                for (int i = 1; i < chain.Count - 1; i++)
                {
                    var mid = chain[i];
                    bool hiddenConn = !guide && mid.NoteBaseType == 6;
                    S(mid, chan, hiddenConn ? "5" : "3", suffix, speed);
                    if (mid.IsSkip) S(mid, "1", "3", "", speed);
                    else if (mid.NoteLineType != 0)
                    {
                        S(mid, "1", guide ? (crit ? "8" : "7") : "1", "", speed);
                        S(mid, "5", EaseCode(mid), "", speed);
                    }
                }

                S(end, chan, "2", suffix, speed);
                bool endHidden = end.NoteBaseType == 12;
                if (HasDir(end) && !endHidden)
                {
                    S(end, "5", DirCode(end), "", speed);
                    if (end.Type == 1 && !crit && !F(end)) S(end, "1", "2", "", speed);
                }
                int tailCode = endHidden ? 7 : F(end) ? 5 : 1;
                if (end.Type == 1) { tailCode++; criticalMarks.Add(Key(end)); }
                if (tailCode != 1 && tailCode != 2) S(end, "1", tailCode.ToString(), "", speed);
            }

            // ---- 输出 ----
            int ChannelOrder(string ch)
            {
                int i = "1539".IndexOf(ch[0]);
                return i < 0 ? 9 : i;
            }
            foreach (var lane in lanes
                .OrderBy(l => ChannelOrder(l.Channel))
                .ThenBy(l => l.Channel, StringComparer.Ordinal)
                .ThenBy(l => l.Bar))
            {
                int len = bars[lane.Bar].len;
                int sub = len;
                foreach (var off in lane.Values.Keys) sub = Gcd(sub, off);
                if (sub < 1) sub = 1;
                int count = len / sub;
                var cells = new string[count];
                for (int i = 0; i < count; i++) cells[i] = "00";
                foreach (var kv in lane.Values)
                {
                    int at = kv.Key / sub;
                    if (at >= 0 && at < count) cells[at] = kv.Value;
                }
                string head = $"#{lane.Bar:000}{lane.Channel}:";
                bool hasSpeed = lane.Speeds.Values.Any(v => Math.Abs(v - 1) > 1e-4);
                if (!hasSpeed)
                {
                    lines.Add(head + string.Concat(cells));
                }
                else
                {
                    var tokens = new List<string>();
                    for (int i = 0; i < count; i++)
                    {
                        if (cells[i] == "00") tokens.Add("00,1.0");
                        else
                        {
                            double sp = lane.Speeds.TryGetValue(i * sub, out var s2) ? s2 : 1;
                            tokens.Add(cells[i] + "," + Speed(sp));
                            tokens.Add("00,1.0");
                        }
                    }
                    lines.Add(head + string.Join(" ", tokens) + " ");
                }
            }

            File.WriteAllText(path, string.Join("\r\n", lines) + "\r\n", new UTF8Encoding(false));
            Warnings = warn;
        }

        private static string Next(string code) => int.TryParse(code, out var c) ? (c + 1).ToString() : code;
        private static string Speed(double v) => N(Math.Round(v, 7)) is { } s && s.Contains('.') ? s : N(Math.Round(v, 7)) + ".0";
        private static int Gcd(int a, int b) { while (b != 0) { (a, b) = (b, a % b); } return Math.Abs(a) == 0 ? 1 : Math.Abs(a); }

        private static double ParseD(string s, double def) =>
            double.TryParse(s, NumberStyles.Float, Inv, out var d) ? d : def;

        private static string Clean(string s, List<string> warn)
        {
            if (s == null) return "";
            if (s.Contains('"') || s.Contains('\n') || s.Contains('\r')) warn.Add(L.T("cv2_w_quote"));
            return s.Replace("\"", "'").Replace("\r", " ").Replace("\n", " ");
        }

        private static string B36(int v, int pad)
        {
            const string digits = "0123456789abcdefghijklmnopqrstuvwxyz";
            if (v < 0) v = 0;
            var sb = new StringBuilder();
            do { sb.Insert(0, digits[v % 36]); v /= 36; } while (v > 0);
            return sb.ToString().PadLeft(pad, '0');
        }

        private static int FromB36(string s)
        {
            int v = 0;
            foreach (char c in s.ToLowerInvariant())
            {
                int d = c <= '9' ? c - '0' : c - 'a' + 10;
                if (d < 0 || d > 35) continue;
                v = v * 36 + d;
            }
            return v;
        }

        // ===================================================== 导入
        private class RawNote
        {
            public int Tick, Lane, Width;
            public string Value = "";
            public double Speed = 1;
        }

        public static void Load(string path, out ChartScore score, out ChartMeta meta)
        {
            var warn = new List<string>();
            string text = File.ReadAllText(path, Encoding.UTF8);
            var metas = new Dictionary<string, string>();
            var chartLines = new List<(string header, string data)>();
            var barLengths = new List<(int measure, double beats)>();
            var measureShifts = new List<(int lineIndex, double offset)>();

            foreach (var raw in text.Split('\n'))
            {
                var line = raw.Trim();
                if (!line.StartsWith("#")) continue;
                bool isChart = line.Contains(':');
                int cut = line.IndexOf(isChart ? ':' : ' ');
                if (cut < 0) continue;
                string left = line.Substring(1, cut - 1).Trim();
                string right = line.Substring(cut + 1).Trim();
                if (isChart) chartLines.Add((left, right));
                else if (left == "MEASUREBS") measureShifts.Insert(0, (chartLines.Count, ParseD(right, 0)));
                else metas[left] = right;
            }

            double offsetSec = 0;
            if (metas.TryGetValue("WAVEOFFSET", out var wo)) offsetSec = ParseD(wo.Trim('"'), 0);
            double tpb = 480;
            if (metas.TryGetValue("REQUEST", out var req))
            {
                var r = req.Trim('"');
                if (r.StartsWith("ticks_per_beat"))
                {
                    string num = r.Substring("ticks_per_beat".Length).Trim();
                    if (num.EndsWith("\"")) num = num[..^1];
                    tpb = ParseD(num, 480);
                }
            }
            double scale = TPB / Math.Max(1, tpb);

            // 小节长度
            for (int i = 0; i < chartLines.Count; i++)
            {
                var (header, data) = chartLines[i];
                if (header.Length != 5 || !header.EndsWith("02")) continue;
                int measure = int.TryParse(header[..3], out var mm) ? mm : -1;
                if (measure < 0) continue;
                double shift = measureShifts.LastOrDefault(x => x.lineIndex <= i).offset;
                barLengths.Add((measure + (int)Math.Round(shift), ParseD(data, 4)));
            }
            if (barLengths.Count == 0) barLengths.Add((0, 4));

            // bar -> tick
            var sorted = barLengths.OrderBy(b => b.measure).ToList();
            var bars = new List<(int measure, double ticks, double perMeasure)>();
            double acc = 0;
            (int measure, double beats)? prev = null;
            foreach (var b in sorted)
            {
                if (prev != null) acc += (b.measure - prev.Value.measure) * prev.Value.beats * TPB;
                prev = b;
                bars.Add((b.measure, acc, b.beats * TPB));
            }
            bars.Reverse();

            double ToTick(int measure, int p, int q)
            {
                foreach (var bar in bars)
                {
                    if (measure >= bar.measure)
                        return bar.ticks + (measure - bar.measure) * bar.perMeasure + p * bar.perMeasure / (double)q;
                }
                return p * UnitMeasure / (double)q;
            }

            IEnumerable<(int index, string value, double speed)> Cells(string data)
            {
                if (data.Contains(','))
                {
                    int i = 0;
                    foreach (var tok in data.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        var parts = tok.Split(',');
                        double sp = parts.Length > 1 ? ParseD(parts[1], 1) : 1;
                        yield return (i++, parts[0], sp);
                    }
                }
                else
                {
                    for (int i = 0; i + 1 < data.Length; i += 2)
                        yield return (i / 2, data.Substring(i, 2), 1);
                }
            }

            // 收集
            var taps = new Dictionary<string, List<(string code, double speed)>>();
            var dirs = new Dictionary<string, List<(string code, double speed)>>();
            var streams = new Dictionary<string, List<RawNote>>();
            var bpmDefs = new Dictionary<string, string>();
            var events = new List<ChartEvent>();

            static string K(int tick, int lane, int width) => tick + "|" + lane + "|" + width;

            string Unquote(string s) => s.Length >= 2 && s[0] == '"' && s[^1] == '"' ? s[1..^1] : s;

            foreach (var (header, data) in chartLines)
            {
                if (header.Length == 5 && header.StartsWith("TIL"))
                {
                    foreach (var seg in Unquote(data).Split(','))
                    {
                        var s = seg.Trim();
                        if (s.Length == 0) continue;
                        var parts = s.Split('\'');
                        if (parts.Length != 2) continue;
                        var rest = parts[1].Split(':');
                        if (rest.Length != 2) continue;
                        double tick = ToTick((int)ParseD(parts[0], 0), 0, 1) + ParseD(rest[0], 0);
                        events.Add(new ChartEvent { Ticks = (int)Math.Round(tick * scale), EventType = 1, ChangeValue = N(ParseD(rest[1], 1)) });
                    }
                    continue;
                }
                if (header.Length == 5 && header.StartsWith("BPM"))
                {
                    bpmDefs[header[3..]] = data;
                    continue;
                }
                if (header.Length == 5 && header.EndsWith("08"))
                {
                    int measure = (int)ParseD(header[..3], 0);
                    var cells = Cells(data).ToList();
                    foreach (var (i, val, _) in cells)
                    {
                        if (val == "00" || val.Length != 2) continue;
                        double tick = ToTick(measure, i, cells.Count);
                        events.Add(new ChartEvent
                        {
                            Ticks = (int)Math.Round(tick * scale),
                            EventType = 0,
                            ChangeValue = bpmDefs.TryGetValue(val, out var bv) ? N(ParseD(bv, 120)) : "120"
                        });
                    }
                    continue;
                }
                if (header.Length == 5 && header.EndsWith("02")) continue;

                if (header.Length == 5 && header[3] == '1')
                {
                    int lane = FromB36(header[4].ToString());
                    int measure = (int)ParseD(header[..3], 0);
                    var cells = Cells(data).ToList();
                    foreach (var (i, val, sp) in cells)
                    {
                        if (val == "00" || val.Length < 2) continue;
                        double tick = ToTick(measure, i, cells.Count);
                        int width = FromB36(val[1].ToString());
                        var key = K((int)Math.Round(tick * scale), lane, width);
                        if (!taps.TryGetValue(key, out var list)) taps[key] = list = new();
                        list.Add((val[0].ToString().ToLowerInvariant(), sp));
                    }
                    continue;
                }
                if (header.Length == 5 && header[3] == '5')
                {
                    int lane = FromB36(header[4].ToString());
                    int measure = (int)ParseD(header[..3], 0);
                    var cells = Cells(data).ToList();
                    foreach (var (i, val, sp) in cells)
                    {
                        if (val == "00" || val.Length < 2) continue;
                        double tick = ToTick(measure, i, cells.Count);
                        int width = FromB36(val[1].ToString());
                        var key = K((int)Math.Round(tick * scale), lane, width);
                        if (!dirs.TryGetValue(key, out var list)) dirs[key] = list = new();
                        list.Add((val[0].ToString().ToLowerInvariant(), sp));
                    }
                    continue;
                }
                if (header.Length == 6 && (header[3] == '3' || header[3] == '9'))
                {
                    string sid = header[3] + header[5].ToString();
                    int lane = FromB36(header[4].ToString());
                    int measure = (int)ParseD(header[..3], 0);
                    var cells = Cells(data).ToList();
                    foreach (var (i, val, sp) in cells)
                    {
                        if (val == "00" || val.Length < 2) continue;
                        double tick = ToTick(measure, i, cells.Count);
                        if (!streams.TryGetValue(sid, out var list)) streams[sid] = list = new();
                        list.Add(new RawNote
                        {
                            Tick = (int)Math.Round(tick * scale),
                            Lane = lane,
                            Width = FromB36(val[1].ToString()),
                            Value = val[0].ToString().ToLowerInvariant(),
                            Speed = sp
                        });
                    }
                }
            }

            // ---- 组装 ----
            var result = new ChartScore();
            int idSeq = 1;
            var used = new HashSet<string>();
            var segments = new List<List<ChartNote>>();

            (int cat, int type) Tup(string kind)
            {
                return kind switch
                {
                    "tap" => (0, 1),
                    "flick" => (3, 3),
                    "trace" => (4, 11),
                    "traceFlick" => (8, 4),
                    "start" => (1, 2),
                    "traceStart" => (6, 8),
                    "hiddenStart" => (7, 9),
                    "step" => (2, 5),
                    "hiddenStep" => (13, 6),
                    "end" => (1, 1),
                    "flickEnd" => (3, 3),
                    "traceEnd" => (4, 11),
                    "traceFlickEnd" => (8, 4),
                    "hiddenEnd" => (5, 12),
                    "guideStart" => (9, 10),
                    "guideStep" => (11, 14),
                    "guideEnd" => (9, 13),
                    _ => (0, 1)
                };
            }

            ChartNote Make(RawNote r, string kind, bool critical, int lineType = 0, int direction = 0, bool skip = false)
            {
                var t = Tup(kind);
                return new ChartNote
                {
                    Id = idSeq++,
                    Ticks = r.Tick,
                    LaneStart = Math.Clamp(r.Lane - 2, 0, ChartScore.LaneCount - 1),
                    LaneEnd = Math.Clamp(r.Lane - 2 + Math.Max(1, r.Width) - 1, 0, ChartScore.LaneCount - 1),
                    Category = t.Item1,
                    NoteBaseType = t.Item2,
                    Type = critical ? 1 : 0,
                    Direction = direction,
                    NoteLineType = lineType,
                    SpeedRatio = r.Speed <= 0 ? 1 : r.Speed,
                    IsSkip = skip
                };
            }

            string CodeOf(Dictionary<string, List<(string code, double speed)>> map, RawNote r)
            {
                if (map.TryGetValue(K(r.Tick, r.Lane, r.Width), out var list) && list.Count > 0) return list[0].code;
                return "";
            }

            bool IsFlickDir(RawNote r)
            {
                var c = CodeOf(dirs, r);
                return c == "1" || c == "3" || c == "4";
            }

            (int ease, int dir) DirOf(RawNote r)
            {
                var code = CodeOf(dirs, r);
                return code switch
                {
                    "1" => (0, 0),
                    "3" => (0, 1),
                    "4" => (0, 2),
                    "2" => (2, 0),
                    "5" or "6" => (1, 0),
                    _ => (0, 0)
                };
            }

            // 长条
            foreach (var kv in streams)
            {
                bool guide = kv.Key[0] == '9';
                var list = kv.Value.OrderBy(x => x.Tick).ToList();
                List<RawNote> chain = null;
                void Flush()
                {
                    if (chain == null || chain.Count < 2) { chain = null; return; }
                    var start = chain[0];
                    var end = chain[^1];
                    string sCode = CodeOf(taps, start);
                    bool crit = sCode == "2" || sCode == "6" || sCode == "8";
                    var notes = new List<ChartNote>();
                    for (int i = 0; i < chain.Count; i++)
                    {
                        var r = chain[i];
                        bool first = i == 0, last = i == chain.Count - 1;
                        var (ease, dir) = DirOf(r);
                        if (guide)
                        {
                            if (first) notes.Add(Make(r, "guideStart", crit, ease));
                            else if (last) notes.Add(Make(r, "guideEnd", crit, ease));
                            else notes.Add(Make(r, "guideStep", crit, r.Value == "5" ? 0 : ease, 0, r.Value == "5" || CodeOf(taps, r) == "3"));
                        }
                        else if (first)
                        {
                            string kind = sCode == "7" || sCode == "8" ? "hiddenStart" : (sCode == "5" || sCode == "6") ? "traceStart" : "start";
                            notes.Add(Make(r, kind, crit, ease));
                        }
                        else if (last)
                        {
                            var (e2, d2) = DirOf(r);
                            string tCode = CodeOf(taps, r);
                            bool flick = IsFlickDir(r);
                            string kind = tCode == "7" ? "hiddenEnd"
                                : (tCode == "5" || tCode == "6") ? (flick ? "traceFlickEnd" : "traceEnd")
                                : (flick ? "flickEnd" : "end");
                            notes.Add(Make(r, kind, tCode == "2" || tCode == "6" || tCode == "8" || crit, e2, d2));
                        }
                        else
                        {
                            string tCode = CodeOf(taps, r);
                            if (r.Value == "5")
                            {
                                if (tCode == "3") notes.Add(Make(r, "step", crit, 0, 0, true));
                                else notes.Add(Make(r, "hiddenStep", crit, ease));
                            }
                            else notes.Add(Make(r, "step", crit, ease, 0, tCode == "3"));
                        }
                    }
                    segments.Add(notes);
                    chain = null;
                }
                foreach (var r in list)
                {
                    if (r.Value == "1")
                    {
                        Flush();
                        chain = new List<RawNote> { r };
                        used.Add(K(r.Tick, r.Lane, r.Width));
                    }
                    else if (chain != null)
                    {
                        chain.Add(r);
                        used.Add(K(r.Tick, r.Lane, r.Width));
                        if (r.Value == "2") Flush();
                    }
                }
                Flush();
            }

            // 独立音符
            foreach (var kv in taps)
            {
                if (used.Contains(kv.Key)) continue;
                var parts = kv.Key.Split('|');
                var r = new RawNote
                {
                    Tick = int.Parse(parts[0]),
                    Lane = int.Parse(parts[1]),
                    Width = int.Parse(parts[2]),
                    Speed = kv.Value[0].speed
                };
                var code = kv.Value[0].code;
                var (ease, dir) = DirOf(r);
                bool crit = code == "2" || code == "6";
                bool isFlick = IsFlickDir(r);
                string kind = (code == "5" || code == "6") ? (isFlick ? "traceFlick" : "trace") : (isFlick ? "flick" : "tap");
                segments.Add(new List<ChartNote> { Make(r, kind, crit, 0, dir) });
            }

            // 连接
            foreach (var seg in segments)
            {
                for (int i = 0; i < seg.Count; i++)
                {
                    seg[i].PreviousConnectionId = i == 0 ? -1 : seg[i - 1].Id;
                    seg[i].NextConnectionId = i == seg.Count - 1 ? -1 : seg[i + 1].Id;
                    result.Notes.Add(seg[i]);
                }
            }
            result.Notes = result.Notes.OrderBy(n => n.Ticks).ThenBy(n => n.Id).ToList();

            // 事件
            var bev = events.Where(e => e.EventType == 0).OrderBy(e => e.Ticks).ToList();
            if (bev.Count == 0) bev.Add(new ChartEvent { Ticks = 0, EventType = 0, ChangeValue = "120" });
            if (bev[0].Ticks > 0) bev.Insert(0, new ChartEvent { Ticks = 0, EventType = 0, ChangeValue = bev[0].ChangeValue });
            foreach (var e in bev) { e.Id = idSeq++; result.Events.Add(e); }
            foreach (var e in events.Where(e => e.EventType == 1).OrderBy(e => e.Ticks)) { e.Id = idSeq++; result.Events.Add(e); }
            foreach (var e in events.Where(e => e.EventType == 2).OrderBy(e => e.Ticks)) { e.Id = idSeq++; result.Events.Add(e); }
            {
                var prevBeats = 4.0;
                result.Events.Add(new ChartEvent { Id = idSeq++, Ticks = 0, EventType = 3, ChangeValue = "4/4" });
                foreach (var b in barLengths.OrderBy(x => x.measure))
                {
                    if (Math.Abs(b.beats - prevBeats) < 1e-9) continue;
                    prevBeats = b.beats;
                    double tick = ToTick(b.measure, 0, 1) * scale;
                    result.Events.Add(new ChartEvent
                    {
                        Id = idSeq++,
                        Ticks = (int)Math.Round(tick),
                        EventType = 3,
                        ChangeValue = $"{N(b.beats)}/4"
                    });
                }
            }

            result.TicksMax = result.Notes.Count == 0 ? 0 : result.Notes.Max(n => n.Ticks);

            string title = metas.TryGetValue("TITLE", out var t1) ? t1.Trim('"') : Path.GetFileNameWithoutExtension(path);
            string artist = metas.TryGetValue("DESIGNER", out var a1) ? a1.Trim('"')
                          : metas.TryGetValue("ARTIST", out var a2) ? a2.Trim('"') : "";
            meta = new ChartMeta
            {
                Title = title,
                Artist = artist,
                OffsetMs = -offsetSec * 1000
            };
            score = result;
            Warnings = warn;
        }
    }
}






