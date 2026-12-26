using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace OpenSekaiTraceTool
{
    /// <summary>颜色处理方式</summary>
    public enum ColorMode
    {
        Keep = 0,      // 保持原谱颜色（普通=绿线，黄色/CRITICAL=黄线）
        ForceDefault = 1, // 全部转成普通（绿）
        ForceCritical = 2 // 全部转成黄色（CRITICAL）
    }

    public sealed class ConvertOptions
    {
        public bool TapToTrace = true;      // 点击键 -> Trace
        public bool FlickToTrace = true;    // 上滑键 -> 带箭头 Trace
        public bool LongHeadToTrace = true; // 长条开头 -> Trace 长条
        public bool LongTailToTrace = true; // 长条结尾 -> Trace 结尾
        public ColorMode Color = ColorMode.Keep;
    }

    public sealed class ChartStats
    {
        public int Notes;
        public int Tap;        // 可转换的点击键
        public int Flick;      // 可转换的上滑键
        public int LongHead;   // 可转换的长条开头
        public int LongTail;   // 可转换的长条结尾
        public int AlreadyTrace;// 已经是 Trace 的
        public int Guide;      // 导引线（不动）
    }

    public sealed class ConvertResult
    {
        public int Tap, Flick, LongHead, LongTail, SeTotal;
        public int Total => Tap + Flick + LongHead + LongTail;
    }

    /// <summary>
    /// OpenSekai 谱面(<c>score.json</c>) 的 Trace 化转换核心。
    /// 依据 OpenSekai(MusicScoreMakerData / MusicScoreNoteBase) 的真实字段:
    ///   noteBaseType: Normal=1 Long=2 Flick=3 FrictionFlick=4 Connection=5 HiddenConnection=6
    ///                 LongHoldCombo=7 FrictionLong=8 FrictionHideLong=9 Guide=10 Friction=11
    ///                 FrictionHide=12 GuideEnd=13 GuideHiddenConnection=14
    ///   category:     Normal=0 Long=1 Connection=2 Flick=3 Friction=4 FrictionHide=5 FrictionLong=6
    ///                 FrictionHideLong=7 FrictionFlick=8 Guide=9 GuideEnd=10 GuideHidden=11 Combo=12 Hidden=13 Skip=14
    /// 结论(和官方纯 Trace 谱面完全一致):
    ///   点击键   -> noteBaseType 11 / category 4   (Friction)
    ///   上滑键   -> noteBaseType 4  / category 8   (FrictionFlick，带箭头红线)
    ///   长条开头 -> noteBaseType 8  / category 6   (FrictionLong)
    ///   长条结尾 -> noteBaseType 11 / category 4   或 4/8(结尾是上滑时)
    /// </summary>
    public static class TraceConverter
    {
        public const int NB_Normal = 1;
        public const int NB_Long = 2;
        public const int NB_Flick = 3;
        public const int NB_FrictionFlick = 4;
        public const int NB_Connection = 5;
        public const int NB_HiddenConnection = 6;
        public const int NB_LongHoldCombo = 7;
        public const int NB_FrictionLong = 8;
        public const int NB_FrictionHideLong = 9;
        public const int NB_Guide = 10;
        public const int NB_Friction = 11;
        public const int NB_FrictionHide = 12;
        public const int NB_GuideEnd = 13;
        public const int NB_GuideHiddenConnection = 14;

        public const int CAT_Normal = 0;
        public const int CAT_Long = 1;
        public const int CAT_Connection = 2;
        public const int CAT_Flick = 3;
        public const int CAT_Friction = 4;
        public const int CAT_FrictionLong = 6;
        public const int CAT_FrictionFlick = 8;

        private static readonly JsonSerializerOptions WriteOptions = new()
        {
            WriteIndented = false,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public static bool IsGuideNode(int baseType)
        {
            return baseType == NB_Guide || baseType == NB_GuideEnd || baseType == NB_GuideHiddenConnection;
        }

        public static bool IsTraceNode(int baseType)
        {
            return baseType == NB_Friction || baseType == NB_FrictionFlick
                   || baseType == NB_FrictionLong || baseType == NB_FrictionHideLong
                   || baseType == NB_FrictionHide;
        }

        /// <summary>判断音符角色：Single / LongHead / LongTail / Middle / None</summary>
        public static string Role(JsonNode n)
        {
            int prev = ReadInt(n, "previousConnectionId", -1);
            int next = ReadInt(n, "nextConnectionId", -1);
            if (prev == -1 && next == -1) return "Single";
            if (prev == -1) return "LongHead";
            if (next == -1) return "LongTail";
            return "Middle";
        }

        public static int ReadInt(JsonNode n, string name, int def)
        {
            var v = n?[name];
            if (v == null) return def;
            try { return v.GetValue<int>(); } catch { }
            try { return (int)v.GetValue<double>(); } catch { }
            return def;
        }

        /// <summary>统计一个谱面里各类音符数量</summary>
        public static ChartStats Analyze(JsonArray notes)
        {
            var s = new ChartStats();
            if (notes == null) return s;
            foreach (var n in notes)
            {
                if (n == null) continue;
                s.Notes++;
                int bt = ReadInt(n, "noteBaseType", -1);
                int cat = ReadInt(n, "category", -1);
                string role = Role(n);

                if (IsGuideNode(bt)) { s.Guide++; continue; }
                if (IsTraceNode(bt)) { s.AlreadyTrace++; continue; }
                // 与 Apply 保持一致：接力跳过点、长条内连击段不参与转换计数
                if ((n["isSkip"]?.GetValue<bool>() ?? false) || bt == NB_LongHoldCombo) continue;

                if (role == "Single")
                {
                    if (bt == NB_Normal && (cat == 0 || cat == 1)) s.Tap++;
                    else if (bt == NB_Flick) s.Flick++;
                }
                else if (role == "LongHead")
                {
                    if (bt == NB_Long || bt == NB_Flick) s.LongHead++;
                }
                else if (role == "LongTail")
                {
                    if (bt == NB_Normal && (cat == 0 || cat == 1)) s.LongTail++;
                    else if (bt == NB_Flick) s.LongTail++;
                    else if (bt == NB_Long) s.LongTail++; // 极少见：无尾的长条
                }
            }
            return s;
        }

        /// <summary>执行转换（原地修改 JsonArray），返回各类改动数量</summary>
        public static ConvertResult Apply(JsonArray notes, ConvertOptions opt)
        {
            var r = new ConvertResult();
            if (notes == null) return r;

            foreach (var n in notes)
            {
                if (n == null) continue;
                int bt = ReadInt(n, "noteBaseType", -1);
                int cat = ReadInt(n, "category", -1);
                bool isSkip = (n["isSkip"]?.GetValue<bool>() ?? false);
                if (isSkip) continue;                    // 隐形接力点保持原样
                if (IsGuideNode(bt)) continue;           // Guide 导引线不动
                if (bt == NB_LongHoldCombo) continue;    // 长条内部连击段不动

                string role = Role(n);

                if (role == "Single")
                {
                    if (bt == NB_Normal && (cat == 0 || cat == 1))
                    {
                        if (!opt.TapToTrace) continue;
                        Set(n, NB_Friction, CAT_Friction, opt);
                        r.Tap++;
                    }
                    else if (bt == NB_Flick)
                    {
                        if (!opt.FlickToTrace) continue;
                        Set(n, NB_FrictionFlick, CAT_FrictionFlick, opt);
                        r.Flick++;
                    }
                }
                else if (role == "LongHead")
                {
                    if (bt == NB_Long || bt == NB_Flick)
                    {
                        if (!opt.LongHeadToTrace) continue;
                        if (bt == NB_Flick)
                            Set(n, NB_FrictionFlick, CAT_FrictionFlick, opt);
                        else
                            Set(n, NB_FrictionLong, CAT_FrictionLong, opt);
                        r.LongHead++;
                    }
                }
                else if (role == "LongTail")
                {
                    if (!opt.LongTailToTrace) continue;
                    if (bt == NB_Normal && (cat == 0 || cat == 1))
                    {
                        Set(n, NB_Friction, CAT_Friction, opt);
                        r.LongTail++;
                    }
                    else if (bt == NB_Flick)
                    {
                        Set(n, NB_FrictionFlick, CAT_FrictionFlick, opt);
                        r.LongTail++;
                    }
                    else if (bt == NB_Long)
                    {
                        // 部分谱面（或格式转换生成的谱）把长条结尾也标成 Long(2)，
                        // 而不是标准的 End(1)/FlickEnd(3)；按 Trace 尾处理，否则会漏一个尾判。
                        Set(n, NB_Friction, CAT_Friction, opt);
                        r.LongTail++;
                    }
                }
                else
                {
                    // Middle：连线中段(Connection/HiddenConnection)保持不动，
                    // 它们本来就是 Trace 长条的组成部分。
                    continue;
                }
            }
            return r;
        }

        private static void Set(JsonNode n, int baseType, int category, ConvertOptions opt)
        {
            n["noteBaseType"] = baseType;
            n["category"] = category;

            if (opt.Color == ColorMode.ForceDefault)
                n["type"] = 0;
            else if (opt.Color == ColorMode.ForceCritical)
                n["type"] = 1;
            // Keep：type 原样保留 -> 绿线还是绿线，黄(CRITICAL)还是黄的
        }

        /// <summary>读取 score.json 的 NoteList</summary>
        public static JsonArray LoadNotes(string scorePath, out JsonNode root)
        {
            string text = File.ReadAllText(scorePath);
            root = JsonNode.Parse(text);
            return root?["NoteList"] as JsonArray;
        }

        public static void Save(string scorePath, JsonNode root)
        {
            // 谱面变了，旧的 FC(全连) 标记就作废了，清掉避免游戏误显示
            if (root is JsonObject obj && obj.ContainsKey("FullComboDataHash"))
                obj["FullComboDataHash"] = null;

            string tmp = scorePath + ".tmp";
            File.WriteAllText(tmp, root.ToJsonString(WriteOptions), new System.Text.UTF8Encoding(false));
            File.Move(tmp, scorePath, true);
        }

        /// <summary>备份 score.json，返回备份文件路径</summary>
        public static string Backup(string scorePath)
        {
            string bak = scorePath + ".bak-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
            File.Copy(scorePath, bak, true);
            return bak;
        }

        /// <summary>找最新的备份</summary>
        public static string LatestBackup(string scorePath)
        {
            string dir = Path.GetDirectoryName(scorePath);
            string name = Path.GetFileName(scorePath);
            if (dir == null || !Directory.Exists(dir)) return null;
            return Directory.GetFiles(dir, name + ".bak-*")
                            .OrderByDescending(f => f)
                            .FirstOrDefault();
        }

        /// <summary>转换一个完整谱面文件夹，返回结果</summary>
        public static ConvertResult ConvertFolder(string chartDir, ConvertOptions opt, bool backup)
        {
            string scorePath = Path.Combine(chartDir, "score.json");
            var notes = LoadNotes(scorePath, out JsonNode root);
            var result = Apply(notes, opt);
            if (result.Total > 0)
            {
                if (backup) Backup(scorePath);
                Save(scorePath, root);
            }
            return result;
        }

        // ================= 音频体检 =================
        // OpenSekai 只支持 .ogg / .mp3 / .wav（见 CustomMusicScoreEntry.ResolveAudioType），
        // 其它格式（m4a / flac / aac…）会在“开始游玩/自动游玩”时报
        // “找不到音频文件 / 无法加载音频文件”，跟谱面内容无关。
        public static readonly string[] SupportedAudioExt = { ".ogg", ".mp3", ".wav" };
        public static readonly string[] ConvertibleAudioExt = { ".m4a", ".flac", ".aac", ".wma", ".opus", ".mp4", ".aiff", ".aif", ".m4b", ".webm" };

        public sealed class AudioInfo
        {
            public string FileName;      // manifest 里写的名字
            public string FullPath;
            public bool Exists;
            public bool Supported;
            public string Problem;       // 空 = 正常
        }

        public static string ReadAudioFileName(string chartDir)
        {
            try
            {
                string mp = Path.Combine(chartDir, "manifest.json");
                if (!File.Exists(mp)) return "audio.mp3";
                var m = JsonNode.Parse(File.ReadAllText(mp));
                string name = m?["audioFileName"]?.GetValue<string>();
                return string.IsNullOrWhiteSpace(name) ? "audio.mp3" : name;
            }
            catch { return "audio.mp3"; }
        }

        public static AudioInfo CheckAudio(string chartDir)
        {
            var info = new AudioInfo();
            info.FileName = ReadAudioFileName(chartDir);
            info.FullPath = Path.Combine(chartDir, Path.GetFileName(info.FileName));
            info.Exists = File.Exists(info.FullPath);
            string ext = Path.GetExtension(info.FullPath).ToLowerInvariant();
            info.Supported = Array.IndexOf(SupportedAudioExt, ext) >= 0;
            if (!info.Exists) info.Problem = "音频文件不存在";
            else if (!info.Supported) info.Problem = $"格式不支持（{ext}）";
            return info;
        }

        /// <summary>找一个可以转码的音频文件（m4a/flac 等）</summary>
        public static string FindConvertibleAudio(string chartDir)
        {
            var info = CheckAudio(chartDir);
            if (info.Exists && !info.Supported) return info.FullPath;
            foreach (string f in Directory.GetFiles(chartDir))
            {
                if (Array.IndexOf(ConvertibleAudioExt, Path.GetExtension(f).ToLowerInvariant()) >= 0)
                    return f;
            }
            return null;
        }

#if OSTC_CORE
        // 苹果/iOS 沙盒禁止启动外部进程：跨平台核心里直接禁用 ffmpeg 探测。
        public static bool HasFfmpeg() => false;
#else
        public static bool HasFfmpeg()
        {
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo("ffmpeg", "-version")
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                using var p = System.Diagnostics.Process.Start(psi);
                if (p == null) return false;
                string outp = p.StandardOutput.ReadToEnd();
                p.WaitForExit(8000);
                return outp.Contains("ffmpeg", StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }
#endif

#if OSTC_CORE
        /// <summary>iOS/跨平台核心不启动外部 ffmpeg（沙盒禁止子进程），仅给出提示。</summary>
        public static bool FixAudio(string chartDir, out string message)
        {
            message = "当前苹果版不支持调用外部 ffmpeg 转码，请先在电脑上把音频转成 mp3/ogg/wav 后再导入。";
            return false;
        }
#else
        /// <summary>用 ffmpeg 把不支持的音频转成 audio_fixed.mp3，并改 manifest.audioFileName</summary>
        public static bool FixAudio(string chartDir, out string message)
        {
            message = "";
            string src = FindConvertibleAudio(chartDir);
            if (src == null) { message = "没有找到需要转换的音频文件。"; return false; }

            string dst = Path.Combine(chartDir, "audio_fixed.mp3");
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo("ffmpeg")
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                psi.ArgumentList.Add("-y");
                psi.ArgumentList.Add("-i"); psi.ArgumentList.Add(src);
                psi.ArgumentList.Add("-vn");
                psi.ArgumentList.Add("-c:a"); psi.ArgumentList.Add("libmp3lame");
                psi.ArgumentList.Add("-b:a"); psi.ArgumentList.Add("192k");
                psi.ArgumentList.Add(dst);

                using var p = System.Diagnostics.Process.Start(psi);
                if (p == null) { message = "无法启动 ffmpeg。"; return false; }
                p.StandardError.ReadToEnd();
                p.WaitForExit(180000);
                if (!File.Exists(dst)) { message = "ffmpeg 转换失败（输出文件没有生成）。"; return false; }
            }
            catch (Exception ex)
            {
                message = "调用 ffmpeg 失败：" + ex.Message;
                return false;
            }

            // 改 manifest
            string mp = Path.Combine(chartDir, "manifest.json");
            if (File.Exists(mp))
            {
                File.Copy(mp, mp + ".bak-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"), true);
                var node = JsonNode.Parse(File.ReadAllText(mp));
                if (node is JsonObject obj)
                {
                    obj["audioFileName"] = "audio_fixed.mp3";
                    File.WriteAllText(mp, node.ToJsonString(new JsonSerializerOptions
                    {
                        WriteIndented = true,
                        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                    }), new System.Text.UTF8Encoding(false));
                }
            }
            message = $"{Path.GetFileName(src)} → audio_fixed.mp3（manifest 已更新）";
            return true;
        }
#endif
    }
}

