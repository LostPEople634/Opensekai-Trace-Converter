namespace OpenSekaiTraceTool
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            AppSettings.Load();

            if (AppSettings.ClassicControls)
            {
                // 经典控件模式：不启用视觉样式。
                //（但 WinForms 在 .NET 上默认还是走系统主题，所以还要在窗口显示后剥掉主题，
                //  见 MainForm.OnShown 里的 ClassicTheme.Apply）
                Application.SetHighDpiMode(HighDpiMode.SystemAware);
                Application.SetCompatibleTextRenderingDefault(false);
            }
            else
            {
                ApplicationConfiguration.Initialize(); // = EnableVisualStyles + SetCompatibleTextRenderingDefault(false) + DPI
            }

            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) =>
                MessageBox.Show("出错了：\n" + e.Exception.Message, "OpenSekai Trace 一键转换器",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);

            Application.Run(new MainForm());
        }
    }
}
