using System.Runtime.InteropServices;
using System.Text.Json;

namespace OpenSekaiTraceTool
{
    /// <summary>程序设置（保存在 %APPDATA%\OpenSekaiTraceTool\settings.json）</summary>
    public static class AppSettings
    {
        public static bool ClassicControls { get; set; }

        /// <summary>Win11 模式下的界面字体（经典模式固定宋体，此项不生效）</summary>
        public static string FontFamilyName { get; set; } = "Microsoft YaHei UI";
        public static float FontSize { get; set; } = 9F;

        /// <summary>界面语言：zh-Hans / zh-Hant / en / ru</summary>
        public static string Language { get; set; } = L.ZhHans;

        private static string Dir => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OpenSekaiTraceTool");

        private static string FilePath => Path.Combine(Dir, "settings.json");

        public static void Load()
        {
            try
            {
                if (!File.Exists(FilePath)) { L.Lang = Language; return; }
                using var doc = JsonDocument.Parse(File.ReadAllText(FilePath));
                var root = doc.RootElement;
                if (root.TryGetProperty("classicControls", out var v))
                    ClassicControls = v.ValueKind == JsonValueKind.True;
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

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllText(FilePath, JsonSerializer.Serialize(new
                {
                    classicControls = ClassicControls,
                    language = Language,
                    fontFamily = FontFamilyName,
                    fontSize = FontSize
                }, new JsonSerializerOptions { WriteIndented = true }), new System.Text.UTF8Encoding(false));
            }
            catch { }
        }
    }

    /// <summary>经典（无主题 / 老式 Win32）控件外观</summary>
    public static class ClassicTheme
    {
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

        private const int WM_THEMECHANGED = 0x031A;

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        // 老式点阵观感的字体：宋体 9pt（中文，小字号下走点阵笔画）、新宋体给等宽日志框
        private static Font uiFont, logFont, bigFont, monoFont;

        private static string PickFont(params string[] names)
        {
            foreach (string n in names)
            {
                try
                {
                    using var f = new FontFamily(n);
                    return n;
                }
                catch { }
            }
            return SystemFonts.DefaultFont.FontFamily.Name;
        }

        public static Font UiFont => uiFont ??= new Font(PickFont("宋体", "SimSun", "新宋体"), 9F);
        public static Font LogFont => logFont ??= new Font(PickFont("新宋体", "NSimSun", "宋体", "SimSun"), 9F);
        public static Font BigFont => bigFont ??= new Font(PickFont("宋体", "SimSun"), 12F, FontStyle.Bold);
        public static Font MonoFont => monoFont ??= new Font(PickFont("新宋体", "NSimSun", "宋体"), 9F);

        /// <summary>把控件树上的主题全部剥掉，变成经典外观</summary>
        public static void Apply(Control root)
        {
            if (root == null) return;
            try
            {
                if (root.IsHandleCreated)
                {
                    SetWindowTheme(root.Handle, "", "");
                    SendMessage(root.Handle, WM_THEMECHANGED, IntPtr.Zero, IntPtr.Zero);
                }
                foreach (Control c in root.Controls) Apply(c);
            }
            catch { }
        }

        /// <summary>把控件树上的字体换成老式点阵观感字体</summary>
        public static void ApplyFonts(Control root)
        {
            if (root == null) return;
            try
            {
                if (root is TextBoxBase) root.Font = LogFont;                 // 输入框 / 日志框
                else if (root is Button b && b.Font.Bold && b.Font.Size >= 11F) root.Font = BigFont; // 主按钮
                else if (root is Label l && l.Font.Name == "Consolas") root.Font = MonoFont;
                else root.Font = UiFont;
                foreach (Control c in root.Controls) ApplyFonts(c);
            }
            catch { }
        }

        /// <summary>一次性套用：经典外观 + 点阵字体</summary>
        public static void ApplyAll(Control root)
        {
            ApplyFonts(root);
            Apply(root);
            root.PerformLayout();
        }
    }
}
