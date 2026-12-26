using System.Globalization;
using System.Text;

namespace OpenSekaiTraceTool
{
    /// <summary>舞萌键位分配模式</summary>
    public enum MaiMapMode
    {
        /// <summary>所有音符放到同一个外圈键</summary>
        Single,
        /// <summary>按轨道高低分配到 1-8，并尽量用满全部键位</summary>
        Spread,
        /// <summary>只使用用户指定的两个键</summary>
        Two
    }

    public class MaiOptions
    {
        public MaiMapMode Mode = MaiMapMode.Spread;
        public int SinglePos = 1;
        public int PosA = 1;
        public int PosB = 5;
        public int Level = 12;
        /// <summary>用户额外微调（毫秒），叠加在每首歌自身的 fillerSec/offsetMs 上。正值=音符延后。</summary>
        public double ExtraOffsetMs = 0;
    }

    public class MaiResult
    {
        public int Taps, Breaks, Holds, TouchHolds, Touches;
        public int Skipped, Overflow, Relays;
        public double DurationSec;
        public int MaxStep;
        public string AudioEngine = "";
    }

    /// <summary>
    /// 把 PJSK 谱面模型导出为 Visual MaiMai / MiaCode / AstroDX 通用的
    /// simai 文件夹（maidata.txt + track.mp3 + bg）。
    /// 时间网格固定 192 分音（每拍 48 个逗号），长度用标准拍值 [192:N] 写出；
    /// 自动应用 fillerSec/offsetMs 对齐音频；位置使用舞萌外圈 1-8（Trace 落到同编号 A 触摸区）；
    /// PJSK 长条链中间的中継点会转成长条旁边键上的 Tap（避开持续中的外圈 Hold）。
    /// </summary>
    public static class MaiExporter
    {
        public const int TicksPerBeat = 480;
        public const int StepsPerBeat = 48;          // = 192 分音（480/48=10 tick，整除）
        public const int GridDivider = 192;

        public static List<string> Warnings = new();

        private enum Kind { Tap, Break, Hold, BreakHold, Touch, TouchHold }

        private class MObj
        {
            public int Step;
            public int LenSteps;      // hold 长度（网格步数）
            public double Cx;
            public Kind Kind;
            public int WantPos;
            public int Pos;
        }

        public static MaiResult Export(string outFolder, ChartScore score, ChartMeta meta, MaiOptions opt)
        {
            Warnings = new List<string>();
            opt ??= new MaiOptions();
            Directory.CreateDirectory(outFolder);

            // 音频对齐：OpenSekai 的 fillerSec/offsetMs 表示“谱面时间 -> 音频时间”的固定加项。
            // offSec>0：谱面整体后移（开头补休止），音频不动；
            // offSec<0：谱面不动，改为给音频开头补 |offSec| 静音（音频延后）。
            double autoMs = meta.OffsetMs;
            double offSec = (autoMs + opt.ExtraOffsetMs) / 1000.0;

            var result = BuildChart(out var chartText, score, opt, offSec);

            // ---- maidata.txt ----
            var sb = new StringBuilder();
            sb.AppendLine("&title=" + Clean(meta.Title));
            sb.AppendLine("&artist=" + Clean(meta.Artist));
            sb.AppendLine("&des=OpenSekai Trace Converter");
            sb.AppendLine("&first=0");
            int lv = Math.Clamp(opt.Level <= 0 ? (meta.PlayLevel > 0 ? meta.PlayLevel : 12) : opt.Level, 1, 15);
            sb.AppendLine("&lv_5=" + lv.ToString(CultureInfo.InvariantCulture));
            // 经典 simai 字段 inote_5（Visual MaiMai/MaiPad/AstroDX）与现代字段 chart_5（MiaCode/Majdata）都写，内容一致
            sb.AppendLine("&inote_5=");
            sb.AppendLine(chartText);
            sb.AppendLine("&chart_5=");
            sb.AppendLine(chartText);
            File.WriteAllText(Path.Combine(outFolder, "maidata.txt"), sb.ToString(), new UTF8Encoding(false));

            // ---- 音频 track.mp3 ----
            double audioDelaySec = offSec < -0.0005 ? -offSec : 0;
            ExportAudio(outFolder, meta, result, audioDelaySec);

            // ---- 曲绘 ----
            ExportCover(outFolder, meta);

            if (Math.Abs(autoMs) > 1 || Math.Abs(opt.ExtraOffsetMs) > 0.5)
            {
                Warnings.Add($"音频对齐：谱面自身偏移 {autoMs / 1000.0:0.###}s" +
                    (Math.Abs(opt.ExtraOffsetMs) > 0.5 ? $"，手动微调 {opt.ExtraOffsetMs:0}ms" : "") +
                    $"，合计 {offSec:0.###}s。");
            }

            return result;
        }

        private static string Clean(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";
            s = s.Replace('\r', ' ').Replace('\n', ' ');
            s = s.Replace("&", "＆").Replace("%", "％");
            return s.Trim();
        }

        // ------------------------------------------------------------------
        // 谱面文本
        // ------------------------------------------------------------------
        private static MaiResult BuildChart(out string text, ChartScore score, MaiOptions opt, double offSec)
        {
            var res = new MaiResult();
            var byId = new Dictionary<int, ChartNote>();
            foreach (var n in score.Notes) byId[n.Id] = n;

            // BPM 分段
            var bpms = score.Events
                .Where(e => e.EventType == 0 && TryBpm(e.ChangeValue, out _))
                .OrderBy(e => e.Ticks)
                .ToList();
            double initialBpm = bpms.Count > 0 && TryBpm(bpms[0].ChangeValue, out var b0) ? b0 : 120.0;
            if (bpms.Count == 0) Warnings.Add("原谱没有 BPM 事件，已按 120 BPM 生成，时间可能整体偏移。");

            // 正偏移换算成 tick 后整体后移（偏移段位于曲首，按初始 BPM 换算）。
            double offsetTicks = offSec > 0.0005
                ? offSec * TicksPerBeat * initialBpm / 60.0
                : 0.0;

            double TickToSec(int tick)
            {
                double sec = 0; int prevTick = 0; double bpm = initialBpm;
                foreach (var e in bpms)
                {
                    if (e.Ticks >= tick) break;
                    if (e.Ticks > prevTick)
                        sec += (e.Ticks - prevTick) / (double)TicksPerBeat * 60.0 / bpm;
                    prevTick = e.Ticks;
                    if (TryBpm(e.ChangeValue, out var nb)) bpm = nb;
                }
                if (tick > prevTick)
                    sec += (tick - prevTick) / (double)TicksPerBeat * 60.0 / bpm;
                return sec;
            }

            var objs = new List<MObj>();
            // 长条链中间的“中継点”：稍后转成长条旁边的 Tap
            var pendingRelays = new List<(int Step, double Cx, MObj Head)>();
            int skippedGuide = 0, skippedHidden = 0, skippedMid = 0;

            int Role(ChartNote n)
            {
                bool p = n.PreviousConnectionId == -1, nx = n.NextConnectionId == -1;
                if (p && nx) return 0;   // single
                if (p) return 1;        // head
                if (nx) return 2;       // tail
                return 3;               // middle
            }

            foreach (var n in score.Notes)
            {
                int bt = n.NoteBaseType, cat = n.Category;
                int role = Role(n);
                double cx = (n.LaneStart + n.LaneEnd) / 2.0;
                int step = Math.Max(0, (int)Math.Round((n.Ticks + offsetTicks) / (double)TicksPerBeat * StepsPerBeat));

                bool isGuide = bt is 10 or 13 or 14 || cat is 9 or 10;
                bool isHidden = bt is 9 or 12 || cat is 5 or 7;
                bool isTrace = bt is 4 or 8 or 11 || cat is 4 or 6 or 8;

                if (role == 3) { skippedMid++; continue; }

                if (role == 2) continue; // 长条尾只用于计算时长，不单独出音符

                if (role == 0)
                {
                    if (isGuide) { skippedGuide++; continue; }
                    if (isHidden) { skippedHidden++; continue; }
                    if (n.IsSkip) { skippedMid++; continue; }

                    var k = Kind.Tap;
                    if (isTrace) k = Kind.Touch;
                    else if (bt == 3 || cat == 3) k = Kind.Break;

                    objs.Add(new MObj { Step = step, Cx = cx, Kind = k, LenSteps = 0 });
                    continue;
                }

                if (role == 1)
                {
                    // 沿连接链找尾，同时收集中间的“中継点”（next 不是 -1 的节点）
                    ChartNote tail = n;
                    int guard = 0;
                    var cur = n;
                    var relayMids = new List<ChartNote>();
                    while (cur.NextConnectionId != -1 && guard++ < 100000)
                    {
                        if (!byId.TryGetValue(cur.NextConnectionId, out var nx)) break;
                        cur = nx;
                        if (cur.NextConnectionId == -1) { tail = cur; break; }
                        relayMids.Add(cur);
                    }

                    if (isGuide) { skippedGuide++; continue; }
                    if (isHidden) { skippedHidden++; continue; }

                    int lenSteps = Math.Max(1,
                        (int)Math.Round((tail.Ticks - n.Ticks) / (double)TicksPerBeat * StepsPerBeat));
                    bool traceLong = isTrace ||
                        tail.NoteBaseType is 4 or 11 || tail.Category is 4 or 8;
                    bool flickEnd = tail.NoteBaseType == 3 || tail.Category == 3;

                    Kind k;
                    if (traceLong) k = Kind.TouchHold;
                    else if (flickEnd) k = Kind.BreakHold;
                    else k = Kind.Hold;

                    var headObj = new MObj { Step = step, Cx = cx, Kind = k, LenSteps = lenSteps };
                    objs.Add(headObj);

                    // 中継点 -> 旁边的 Tap（装饰/隐形/skip 节点仍跳过）
                    foreach (var mid in relayMids)
                    {
                        bool midGuide = mid.NoteBaseType is 10 or 13 or 14 || mid.Category is 9 or 10;
                        bool midHidden = mid.NoteBaseType is 9 or 12 || mid.Category is 5 or 7;
                        if (midGuide || midHidden || mid.IsSkip) continue;

                        int mStep = Math.Max(0, (int)Math.Round(
                            (mid.Ticks + offsetTicks) / (double)TicksPerBeat * StepsPerBeat));
                        double mCx = (mid.LaneStart + mid.LaneEnd) / 2.0;
                        pendingRelays.Add((mStep, mCx, headObj));
                    }
                }
            }

            // ---- 期望键位 ----
            AssignWantPositions(objs, opt);

            // ---- 同时间组处理 ----
            // Spread：8 个槽位就近分配，超过 8 押才丢弃；
            // Single/Two：严格只用指定键，同键同时的多个音符合并成一个（舞萌同位置无法同时放多个物件）。
            int overflow = 0;
            var byStep = objs.GroupBy(o => o.Step).OrderBy(g => g.Key);
            var finalized = new List<MObj>();
            foreach (var g in byStep)
            {
                if (opt.Mode == MaiMapMode.Spread)
                {
                    var used = new HashSet<int>();
                    foreach (var o in g.OrderBy(x => x.WantPos))
                    {
                        int pos = NearestFree(o.WantPos, used);
                        if (pos < 0) { overflow++; continue; } // 超过 8 个同时物件
                        o.Pos = pos;
                        used.Add(pos);
                        finalized.Add(o);
                    }
                }
                else
                {
                    foreach (var bucket in g.GroupBy(o => o.WantPos))
                    {
                        var merged = MergeSamePosition(bucket.ToList());
                        merged.Pos = bucket.Key;
                        finalized.Add(merged);
                    }
                }
            }

            int truncated = ResolveHoldOverlap(finalized);
            if (truncated > 0) Warnings.Add($"有 {truncated} 个 Hold 与后续同键音符重叠，已自动截短，避免舞萌无理配置。");

            // 长条中継点 -> 旁边 Tap（必须在 Hold 位置/截短都确定后）
            int relayCount = PlaceRelays(finalized, pendingRelays, opt);
            res.Relays = relayCount;
            if (relayCount > 0) Warnings.Add($"已把 {relayCount} 个长条中継点转成长条旁边的 Tap 键。");

            res.Taps = finalized.Count(o => o.Kind == Kind.Tap);
            res.Breaks = finalized.Count(o => o.Kind is Kind.Break or Kind.BreakHold);
            res.Holds = finalized.Count(o => o.Kind is Kind.Hold or Kind.BreakHold);
            res.Touches = finalized.Count(o => o.Kind == Kind.Touch);
            res.TouchHolds = finalized.Count(o => o.Kind == Kind.TouchHold);
            res.Skipped = skippedGuide + skippedHidden + skippedMid;
            res.Overflow = overflow;
            res.DurationSec = score.TicksMax / (double)TicksPerBeat * 60.0 / initialBpm + Math.Max(0, offSec);

            if (skippedGuide > 0) Warnings.Add($"跳过 {skippedGuide} 个彩色 Guide 装饰节点（舞萌无对应轨道装饰）。");
            if (skippedHidden > 0) Warnings.Add($"跳过 {skippedHidden} 个隐形(Hidden)节点。");
            if (overflow > 0) Warnings.Add($"有 {overflow} 个音符超过 8 押或同键冲突无法放置，已丢弃。");

            // ---- 生成时间轴 ----
            int maxStep = finalized.Count == 0 ? StepsPerBeat * 4 : finalized.Max(o => o.Step);
            maxStep += StepsPerBeat * 2; // 结尾留两拍
            res.MaxStep = maxStep;

            var atStep = finalized.ToLookup(o => o.Step);
            var bpmAtStep = new Dictionary<int, double>();
            foreach (var e in bpms)
            {
                int st = Math.Max(0, (int)Math.Round((e.Ticks + offsetTicks) / (double)TicksPerBeat * StepsPerBeat));
                if (TryBpm(e.ChangeValue, out var bv)) bpmAtStep[st] = bv;
            }

            var sb = new StringBuilder();
            sb.Append('(').Append(initialBpm.ToString("0.###", CultureInfo.InvariantCulture)).Append(')');
            sb.Append('{').Append(GridDivider).Append('}');

            double? lastBpm = initialBpm;
            for (int s = 0; s <= maxStep; s++)
            {
                if (bpmAtStep.TryGetValue(s, out var bv) && Math.Abs(bv - lastBpm.Value) > 0.01)
                {
                    sb.Append('(').Append(bv.ToString("0.###", CultureInfo.InvariantCulture)).Append(')');
                    lastBpm = bv;
                }

                var notes = atStep[s].ToList();
                if (notes.Count > 0)
                {
                    // EACH：用 / 连接
                    for (int i = 0; i < notes.Count; i++)
                    {
                        if (i > 0) sb.Append('/');
                        sb.Append(Token(notes[i]));
                    }
                }
                sb.Append(',');

                if ((s + 1) % StepsPerBeat == 0) sb.AppendLine(); // 每拍换行，仅为可读
            }
            sb.AppendLine("E");

            text = sb.ToString();
            return res;
        }

        private static string Token(MObj o)
        {
            string p = o.Pos.ToString(CultureInfo.InvariantCulture);
            switch (o.Kind)
            {
                case Kind.Tap:
                    return p;
                case Kind.Break:
                    return p + "b";
                case Kind.Hold:
                    return p + "h" + LengthBlock(o.LenSteps);
                case Kind.BreakHold:
                    return p + "bh" + LengthBlock(o.LenSteps);
                case Kind.Touch:
                    return "A" + p;
                case Kind.TouchHold:
                    return "A" + p + "h" + LengthBlock(o.LenSteps);
                default:
                    return p;
            }
        }

        /// <summary>标准拍值时值块 [192:N]（N 个 192 分音符）；长度为 0 时用伪 hold。</summary>
        private static string LengthBlock(int lenSteps)
        {
            if (lenSteps <= 0) return "";
            return "[" + GridDivider.ToString(CultureInfo.InvariantCulture) + ":"
                 + lenSteps.ToString(CultureInfo.InvariantCulture) + "]";
        }

        /// <summary>
        /// 同一键上一个 Hold 还没结束就出现新音符时，把旧 Hold 截短到新音符时刻，
        /// 避免同键 Hold 重叠（舞萌会判无理/强制断条）。返回被截短的数量。
        /// </summary>
        private static int ResolveHoldOverlap(List<MObj> finalized)
        {
            var active = new Dictionary<int, MObj>();
            int truncated = 0;
            foreach (var o in finalized.OrderBy(x => x.Step).ThenBy(x => x.Pos))
            {
                bool isHold = o.Kind is Kind.Hold or Kind.BreakHold or Kind.TouchHold;

                if (active.TryGetValue(o.Pos, out var h))
                {
                    if (o.Step < h.Step + h.LenSteps)
                    {
                        h.LenSteps = Math.Max(1, o.Step - h.Step);
                        truncated++;
                    }
                    active.Remove(o.Pos);
                }

                if (isHold && o.LenSteps > 0)
                    active[o.Pos] = o;
            }
            return truncated;
        }

        /// <summary>
        /// 把 PJSK 长条链中间的中継点放成 Tap。舞萌 Hold 进行中同键不能再出音，
        /// 因此要避开该时刻仍在持续的 Hold 键，优先放到长条键旁边的空闲键。
        /// </summary>
        private static int PlaceRelays(
            List<MObj> finalized,
            List<(int Step, double Cx, MObj Head)> pending,
            MaiOptions opt)
        {
            if (pending.Count == 0) return 0;

            int placed = 0, dropped = 0;
            double minCx = finalized.Count > 0 ? finalized.Min(o => o.Cx) : 0;
            double maxCx = finalized.Count > 0 ? finalized.Max(o => o.Cx) : 11;

            // 只有外圈实体 Hold 会占用外圈按键；TouchHold 位于 A 触摸区，不占外圈键
            static bool IsOuterHold(MObj o) =>
                o.Kind is Kind.Hold or Kind.BreakHold;

            bool Busy(int pos, int step, HashSet<int> usedThisStep)
            {
                if (usedThisStep.Contains(pos)) return true;
                foreach (var h in finalized)
                {
                    if (!IsOuterHold(h) || h.Pos != pos) continue;
                    if (step >= h.Step && step < h.Step + Math.Max(1, h.LenSteps))
                        return true; // 该外圈键正被长条占用
                }
                return false;
            }

            foreach (var grp in pending.GroupBy(r => r.Step).OrderBy(g => g.Key))
            {
                int step = grp.Key;
                // 同 step 已有的外圈物件占键；A 区触摸物件不占外圈键
                var used = new HashSet<int>(finalized
                    .Where(o => o.Step == step && o.Kind is not (Kind.Touch or Kind.TouchHold))
                    .Select(o => o.Pos));

                foreach (var r in grp.OrderBy(x => x.Head?.Pos ?? 0))
                {
                    int pref = PreferredRelayPos(r.Cx, r.Head, opt, minCx, maxCx);
                    int chosen = -1;
                    foreach (int pos in RelayCandidates(pref, r.Head, opt))
                    {
                        if (!Busy(pos, step, used)) { chosen = pos; break; }
                    }

                    if (chosen < 0) { dropped++; continue; }

                    finalized.Add(new MObj
                    {
                        Step = step,
                        Cx = r.Cx,
                        Kind = Kind.Tap,
                        Pos = chosen,
                        WantPos = pref
                    });
                    used.Add(chosen);
                    placed++;
                }
            }

            if (dropped > 0)
                Warnings.Add($"有 {dropped} 个长条中継点因相邻键位被占满而未能放置。");
            return placed;
        }

        private static int PreferredRelayPos(double cx, MObj head, MaiOptions opt, double minCx, double maxCx)
        {
            switch (opt.Mode)
            {
                case MaiMapMode.Single:
                    return Math.Clamp(opt.SinglePos, 1, 8);
                case MaiMapMode.Two:
                {
                    int a = Math.Clamp(opt.PosA, 1, 8);
                    int b = Math.Clamp(opt.PosB, 1, 8);
                    if (a == b) b = a % 8 + 1;
                    return cx < 5.5 ? a : b;
                }
                default: // Spread
                    if (maxCx - minCx >= 1.0)
                        return Math.Clamp(1 + (int)Math.Round((cx - minCx) / (maxCx - minCx) * 7.0), 1, 8);
                    return head?.Pos ?? 1;
            }
        }

        /// <summary>
        /// 中继 Tap 的候选键顺序。Two 模式优先用长条之外的另一键和指定两键；
        /// 若两键此刻都被长条占用，则向相邻键扩散兜底（中继 Tap 允许临时用到旁边键，避免丢音）。
        /// </summary>
        private static List<int> RelayCandidates(int pref, MObj head, MaiOptions opt)
        {
            var list = new List<int>();
            void Add(int p)
            {
                if (p >= 1 && p <= 8 && !list.Contains(p)) list.Add(p);
            }

            if (opt.Mode == MaiMapMode.Two)
            {
                int a = Math.Clamp(opt.PosA, 1, 8);
                int b = Math.Clamp(opt.PosB, 1, 8);
                if (a == b) b = a % 8 + 1;
                int hp = head?.Pos ?? a;
                Add(hp == a ? b : a); // 最优先：长条所在键之外的另一键
                Add(a);
                Add(b);
            }

            // 其余模式（以及 Two 两键都忙时的兜底）：从期望键向两侧相邻扩散
            Add(pref);
            for (int d = 1; d <= 7; d++)
            {
                Add(pref - d);
                Add(pref + d);
            }
            return list;
        }

        /// <summary>同一键同一时刻的多个音符合并：优先保留有时长/更重的类型，时长取最大。</summary>
        private static MObj MergeSamePosition(List<MObj> items)
        {
            if (items.Count == 1) return items[0];
            int Rank(Kind k) => k switch
            {
                Kind.TouchHold => 5,
                Kind.BreakHold => 4,
                Kind.Hold => 3,
                Kind.Break => 2,
                Kind.Touch => 1,
                _ => 0
            };
            var keep = items.OrderByDescending(o => Rank(o.Kind)).ThenByDescending(o => o.LenSteps).First();
            keep.LenSteps = items.Max(o => o.LenSteps);
            return keep;
        }

        private static int NearestFree(int want, HashSet<int> used)
        {
            if (!used.Contains(want)) return want;
            for (int d = 1; d <= 7; d++)
            {
                int l = want - d, r = want + d;
                if (l >= 1 && !used.Contains(l)) return l;
                if (r <= 8 && !used.Contains(r)) return r;
            }
            return -1;
        }

        private static void AssignWantPositions(List<MObj> objs, MaiOptions opt)
        {
            if (objs.Count == 0) return;

            switch (opt.Mode)
            {
                case MaiMapMode.Single:
                {
                    int p = Math.Clamp(opt.SinglePos, 1, 8);
                    foreach (var o in objs) o.WantPos = p;
                    break;
                }
                case MaiMapMode.Two:
                {
                    int a = Math.Clamp(opt.PosA, 1, 8);
                    int b = Math.Clamp(opt.PosB, 1, 8);
                    if (a == b) b = a % 8 + 1;
                    // 以 12 轨中线分左右；若所有音都挤在一边，则按时间交替，保证两键都用到
                    bool anyLow = objs.Any(o => o.Cx < 5.5);
                    bool anyHigh = objs.Any(o => o.Cx >= 5.5);
                    int seq = 0;
                    foreach (var o in objs.OrderBy(o => o.Step))
                    {
                        if (anyLow && anyHigh)
                            o.WantPos = o.Cx < 5.5 ? a : b;
                        else
                            o.WantPos = (seq++ % 2 == 0) ? a : b;
                    }
                    break;
                }
                default: // Spread
                {
                    double min = objs.Min(o => o.Cx), max = objs.Max(o => o.Cx);
                    if (max - min >= 1.0)
                    {
                        foreach (var o in objs)
                            o.WantPos = Math.Clamp(1 + (int)Math.Round((o.Cx - min) / (max - min) * 7.0), 1, 8);
                    }
                    else
                    {
                        // 单轨/无高低跨度：按时间循环，保证 8 个键轮流使用
                        int seq = 0;
                        foreach (var o in objs.OrderBy(o => o.Step))
                            o.WantPos = (seq++ % 8) + 1;
                    }
                    break;
                }
            }
        }

        private static bool TryBpm(string v, out double bpm)
        {
            bpm = 0;
            if (string.IsNullOrWhiteSpace(v)) return false;
            return double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out bpm) && bpm > 0;
        }

        // ------------------------------------------------------------------
        // 音频 / 曲绘
        // ------------------------------------------------------------------
        private static void ExportAudio(string folder, ChartMeta meta, MaiResult res, double preDelaySec)
        {
            if (meta.Audio == null || meta.Audio.Length == 0)
            {
                Warnings.Add("没有音频数据，已生成纯谱面；请自行放入 track.mp3。");
                return;
            }

            string srcExt = string.IsNullOrWhiteSpace(meta.AudioName)
                ? ".audio" : Path.GetExtension(meta.AudioName);
            if (srcExt.Length > 6) srcExt = ".audio";
            string tmpSrc = Path.Combine(folder, "_src" + srcExt);
            File.WriteAllBytes(tmpSrc, meta.Audio);

            string dstMp3 = Path.Combine(folder, "track.mp3");
            try
            {
                // 本来就是 mp3 且不需要补静音：直接复制（无损、快）
                if (preDelaySec <= 0.001 &&
                    string.Equals(srcExt, ".mp3", StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(tmpSrc, dstMp3, true);
                    res.AudioEngine = "直接复制 mp3";
                    return;
                }

#if OSTC_CORE
                // 苹果/iOS 版没有 Windows 媒体转码器，也不能启动 ffmpeg 子进程：
                // 非 mp3（或需要补静音）时直接保留原始音频，并提示用户到电脑端处理。
                string keepIOS = Path.Combine(folder, "track" + (srcExt == ".audio" ? ".ogg" : srcExt));
                File.Copy(tmpSrc, keepIOS, true);
                res.AudioEngine = "保留原始音频（iOS 未转码）";
                Warnings.Add("苹果版暂不支持音频转 mp3" + (preDelaySec > 0.001 ? "与补静音" : "")
                    + "，已保留原始文件 " + Path.GetFileName(keepIOS)
                    + "；若舞萌模拟器要求 track.mp3 或音频偏移不对，请在电脑版转换后替换。");
#else
                if (AudioTranscoder.Convert(tmpSrc, dstMp3, AudioFormat.Mp3, out string engine, out string msg, preDelaySec))
                {
                    res.AudioEngine = engine + (preDelaySec > 0.001 ? $"+补静音{preDelaySec:0.###}s" : "");
                    return;
                }

                // 转码失败：保留原始音频，舞萌模拟器大多也能读 ogg/wav
                string keep = Path.Combine(folder, "track" + (srcExt == ".audio" ? ".ogg" : srcExt));
                File.Copy(tmpSrc, keep, true);
                Warnings.Add("音频转 mp3 失败（" + msg + "），已保留原始文件 " + Path.GetFileName(keep) + "；若模拟器不认请手动转成 track.mp3。");
#endif
            }
            finally
            {
                try { if (File.Exists(tmpSrc)) File.Delete(tmpSrc); } catch { }
            }
        }

        private static void ExportCover(string folder, ChartMeta meta)
        {
            if (meta.Cover == null || meta.Cover.Length == 0) return;
            bool png = meta.Cover.Length >= 8 &&
                       meta.Cover[0] == 0x89 && meta.Cover[1] == 0x50 && meta.Cover[2] == 0x4E;
            bool jpg = meta.Cover.Length >= 3 &&
                       meta.Cover[0] == 0xFF && meta.Cover[1] == 0xD8;
            string name = png ? "bg.png" : "bg.jpg";
            if (!png && !jpg) name = "bg.png"; // 兜底按 png 写
            try { File.WriteAllBytes(Path.Combine(folder, name), meta.Cover); } catch { }
        }
    }
}
