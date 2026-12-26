using System.Text.Json.Nodes;

namespace OpenSekaiTraceTool
{
    public enum ChartFormat
    {
        Sus,
        Sekai,
        Usc,
        Zip
    }

    /// <summary>四种谱面格式之间的一键互转</summary>
    public static class ChartConverter
    {
        public static string Ext(ChartFormat f) => f switch
        {
            ChartFormat.Sus => ".sus",
            ChartFormat.Sekai => ".sekai",
            ChartFormat.Usc => ".usc",
            _ => ".zip"
        };

        public static string Name(ChartFormat f) => f switch
        {
            ChartFormat.Sus => "SUS (.sus)",
            ChartFormat.Sekai => L.T("cv2_f_sekai"),
            ChartFormat.Usc => "USC (.usc)",
            _ => L.T("cv2_f_zip")
        };

        public static ChartFormat Detect(string path)
        {
            if (Directory.Exists(path)) return ChartFormat.Zip; // 曲库文件夹按 OpenSekai 包处理
            string e = Path.GetExtension(path).ToLowerInvariant();
            switch (e)
            {
                case ".sus": return ChartFormat.Sus;
                case ".usc": return ChartFormat.Usc;
                case ".zip": return ChartFormat.Zip;
                case ".sekai": return ChartFormat.Sekai;
                case ".json":
                    return SekaiProject.LooksLike(path) ? ChartFormat.Sekai : ChartFormat.Zip;
                default:
                    if (e.Length == 0) { try { return SekaiProject.LooksLike(path) ? ChartFormat.Sekai : ChartFormat.Zip; } catch { } }
                    return ChartFormat.Zip;
            }
        }

        public static void Load(string path, ChartFormat fmt, out ChartScore score, out ChartMeta meta)
        {
            if (Directory.Exists(path))
            {
                OpenSekaiPack.LoadDirectory(path, out score, out meta);
                return;
            }
            switch (fmt)
            {
                case ChartFormat.Sus: SusFormat.Load(path, out score, out meta); break;
                case ChartFormat.Usc: UscFormat.Load(path, out score, out meta); break;
                case ChartFormat.Sekai: SekaiProject.Load(path, out score, out meta); break;
                default: OpenSekaiPack.Load(path, out score, out meta); break;
            }
        }

        public static void Save(string path, ChartFormat fmt, ChartScore score, ChartMeta meta)
        {
            switch (fmt)
            {
                case ChartFormat.Sus: SusFormat.Save(path, score, meta); break;
                case ChartFormat.Usc: UscFormat.Save(path, score, meta); break;
                case ChartFormat.Sekai: SekaiProject.Save(path, score, meta); break;
                default: OpenSekaiPack.Save(path, score, meta); break;
            }
            if (fmt == ChartFormat.Sus || fmt == ChartFormat.Usc) Verify(path, fmt, score);
        }

        private static string Sig(ChartNote n) =>
            $"{n.Ticks}|{n.LaneStart}|{n.LaneEnd}|{n.Category}|{n.NoteBaseType}|{n.Type}|{n.Direction}|{n.NoteLineType}|{n.IsSkip}";

        /// <summary>转完立刻读回来比对，把该格式表达不了的差异如实报出来</summary>
        private static void Verify(string path, ChartFormat fmt, ChartScore src)
        {
            var list = fmt == ChartFormat.Sus ? SusFormat.Warnings : UscFormat.Warnings;
            try
            {
                Load(path, fmt, out var back, out _);
                var ca = src.Notes.GroupBy(Sig).ToDictionary(g => g.Key, g => g.Count());
                var cb = back.Notes.GroupBy(Sig).ToDictionary(g => g.Key, g => g.Count());
                int bad = 0;
                foreach (var kv in ca)
                {
                    int other = cb.TryGetValue(kv.Key, out var v) ? v : 0;
                    if (other < kv.Value) bad += kv.Value - other;
                }
                foreach (var kv in cb)
                {
                    int other = ca.TryGetValue(kv.Key, out var v) ? v : 0;
                    if (other < kv.Value) bad += kv.Value - other;
                }
                if (bad > 0) list.Add(L.T("cv2_w_verify", bad, src.Notes.Count));
            }
            catch
            {
                // 校验失败不影响已写出的文件
            }
        }

        public static List<string> LastWarnings(ChartFormat fmt) => fmt switch
        {
            ChartFormat.Sus => SusFormat.Warnings,
            ChartFormat.Usc => UscFormat.Warnings,
            _ => new List<string>()
        };

        /// <summary>统计一个谱面的音符构成，用于日志和校验</summary>
        public static string Summary(ChartScore s)
        {
            int singles = s.Notes.Count(n => n.PreviousConnectionId == -1 && n.NextConnectionId == -1);
            int chains = s.Notes.Count(n => n.PreviousConnectionId == -1 && n.NextConnectionId != -1);
            int critical = s.Notes.Count(n => n.Type == 1);
            return L.T("cv2_sum", s.Notes.Count, singles, chains, critical);
        }
    }
}

