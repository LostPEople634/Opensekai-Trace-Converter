namespace OpenSekaiTraceTool
{
    /// <summary>选择目标格式并转码替换的对话框</summary>
    public class AudioConvertDialog : Form
    {
        private readonly List<(string dir, string title)> charts;
        private Label lblInfo;
        private Label lblState;
        private Button btnOgg, btnMp3, btnWav, btnCancel;
        private TextBox txtLog;

        public AudioConvertDialog(List<(string dir, string title)> charts)
        {
            this.charts = charts;
            BuildUi();
        }

        private void BuildUi()
        {
            Text = L.T("cv_title");
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(560, 330);
            Font = new Font("Microsoft YaHei UI", 9F);
            BackColor = Color.FromArgb(246, 247, 250);

            string ff = AudioTranscoder.FindFfmpeg();
            string engineText = ff != null ? L.T("cv_engine_ff") : L.T("cv_engine_builtin");

            lblInfo = new Label
            {
                Location = new Point(16, 12),
                Size = new Size(528, 56),
                Text = charts.Count == 1
                    ? L.T("cv_info_one", charts[0].title, TraceConverter.CheckAudio(charts[0].dir).FileName)
                    : L.T("cv_info_many", charts.Count)
            };

            lblState = new Label
            {
                Location = new Point(16, 66),
                Size = new Size(528, 34),
                Text = engineText,
                ForeColor = Color.FromArgb(90, 90, 90)
            };

            var lblTip = new Label
            {
                Location = new Point(16, 104),
                Size = new Size(528, 20),
                Text = L.T("cv_tip")
            };

            btnOgg = MakeFormatButton(".ogg", 16, 132, L.T("cv_ogg_tip"));
            btnMp3 = MakeFormatButton(".mp3", 196, 132, L.T("cv_mp3_tip"));
            btnWav = MakeFormatButton(".wav", 376, 132, L.T("cv_wav_tip"));

            btnOgg.Click += (s, e) => Run(AudioFormat.Ogg);
            btnMp3.Click += (s, e) => Run(AudioFormat.Mp3);
            btnWav.Click += (s, e) => Run(AudioFormat.Wav);

            txtLog = new TextBox
            {
                Location = new Point(16, 206),
                Size = new Size(528, 74),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.White,
                Font = new Font("Consolas", 9F)
            };

            btnCancel = new Button
            {
                Text = L.T("cv_close"),
                Location = new Point(452, 288),
                Size = new Size(92, 30),
                DialogResult = DialogResult.Cancel
            };

            Controls.AddRange(new Control[] { lblInfo, lblState, lblTip, btnOgg, btnMp3, btnWav, txtLog, btnCancel });
            CancelButton = btnCancel;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (AppSettings.ClassicControls) ClassicTheme.ApplyAll(this);
        }

        private Button MakeFormatButton(string text, int x, int y, string tip)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(168, 44),
                BackColor = Color.FromArgb(232, 240, 254),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold)
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(150, 180, 230);
            var sub = new Label
            {
                Text = tip,
                Location = new Point(x, y + 46),
                Size = new Size(168, 18),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.Gray
            };
            Controls.Add(sub);
            return btn;
        }

        private void Log(string s) => txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {s}{Environment.NewLine}");

        private void Run(AudioFormat fmt)
        {
            btnOgg.Enabled = btnMp3.Enabled = btnWav.Enabled = false;
            Cursor = Cursors.WaitCursor;
            int ok = 0;
            try
            {
                foreach (var c in charts)
                {
                    Log(L.T("cv_start", c.title, AudioTranscoder.FormatName(fmt)));
                    Application.DoEvents();
                    try
                    {
                        if (AudioTranscoder.ConvertAndApply(c.dir, fmt, out string msg, out string engine))
                        {
                            ok++;
                            Log("  " + L.T("cv_ok_prefix", msg));
                        }
                        else Log("  " + L.T("cv_fail_prefix", msg));
                    }
                    catch (Exception ex) { Log("  " + L.T("cv_fail_prefix", ex.Message)); }
                }
            }
            finally
            {
                Cursor = Cursors.Default;
                btnOgg.Enabled = btnMp3.Enabled = btnWav.Enabled = true;
            }

            Log(L.T("cv_done", ok, charts.Count));
            if (ok > 0)
                DialogResult = DialogResult.OK;
        }
    }
}


