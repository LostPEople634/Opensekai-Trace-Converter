namespace OpenSekaiTraceTool
{
    /// <summary>主界面曲库里的一张谱（目录 + 显示信息）</summary>
    public class LibrarySong
    {
        public string Dir;
        public string Title;
        public string Diff;
        public LibrarySong(string dir, string title, string diff)
        {
            Dir = dir; Title = title; Diff = diff;
        }
        public override string ToString()
            => string.IsNullOrWhiteSpace(Diff) ? Title : $"{Title}    [{Diff}]";
    }

    /// <summary>谱面转换窗口：把 .sus / .sekai / .usc / .zip 互转，并可导出舞萌 Simai 文件夹</summary>
    public class ChartConvertDialog : Form
    {
        private readonly List<LibrarySong> library;
        private ListBox lstFiles;
        private RadioButton rbSus, rbSekai, rbUsc, rbZip, rbMai;
        private GroupBox pnlMai;
        private RadioButton rbMaiSingle, rbMaiSpread, rbMaiTwo;
        private NumericUpDown nudSingle, nudA, nudB, nudLevel, nudOffset;
        private TextBox txtOut, txtLog;
        private Button btnAdd, btnClear, btnLib, btnOut, btnConvert, btnClose;
        private Label lblFiles, lblTarget, lblOut, lblHint, lblAnd, lblLevel, lblOffset, lblOffsetTip;

        public ChartConvertDialog(List<LibrarySong> library = null)
        {
            this.library = library ?? new List<LibrarySong>();
            BuildUi();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (AppSettings.ClassicControls) ClassicTheme.ApplyAll(this);
        }

        private void BuildUi()
        {
            Text = L.T("cv2_title");
            ClientSize = new Size(680, 684);
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            Font = new Font("Microsoft YaHei UI", 9F);

            lblFiles = new Label { Text = L.T("cv2_files"), Location = new Point(14, 12), AutoSize = true, Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold) };
            lstFiles = new ListBox
            {
                Location = new Point(14, 36),
                Size = new Size(652, 150),
                SelectionMode = SelectionMode.MultiExtended,
                HorizontalScrollbar = true,
                BackColor = Color.White
            };

            btnAdd = new Button { Text = L.T("cv2_add"), Location = new Point(14, 194), Size = new Size(150, 30) };
            btnAdd.Click += (s, e) => AddFiles();
            btnClear = new Button { Text = L.T("cv2_clear"), Location = new Point(174, 194), Size = new Size(110, 30) };
            btnClear.Click += (s, e) => lstFiles.Items.Clear();
            btnLib = new Button { Text = L.T("cv2_lib"), Location = new Point(294, 194), Size = new Size(150, 30) };
            btnLib.Click += (s, e) => PickFromLibrary();

            lblTarget = new Label { Text = L.T("cv2_target"), Location = new Point(14, 234), AutoSize = true, Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold) };
            rbSus = new RadioButton { Location = new Point(20, 258), Size = new Size(130, 24), Text = L.T("cv2_rb_sus") };
            rbSekai = new RadioButton { Location = new Point(152, 258), Size = new Size(185, 24), Text = L.T("cv2_rb_sekai") };
            rbUsc = new RadioButton { Location = new Point(340, 258), Size = new Size(120, 24), Text = L.T("cv2_rb_usc") };
            rbZip = new RadioButton { Location = new Point(462, 258), Size = new Size(150, 24), Checked = true, Text = L.T("cv2_rb_zip") };
            rbMai = new RadioButton { Location = new Point(20, 284), Size = new Size(500, 24), Text = L.T("cv2_rb_mai") };

            // ---- 舞萌键位面板 ----
            pnlMai = new GroupBox
            {
                Text = L.T("mai_panel"),
                Location = new Point(14, 310),
                Size = new Size(652, 128)
            };

            rbMaiSingle = new RadioButton { Location = new Point(12, 22), Size = new Size(200, 22), Text = L.T("mai_mode1") };
            nudSingle = new NumericUpDown { Location = new Point(214, 20), Size = new Size(52, 24), Minimum = 1, Maximum = 8, Value = 1 };

            rbMaiSpread = new RadioButton { Location = new Point(12, 46), Size = new Size(470, 22), Checked = true, Text = L.T("mai_mode2") };

            rbMaiTwo = new RadioButton { Location = new Point(12, 70), Size = new Size(150, 22), Text = L.T("mai_mode3") };
            nudA = new NumericUpDown { Location = new Point(162, 68), Size = new Size(52, 24), Minimum = 1, Maximum = 8, Value = 1 };
            lblAnd = new Label { Text = "～", Location = new Point(220, 70), AutoSize = true };
            nudB = new NumericUpDown { Location = new Point(240, 68), Size = new Size(52, 24), Minimum = 1, Maximum = 8, Value = 5 };

            lblLevel = new Label { Text = L.T("mai_level"), Location = new Point(430, 70), AutoSize = true };
            nudLevel = new NumericUpDown { Location = new Point(492, 68), Size = new Size(56, 24), Minimum = 1, Maximum = 15, Value = 12 };

            lblOffset = new Label { Text = L.T("mai_offset"), Location = new Point(12, 100), AutoSize = true };
            nudOffset = new NumericUpDown { Location = new Point(104, 98), Size = new Size(72, 24), Minimum = -5000, Maximum = 5000, Value = 0, Increment = 50 };
            lblOffsetTip = new Label
            {
                Text = L.T("mai_offset_tip"),
                Location = new Point(184, 101),
                Size = new Size(456, 20),
                ForeColor = Color.FromArgb(110, 110, 110)
            };

            pnlMai.Controls.AddRange(new Control[]
            {
                rbMaiSingle, nudSingle,
                rbMaiSpread,
                rbMaiTwo, nudA, lblAnd, nudB,
                lblLevel, nudLevel,
                lblOffset, nudOffset, lblOffsetTip
            });

            lblOut = new Label { Text = L.T("cv2_out"), Location = new Point(14, 450), AutoSize = true };
            txtOut = new TextBox { Location = new Point(90, 447), Size = new Size(494, 25), ReadOnly = false };
            btnOut = new Button { Text = L.T("cv2_browse"), Location = new Point(592, 446), Size = new Size(74, 27) };
            btnOut.Click += (s, e) => PickOutFolder();

            lblHint = new Label
            {
                Text = L.T("cv2_hint"),
                Location = new Point(14, 478),
                Size = new Size(652, 34),
                ForeColor = Color.FromArgb(110, 110, 110)
            };

            btnConvert = new Button
            {
                Text = L.T("cv2_convert"),
                Location = new Point(472, 518),
                Size = new Size(194, 42),
                BackColor = Color.FromArgb(64, 158, 255),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold)
            };
            btnConvert.FlatAppearance.BorderSize = 0;
            btnConvert.Click += (s, e) => ConvertAll();

            btnClose = new Button { Text = L.T("cv2_close"), Location = new Point(14, 518), Size = new Size(120, 42) };
            btnClose.Click += (s, e) => Close();

            txtLog = new TextBox
            {
                Location = new Point(14, 568),
                Size = new Size(652, 104),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(252, 252, 252),
                Font = new Font("Consolas", 9F)
            };

            Controls.AddRange(new Control[] {
                lblFiles, lstFiles, btnAdd, btnClear, btnLib,
                lblTarget, rbSus, rbSekai, rbUsc, rbZip, rbMai, pnlMai,
                lblOut, txtOut, btnOut, lblHint,
                btnConvert, btnClose, txtLog
            });

            txtOut.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "谱面转换");

            // 所有控件创建完后再绑定模式切换并初始化启用状态
            rbMai.CheckedChanged += (s, e) => UpdateMaiPanel();
            rbMaiSingle.CheckedChanged += (s, e) => UpdateMaiPanel();
            rbMaiTwo.CheckedChanged += (s, e) => UpdateMaiPanel();
            UpdateMaiPanel();
        }

        private void UpdateMaiPanel()
        {
            bool mai = rbMai.Checked;
            pnlMai.Enabled = mai;
            nudSingle.Enabled = mai && rbMaiSingle.Checked;
            nudA.Enabled = nudB.Enabled = mai && rbMaiTwo.Checked;
            nudLevel.Enabled = mai;
            nudOffset.Enabled = mai;
            lblOffset.Enabled = mai;
            lblOffsetTip.Enabled = mai;
        }

        private void AddFiles()
        {
            using var dlg = new OpenFileDialog
            {
                Title = L.T("cv2_add"),
                Multiselect = true,
                Filter = L.T("cv2_filter")
            };
            if (dlg.ShowDialog(this) == DialogResult.OK)
                foreach (var f in dlg.FileNames)
                    if (!lstFiles.Items.Contains(f)) lstFiles.Items.Add(f);
        }

        private void PickFromLibrary()
        {
            if (library.Count == 0)
            {
                Log(L.T("cv2_lib_empty"));
                return;
            }

            using var dlg = new Form
            {
                Text = L.T("cv2_lib_title"),
                ClientSize = new Size(520, 560),
                StartPosition = FormStartPosition.CenterParent,
                MinimizeBox = false,
                MaximizeBox = false,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                Font = Font
            };
            var clb = new CheckedListBox
            {
                Location = new Point(12, 12),
                Size = new Size(496, 460),
                CheckOnClick = true,
                HorizontalScrollbar = true
            };
            foreach (var song in library) clb.Items.Add(song);

            var btnAll = new Button { Text = L.T("cv2_selectall"), Location = new Point(12, 482), Size = new Size(110, 30) };
            btnAll.Click += (s, e) =>
            {
                bool anyUnchecked = clb.CheckedItems.Count < clb.Items.Count;
                for (int i = 0; i < clb.Items.Count; i++) clb.SetItemChecked(i, anyUnchecked);
            };
            var btnOk = new Button
            {
                Text = L.T("cv2_add_sel"),
                Location = new Point(312, 516),
                Size = new Size(96, 34),
                DialogResult = DialogResult.OK
            };
            var btnCancel = new Button { Text = L.T("cv2_close"), Location = new Point(414, 516), Size = new Size(96, 34), DialogResult = DialogResult.Cancel };
            dlg.Controls.AddRange(new Control[] { clb, btnAll, btnOk, btnCancel });
            dlg.AcceptButton = btnOk;
            dlg.CancelButton = btnCancel;
            dlg.Shown += (s, e) => { if (AppSettings.ClassicControls) ClassicTheme.ApplyAll(dlg); };

            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            int added = 0;
            foreach (var song in clb.CheckedItems.Cast<LibrarySong>())
            {
                if (!lstFiles.Items.Contains(song.Dir))
                {
                    lstFiles.Items.Add(song.Dir);
                    added++;
                }
            }
            if (added > 0) Log(L.T("cv2_lib_added", added));
        }

        private void PickOutFolder()
        {
            using var dlg = new FolderBrowserDialog { Description = L.T("cv2_out") };
            if (Directory.Exists(txtOut.Text)) dlg.SelectedPath = txtOut.Text;
            if (dlg.ShowDialog(this) == DialogResult.OK) txtOut.Text = dlg.SelectedPath;
        }

        private ChartFormat Target()
        {
            if (rbSus.Checked) return ChartFormat.Sus;
            if (rbSekai.Checked) return ChartFormat.Sekai;
            if (rbUsc.Checked) return ChartFormat.Usc;
            return ChartFormat.Zip;
        }

        private MaiOptions MaiOptions()
        {
            var o = new MaiOptions
            {
                Level = (int)nudLevel.Value,
                SinglePos = (int)nudSingle.Value,
                PosA = (int)nudA.Value,
                PosB = (int)nudB.Value,
                ExtraOffsetMs = (double)nudOffset.Value
            };
            if (rbMaiSingle.Checked) o.Mode = MaiMapMode.Single;
            else if (rbMaiTwo.Checked) o.Mode = MaiMapMode.Two;
            else o.Mode = MaiMapMode.Spread;
            return o;
        }

        private void Log(string s)
        {
            txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {s}{Environment.NewLine}");
        }

        private void ConvertAll()
        {
            if (lstFiles.Items.Count == 0) { Log(L.T("cv2_l_nofile")); return; }
            string outDir = txtOut.Text.Trim();
            try
            {
                Directory.CreateDirectory(outDir);
            }
            catch (Exception ex) { Log(L.T("cv2_l_outfail", ex.Message)); return; }

            bool toMai = rbMai.Checked;
            var target = Target();
            byte[] audioFallback = null, coverFallback = null;
            string audioName = "";

            // 目标需要音乐，但来源没有 → 让用户选一个
            bool anyNoAudio = lstFiles.Items.Cast<string>().Any(p =>
            {
                try { ChartConverter.Load(p, ChartConverter.Detect(p), out _, out var m); return m.Audio == null || m.Audio.Length == 0; }
                catch { return false; }
            });
            if (anyNoAudio && (toMai || target == ChartFormat.Zip || target == ChartFormat.Sekai))
            {
                using var ad = new OpenFileDialog
                {
                    Title = L.T("cv2_pick_audio"),
                    Filter = L.T("cv2_audio_filter")
                };
                if (ad.ShowDialog(this) == DialogResult.OK)
                {
                    audioFallback = File.ReadAllBytes(ad.FileName);
                    audioName = Path.GetFileName(ad.FileName);
                }
                else
                {
                    Log(L.T("cv2_l_noaudio"));
                    return;
                }
            }

            int ok = 0, fail = 0;
            foreach (var path in lstFiles.Items.Cast<string>().ToList())
            {
                try
                {
                    var src = ChartConverter.Detect(path);
                    ChartConverter.Load(path, src, out var score, out var meta);
                    if (meta.Audio == null || meta.Audio.Length == 0)
                    {
                        meta.Audio = audioFallback;
                        if (string.IsNullOrEmpty(meta.AudioName)) meta.AudioName = audioName;
                    }
                    if (meta.Cover == null || meta.Cover.Length == 0) meta.Cover = coverFallback;
                    if (string.IsNullOrWhiteSpace(meta.Title)) meta.Title = Path.GetFileNameWithoutExtension(path);

                    string baseName = Sanitize(meta.Title.Length > 0 ? meta.Title : Path.GetFileNameWithoutExtension(path));

                    if (toMai)
                    {
                        string folder = Path.Combine(outDir, baseName + "_maimai");
                        int n = 1;
                        while (Directory.Exists(folder))
                            folder = Path.Combine(outDir, baseName + "_maimai_" + (++n));

                        var opt = MaiOptions();
                        var mr = MaiExporter.Export(folder, score, meta, opt);
                        Log(L.T("mai_l_ok", Path.GetFileName(path), folder));
                        Log("    " + L.T("mai_l_stat", mr.Taps, mr.Breaks, mr.Holds, mr.Touches, mr.TouchHolds, mr.Skipped, mr.Overflow));
                        foreach (var w in MaiExporter.Warnings.Distinct().Take(8))
                            Log("    ⚠ " + w);
                        ok++;
                    }
                    else
                    {
                        string outPath = Path.Combine(outDir, baseName + ChartConverter.Ext(target));
                        int n = 1;
                        while (File.Exists(outPath))
                            outPath = Path.Combine(outDir, baseName + "_" + (++n) + ChartConverter.Ext(target));

                        ChartConverter.Save(outPath, target, score, meta);
                        Log(L.T("cv2_l_ok", Path.GetFileName(path), ChartConverter.Name(src), ChartConverter.Name(target), Path.GetFileName(outPath)));
                        Log("    " + ChartConverter.Summary(score));
                        foreach (var w in ChartConverter.LastWarnings(target).Distinct().Take(6))
                            Log("    ⚠ " + w);
                        ok++;
                    }
                }
                catch (Exception ex)
                {
                    Log(L.T("cv2_l_fail", Path.GetFileName(path), ex.Message));
                    fail++;
                }
            }
            Log(L.T("cv2_l_done", ok, fail, outDir));
            if (ok > 0)
            {
                try { System.Diagnostics.Process.Start("explorer.exe", outDir); } catch { }
            }
        }

        private static string Sanitize(string s)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            s = s.Replace('/', '_').Replace('\\', '_').Trim();
            return string.IsNullOrWhiteSpace(s) ? "chart" : s;
        }
    }
}
