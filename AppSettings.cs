using System.Text.Json;

namespace OpenSekaiTraceTool
{
    /// <summary>程序设置（保存在 %APPDATA%\OpenSekaiTraceTool\settings.json）</summary>
    public static class AppSettings
    {
        /// <summary>界面字体（可在“设置”里更改）</summary>
        public static string FontFamilyName { get; set; } = "Microsoft YaHei UI";
        public static float FontSize { get; set; } = 9F;

        /// <summary>界面语言：zh-Hans / zh-Hant / en / ru</summary>
        public static string Language { get; set; } = L.ZhHans;

        /// <summary>平台注入的数据目录（iOS 等沙盒平台由启动代码设置）；为 null 时沿用 Windows 的 %APPDATA%。</summary>
        public static string DataDirectoryOverride;

        private static string Dir => DataDirectoryOverride ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OpenSekaiTraceTool");

        private static string FilePath => Path.Combine(Dir, "settings.json");

        public static void Load()
        {
            try
            {
                if (!File.Exists(FilePath)) { L.Lang = Language; return; }
                using var doc = JsonDocument.Parse(File.ReadAllText(FilePath));
                var root = doc.RootElement;
                if (root.TryGetProperty("language", out var lg) && lg.ValueKind == JsonValueKind.String)
                {
                    string s = lg.GetString();
                    if (L.AllLangs.Contains(s)) Language = s;
                }
                if (root.TryGetProperty("fontFamily", out var ff) && ff.ValueKind == JsonValueKind.String)
                {
                    string s = ff.GetString();
                    if (!string.IsNullOrWhiteSpace(s)) FontFamilyName = s;
                }
                if (root.TryGetProperty("fontSize", out var fs) && fs.ValueKind == JsonValueKind.Number)
                {
                    double d = fs.GetDouble();
                    if (d >= 7 && d <= 20) FontSize = (float)d;
                }
            }
            catch { }
            L.Lang = Language;
        }

        public static string DiagnosticsPath => FilePath;

        public static bool Save() => Save(out _);

        /// <summary>手动用 Utf8JsonWriter 写出设置：不依赖反射/匿名类型构造参数名，
        /// 即使经过 Obfuscar 混淆、裁剪或单文件发布，也不会因参数名丢失而抛 NotSupportedException。
        /// 失败时返回 false 并把完整异常写入 %TEMP%\OpenSekaiTraceTool_settings_error.log（不再静默吞掉）。</summary>
        public static bool Save(out string error)
        {
            error = null;
            try
            {
                Directory.CreateDirectory(Dir);
                using (var fs = new FileStream(FilePath, FileMode.Create, FileAccess.Write, FileShare.None))
                using (var w = new Utf8JsonWriter(fs, new JsonWriterOptions { Indented = true }))
                {
                    w.WriteStartObject();
                    w.WriteString("language", string.IsNullOrEmpty(Language) ? L.ZhHans : Language);
                    w.WriteString("fontFamily", string.IsNullOrWhiteSpace(FontFamilyName) ? "Microsoft YaHei UI" : FontFamilyName);
                    w.WriteNumber("fontSize", FontSize);
                    w.WriteEndObject();
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.GetType().Name + ": " + ex.Message;
                try
                {
                    string logPath = Path.Combine(Path.GetTempPath(), "OpenSekaiTraceTool_settings_error.log");
                    File.AppendAllText(logPath,
                        $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Save failed to {FilePath}{Environment.NewLine}{ex}{Environment.NewLine}");
                }
                catch { }
                return false;
            }
        }
    }
}
