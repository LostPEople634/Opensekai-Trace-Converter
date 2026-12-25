using System.Diagnostics;
using System.Text.Json.Nodes;
using Windows.Media.MediaProperties;
using Windows.Media.Transcoding;

namespace OpenSekaiTraceTool
{
    public enum AudioFormat { Ogg, Mp3, Wav }

    public static class AudioTranscoder
    {
        public static string FormatName(AudioFormat f) => f switch
        {
            AudioFormat.Ogg => "ogg",
            AudioFormat.Wav => "wav",
            _ => "mp3"
        };

        // ---------------- 引擎 1：ffmpeg ----------------
        private static string cachedFfmpeg;
        private static bool ffmpegProbed;

        public static string FindFfmpeg()
        {
            if (ffmpegProbed) return cachedFfmpeg;
            ffmpegProbed = true;

            var candidates = new List<string>();
            string pathVar = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string p in pathVar.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                try { candidates.Add(Path.Combine(p.Trim(), "ffmpeg.exe")); } catch { }
            }
            candidates.Add(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                @"Microsoft\WinGet\Links\ffmpeg.exe"));
            candidates.Add(@"C:\ffmpeg\bin\ffmpeg.exe");
            candidates.Add(@"C:\Program Files\ffmpeg\bin\ffmpeg.exe");
            candidates.Add(@"C:\Program Files (x86)\ffmpeg\bin\ffmpeg.exe");

            foreach (string c in candidates)
            {
                try { if (File.Exists(c)) { cachedFfmpeg = c; return c; } } catch { }
            }
            return null;
        }

        public static bool HasBuiltInEngine => true; // Windows 媒体转换器（mp3 / wav）

        private static bool FfmpegConvert(string ffmpeg, string src, string dst, AudioFormat fmt, out string message, double preDelaySec = 0)
        {
            message = "";
            try
            {
                var psi = new ProcessStartInfo(ffmpeg)
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                psi.ArgumentList.Add("-y");
                psi.ArgumentList.Add("-i"); psi.ArgumentList.Add(src);
                psi.ArgumentList.Add("-vn");

                // 在音频开头补一段静音（用于负谱面偏移：让音频延后）
                if (preDelaySec > 0.001)
                {
                    int delayMs = (int)Math.Round(preDelaySec * 1000.0);
                    psi.ArgumentList.Add("-af");
                    psi.ArgumentList.Add($"aformat=channel_layouts=stereo,adelay={delayMs}|{delayMs}");
                }

                switch (fmt)
                {
                    case AudioFormat.Ogg:
                        psi.ArgumentList.Add("-c:a"); psi.ArgumentList.Add("libvorbis");
                        psi.ArgumentList.Add("-q:a"); psi.ArgumentList.Add("6");
                        break;
                    case AudioFormat.Wav:
                        psi.ArgumentList.Add("-c:a"); psi.ArgumentList.Add("pcm_s16le");
                        break;
                    default:
                        psi.ArgumentList.Add("-c:a"); psi.ArgumentList.Add("libmp3lame");
                        psi.ArgumentList.Add("-b:a"); psi.ArgumentList.Add("192k");
                        break;
                }
                psi.ArgumentList.Add(dst);

                using var p = Process.Start(psi);
                if (p == null) { message = "无法启动 ffmpeg。"; return false; }
                string err = p.StandardError.ReadToEnd();
                p.StandardOutput.ReadToEnd();
                p.WaitForExit(600000);

                if (!File.Exists(dst) || new FileInfo(dst).Length < 1024)
                {
                    message = "ffmpeg 没能生成有效音频：" + LastLines(err, 3);
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                message = "ffmpeg 出错：" + ex.Message;
                return false;
            }
        }

        private static string LastLines(string s, int n)
        {
            if (string.IsNullOrWhiteSpace(s)) return "(无输出)";
            var lines = s.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            return string.Join(" | ", lines.Skip(Math.Max(0, lines.Length - n)).Select(x => x.Trim()));
        }

        // ---------------- 引擎 2：Windows 媒体转换器（系统自带） ----------------
        private static bool WindowsConvert(string src, string dst, AudioFormat fmt, out string message)
        {
            message = "";
            if (fmt == AudioFormat.Ogg)
            {
                message = "系统自带引擎不能生成 .ogg（它只支持 mp3 / wav）。";
                return false;
            }
            try
            {
                string innerMsg = "";
                bool ok = Task.Run(async () =>
                {
                    var inFile = await Windows.Storage.StorageFile.GetFileFromPathAsync(src);
                    var folder = await Windows.Storage.StorageFolder.GetFolderFromPathAsync(Path.GetDirectoryName(dst));
                    var outFile = await folder.CreateFileAsync(Path.GetFileName(dst),
                        Windows.Storage.CreationCollisionOption.ReplaceExisting);

                    MediaEncodingProfile profile = fmt == AudioFormat.Wav
                        ? MediaEncodingProfile.CreateWav(AudioEncodingQuality.High)
                        : MediaEncodingProfile.CreateMp3(AudioEncodingQuality.High);

                    var transcoder = new MediaTranscoder { HardwareAccelerationEnabled = false };
                    var prepared = await transcoder.PrepareFileTranscodeAsync(inFile, outFile, profile);
                    if (!prepared.CanTranscode)
                    {
                        innerMsg = "系统自带引擎不支持这个源文件（" + prepared.FailureReason + "）。";
                        return false;
                    }
                    await prepared.TranscodeAsync();
                    if (!File.Exists(dst) || new FileInfo(dst).Length < 1024)
                    {
                        innerMsg = "系统自带引擎没有生成有效音频。";
                        return false;
                    }
                    return true;
                }).GetAwaiter().GetResult();

                message = innerMsg;
                return ok;
            }
            catch (Exception ex)
            {
                message = "系统自带引擎出错：" + ex.Message;
                return false;
            }
        }

        /// <summary>转码：先 ffmpeg，失败则回落到系统自带引擎。preDelaySec&gt;0 时在音频开头补静音（仅 ffmpeg 引擎支持）。</summary>
        public static bool Convert(string src, string dst, AudioFormat fmt, out string engineUsed, out string message, double preDelaySec = 0)
        {
            engineUsed = "";
            message = "";
            if (!File.Exists(src)) { message = "源音频不存在：" + src; return false; }
            if (File.Exists(dst)) { try { File.Delete(dst); } catch { } }

            bool needDelay = preDelaySec > 0.001;
            string ff = FindFfmpeg();
            if (ff != null)
            {
                if (FfmpegConvert(ff, src, dst, fmt, out message, preDelaySec))
                {
                    engineUsed = "ffmpeg";
                    return true;
                }
            }

            // 补静音只有 ffmpeg 能做；不能让不带延迟的系统转码冒充对齐成功
            if (needDelay)
            {
                message = (ff == null ? "未找到 ffmpeg，无法给音频补静音。" : "ffmpeg 补静音转码失败：" + message);
                return false;
            }

            string ffMsg = message;

            if (WindowsConvert(src, dst, fmt, out message))
            {
                engineUsed = "Windows 媒体转换器（自带）";
                return true;
            }

            message = (ff == null ? "没找到 ffmpeg。" : "ffmpeg 失败：" + ffMsg + "\n") + "自带引擎也没成功：" + message;
            return false;
        }

        // ---------------- 把转好的音频接到谱面上 ----------------
        /// <summary>转码并替换到谱面（改 manifest.audioFileName，原文件保留，manifest 备份）</summary>
        public static bool ConvertAndApply(string chartDir, AudioFormat fmt, out string message, out string engineUsed)
        {
            message = ""; engineUsed = "";

            var info = TraceConverter.CheckAudio(chartDir);
            string src = TraceConverter.FindConvertibleAudio(chartDir);
            if (src == null) { message = "这张谱没有需要转换的音频（当前已是支持格式或没有音频文件）。"; return false; }

            string newName = "audio_converted." + FormatName(fmt);
            string dst = Path.Combine(chartDir, newName);

            if (!Convert(src, dst, fmt, out engineUsed, out message)) return false;

            // 改 manifest
            string mp = Path.Combine(chartDir, "manifest.json");
            if (File.Exists(mp))
            {
                File.Copy(mp, mp + ".bak-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"), true);
                var node = JsonNode.Parse(File.ReadAllText(mp));
                if (node is JsonObject obj)
                {
                    obj["audioFileName"] = newName;
                    File.WriteAllText(mp, node.ToJsonString(new System.Text.Json.JsonSerializerOptions
                    {
                        WriteIndented = true,
                        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                    }), new System.Text.UTF8Encoding(false));
                }
            }
            message = $"{Path.GetFileName(src)} → {newName}（{engineUsed}，{new FileInfo(dst).Length / 1024 / 1024.0:F1} MB）";
            return true;
        }
    }
}
