using System.Text;

namespace OpenSekaiTraceTool
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            AppSettings.Load();

            // 隐藏自检：发布后的单文件/混淆 exe 用 `exe --selftest-settings` 验证设置读写，
            // 结果写到 %TEMP%\ostc_selftest.txt，不打开主窗口。
            if (args != null && args.Length > 0 && args[0] == "--selftest-settings")
            {
                RunSettingsSelfTest();
                return;
            }

            ApplicationConfiguration.Initialize(); // = EnableVisualStyles + SetCompatibleTextRenderingDefault(false) + DPI

            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) =>
                MessageBox.Show("出错了：\n" + e.Exception.Message, "OpenSekai Trace 一键转换器",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);

            Application.Run(new MainForm());
        }

        private static void RunSettingsSelfTest()
        {
            var sb = new StringBuilder();
            sb.AppendLine("selftest time: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            try { sb.AppendLine("ProcessPath=" + Environment.ProcessPath); } catch { }
            try { sb.AppendLine("ExecutablePath=" + Application.ExecutablePath); } catch { }
            sb.AppendLine("BaseDirectory=" + AppContext.BaseDirectory);
            sb.AppendLine("SettingsPath=" + AppSettings.DiagnosticsPath);
            sb.AppendLine("before: lang=" + AppSettings.Language
                + " font=" + AppSettings.FontFamilyName + " size=" + AppSettings.FontSize);

            // 用字号做一次“改值 → 保存 → 重载”往返，证明混淆版手动 JSON 写入/读取确实生效
            float origSize = AppSettings.FontSize;
            AppSettings.FontSize = 10.5F;
            bool ok = AppSettings.Save(out string err);
            sb.AppendLine("Save(size=10.5) => " + ok + (err == null ? "" : ("  ERROR=" + err)));

            AppSettings.Load();
            sb.AppendLine("after reload: lang=" + AppSettings.Language
                + " font=" + AppSettings.FontFamilyName + " size=" + AppSettings.FontSize);

            // 恢复用户原始字号并写回
            AppSettings.FontSize = origSize;
            AppSettings.Save(out _);
            AppSettings.Load();
            sb.AppendLine("restored: size=" + AppSettings.FontSize);

            try
            {
                sb.AppendLine("---- file content ----");
                sb.AppendLine(File.ReadAllText(AppSettings.DiagnosticsPath, Encoding.UTF8));
            }
            catch (Exception ex) { sb.AppendLine("readback fail: " + ex); }

            string report = Path.Combine(Path.GetTempPath(), "ostc_selftest.txt");
            File.WriteAllText(report, sb.ToString(), new UTF8Encoding(false));
        }
    }
}
