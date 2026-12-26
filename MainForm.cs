using System.Collections.Concurrent;
using System.Text.Json.Nodes;

namespace OpenSekaiTraceTool
{
    public class MainForm : Form
    {
        private const string GameFolderName = @"AppData\LocalLow\Cube\Open Sekai\CustomMusicScores";

        private TextBox txtRoot;
        private ListView lv;
        private TextBox txtLog;
        private Label lblStatus, lblLib;
        private GroupBox grpOptions;
        private CheckBox chkTap, chkFlick, chkHead, chkTail, chkBackup, chkWatch;
        private RadioButton rbKeep, rbGreen, rbYellow;
        private Button btnConvert, btnPreview, btnRestore, btnOpen, btnSelectAll, btnBrowse, btnScan, btnAudio, btnAudioConvert, btnTheme, btnSettings, btnChart;

        private FileSystemWatcher watcher;
        private readonly ConcurrentQueue<string> pendingDirs = new();
        private System.Windows.Forms.Timer watchTimer;

        public MainForm()
        {
            BuildUi();
            KeyPreview = true;
            txtRoot.Text = DetectGameFolder() ?? "";
            ApplyFont();
            ApplyLanguage();
            Scan();
            Activated += (s, e) =>
            {
                // 切回窗口时自动刷新（游戏里刚导入的谱面能立刻出现）
                if ((DateTime.Now - lastScanTime).TotalSeconds > 2)
                    Scan(keepChecked: true, silent: true);
            };
        }

        private DateTime lastScanTime = DateTime.MinValue;

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (AppSettings.ClassicControls)
            {
                ClassicTheme.ApplyAll(this);
                btnTheme.Text = L.T("mode_modern");
            }
        }

        // ---------------- 外观 / 语言 ----------------
        private Font cachedUiFont, cachedBigFont;

        private Font UiFont()
        {
            if (AppSettings.ClassicControls) return ClassicTheme.UiFont;
            if (cachedUiFont == null || cachedUiFont.Name != AppSettings.FontFamilyName || cachedUiFont.Size != AppSettings.FontSize)
            {
                try { cachedUiFont = new Font(AppSettings.FontFamilyName, AppSettings.FontSize); }
                catch { cachedUiFont = new Font("Microsoft YaHei UI", 9F); }
            }
            return cachedUiFont;
        }

        private Font BigFont()
        {
            if (AppSettings.ClassicControls) return ClassicTheme.BigFont;
            if (cachedBigFont == null || cachedBigFont.Name != AppSettings.FontFamilyName || cachedBigFont.Size != AppSettings.FontSize + 2F)
            {
                try { cachedBigFont = new Font(AppSettings.FontFamilyName, AppSettings.FontSize + 2F, FontStyle.Bold); }
                catch { cachedBigFont = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold); }
            }
            return cachedBigFont;
        }

        private void ApplyFont()
        {
            var f = UiFont();
            Font = f;
            foreach (Control c in new Control[] { lblLib, txtRoot, lv, txtLog, lblStatus, grpOptions, chkTap, chkFlick, chkHead, chkTail, chkBackup, chkWatch, rbKeep, rbGreen, rbYellow, btnPreview, btnRestore, btnOpen, btnSelectAll, btnBrowse, btnScan, btnAudio, btnAudioConvert, btnTheme, btnSettings, btnChart })
                c.Font = f;
            btnConvert.Font = BigFont();
        }

        private void ApplyLanguage()
        {
            Text = L.T("app_title");
            lblLib.Text = L.T("library");
            btnScan.Text = L.T("refresh");
            btnBrowse.Text = L.T("browse");
            btnTheme.Text = AppSettings.ClassicControls ? L.T("mode_modern") : L.T("mode_classic");
            btnSettings.Text = L.T("settings");
            btnChart.Text = L.T("cv2_btn");

            lv.Columns[0].Text = L.T("col_title");
            lv.Columns[1].Text = L.T("col_diff");
            lv.Columns[2].Text = L.T("col_audio");
            lv.Columns[3].Text = L.T("col_notes");
            lv.Columns[4].Text = L.T("col_tap");
            lv.Columns[5].Text = L.T("col_flick");
            lv.Columns[6].Text = L.T("col_head");
            lv.Columns[7].Text = L.T("col_tail");
            lv.Columns[8].Text = L.T("col_trace");

            grpOptions.Text = L.T("opt_group");
            chkTap.Text = L.T("chk_tap");
            chkFlick.Text = L.T("chk_flick");
            chkHead.Text = L.T("chk_head");
            chkTail.Text = L.T("chk_tail");
            rbKeep.Text = L.T("rb_keep");
            rbGreen.Text = L.T("rb_green");
            rbYellow.Text = L.T("rb_yellow");
            chkBackup.Text = L.T("chk_backup");
            chkWatch.Text = L.T("chk_watch");

            btnConvert.Text = L.T("convert");
            btnPreview.Text = L.T("preview");
            btnRestore.Text = L.T("restore");
            btnSelectAll.Text = L.T("select_all");
            btnOpen.Text = L.T("open_lib");
            btnAudio.Text = L.T("audio_audit");
            btnAudioConvert.Text = L.T("audio_convert");

            // 经典控件模式下没有设置（字体固定）
            btnSettings.Visible = !AppSettings.ClassicControls;
            btnTheme.Visible = true;
        }

        // ---------------- 控件外观切换 ----------------
        private void ToggleControlStyle()
        {
            bool toClassic = !AppSettings.ClassicControls;
            string ask = toClassic ? L.T("msg_switch_classic") : L.T("msg_switch_modern");

            var r = MessageBox.Show(this, ask, L.T("msg_switch_title"), MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
            if (r != DialogResult.OK) return;

            AppSettings.ClassicControls = toClassic;
            AppSettings.Save();

            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = Application.ExecutablePath,
                    UseShellExecute = true,
                    WorkingDirectory = AppContext.BaseDirectory
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, L.T("msg_restart_fail", ex.Message), L.T("msg_tip"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            Application.Exit();
        }

        private void OpenSettings()
        {
            if (AppSettings.ClassicControls) return; // 经典模式无设置
            using var dlg = new SettingsDialog();
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            ApplyFont();
            ApplyLanguage();
            RefreshFontsDeep(this);
            Log(L.T("log_settings_applied"));
        }

        private void RefreshFontsDeep(Control root)
        {
            if (root == null) return;
            foreach (Control c in root.Controls)
            {
                if (!(c is Button b && b.Font.Bold && b.Font.Size >= AppSettings.FontSize + 1F))
                    c.Font = UiFont();
                RefreshFontsDeep(c);
            }
            root.Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F5) { Scan(keepChecked: true); e.Handled = true; return; }
            base.OnKeyDown(e);
        }

        // ---------------- UI ----------------
        private void BuildUi()
        {
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1010, 700);
            MinimumSize = new Size(960, 660);
            Font = new Font("Microsoft YaHei UI", 9F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.FromArgb(246, 247, 250);

            // ---- 顶部 ----
            var panelTop = new Panel { Dock = DockStyle.Top, Height = 62, Padding = new Padding(12, 10, 12, 4) };
            lblLib = new Label { Text = L.T("library"), AutoSize = true, Location = new Point(12, 18), Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold) };
            txtRoot = new TextBox { Location = new Point(84, 14), Width = 336 };
            btnScan = new Button
            {
                Text = L.T("refresh"),
                Location = new Point(428, 12),
                Size = new Size(108, 28),
                BackColor = Color.FromArgb(232, 240, 254),
                FlatStyle = FlatStyle.Flat
            };
            btnScan.FlatAppearance.BorderColor = Color.FromArgb(150, 180, 230);
            btnBrowse = new Button { Text = L.T("browse"), Location = new Point(542, 12), Size = new Size(70, 28) };
            btnBrowse.Click += (s, e) => BrowseFolder();
            btnScan.Click += (s, e) => Scan(keepChecked: true);

            btnTheme = new Button
            {
                Text = AppSettings.ClassicControls ? L.T("mode_modern") : L.T("mode_classic"),
                Location = new Point(618, 12),
                Size = new Size(124, 28)
            };
            btnTheme.Click += (s, e) => ToggleControlStyle();

            btnSettings = new Button
            {
                Text = L.T("settings"),
                Location = new Point(748, 12),
                Size = new Size(96, 28),
                BackColor = Color.FromArgb(240, 240, 245),
                FlatStyle = FlatStyle.Flat
            };
            btnSettings.Click += (s, e) => OpenSettings();

            btnChart = new Button
            {
                Text = L.T("cv2_btn"),
                Location = new Point(850, 12),
                Size = new Size(136, 28),
                BackColor = Color.FromArgb(233, 240, 252),
                FlatStyle = FlatStyle.Flat
            };
            btnChart.FlatAppearance.BorderColor = Color.FromArgb(150, 175, 225);
            btnChart.Click += (s, e) =>
            {
                var lib = lv.Items.Cast<ListViewItem>()
                    .Where(i => i.Tag is string dir && System.IO.Directory.Exists(dir))
                    .Select(i => new LibrarySong(
                        (string)i.Tag,
                        i.Text,
                        i.SubItems.Count > 1 ? i.SubItems[1].Text : ""))
                    .ToList();
                using var dlg = new ChartConvertDialog(lib);
                dlg.ShowDialog(this);
            };

            panelTop.Controls.AddRange(new Control[] { lblLib, txtRoot, btnScan, btnBrowse, btnTheme, btnSettings, btnChart });

            // ---- 列表 ----
            lv = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                CheckBoxes = true,
                FullRowSelect = true,
                GridLines = false,
                HideSelection = false,
                ShowItemToolTips = true,
                BorderStyle = BorderStyle.FixedSingle
            };
            lv.Columns.Add(L.T("col_title"), 268);
            lv.Columns.Add(L.T("col_diff"), 92);
            lv.Columns.Add(L.T("col_audio"), 92);
            lv.Columns.Add(L.T("col_notes"), 78, HorizontalAlignment.Right);
            lv.Columns.Add(L.T("col_tap"), 58, HorizontalAlignment.Right);
            lv.Columns.Add(L.T("col_flick"), 58, HorizontalAlignment.Right);
            lv.Columns.Add(L.T("col_head"), 74, HorizontalAlignment.Right);
            lv.Columns.Add(L.T("col_tail"), 74, HorizontalAlignment.Right);
            lv.Columns.Add(L.T("col_trace"), 74, HorizontalAlignment.Right);

            // ---- 底部 ----
            var panelBottom = new Panel { Dock = DockStyle.Bottom, Height = 300 };

            grpOptions = new GroupBox { Text = L.T("opt_group"), Location = new Point(12, 4), Size = new Size(600, 156), BackColor = Color.White };
            chkTap = new CheckBox { Text = L.T("chk_tap"), Location = new Point(16, 26), AutoSize = true, Checked = true };
            chkFlick = new CheckBox { Text = L.T("chk_flick"), Location = new Point(16, 54), AutoSize = true, Checked = true };
            chkHead = new CheckBox { Text = L.T("chk_head"), Location = new Point(16, 82), AutoSize = true, Checked = true };
            chkTail = new CheckBox { Text = L.T("chk_tail"), Location = new Point(16, 110), AutoSize = true, Checked = true };

            rbKeep = new RadioButton { Text = L.T("rb_keep"), Location = new Point(300, 26), AutoSize = true, Checked = true };
            rbGreen = new RadioButton { Text = L.T("rb_green"), Location = new Point(300, 54), AutoSize = true };
            rbYellow = new RadioButton { Text = L.T("rb_yellow"), Location = new Point(300, 82), AutoSize = true };

            chkBackup = new CheckBox { Text = L.T("chk_backup"), Location = new Point(300, 110), AutoSize = true, Checked = true };
            chkWatch = new CheckBox { Text = L.T("chk_watch"), Location = new Point(300, 132), AutoSize = true };
            chkWatch.CheckedChanged += (s, e) => ToggleWatch();

            grpOptions.Controls.AddRange(new Control[] { chkTap, chkFlick, chkHead, chkTail, rbKeep, rbGreen, rbYellow, chkBackup, chkWatch });

            btnConvert = new Button
            {
                Text = L.T("convert"),
                Location = new Point(628, 8),
                Size = new Size(180, 48),
                BackColor = Color.FromArgb(64, 158, 255),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold)
            };
            btnConvert.FlatAppearance.BorderSize = 0;
            btnConvert.Click += (s, e) => ConvertSelected();

            btnPreview = new Button { Text = L.T("preview"), Location = new Point(816, 8), Size = new Size(180, 28) };
            btnPreview.Click += (s, e) => PreviewSelected();

            btnRestore = new Button { Text = L.T("restore"), Location = new Point(816, 42), Size = new Size(180, 28) };
            btnRestore.Click += (s, e) => RestoreSelected();

            btnSelectAll = new Button { Text = L.T("select_all"), Location = new Point(628, 66), Size = new Size(180, 28) };
            btnSelectAll.Click += (s, e) => ToggleAll();

            btnOpen = new Button { Text = L.T("open_lib"), Location = new Point(816, 76), Size = new Size(180, 28) };
            btnOpen.Click += (s, e) => OpenLibrary();

            lblStatus = new Label { Text = "", Location = new Point(628, 100), Size = new Size(180, 64), ForeColor = Color.FromArgb(90, 90, 90) };

            btnAudio = new Button { Text = L.T("audio_audit"), Location = new Point(816, 110), Size = new Size(180, 28) };
            btnAudio.Click += (s, e) => AudioCheckDialog();

            btnAudioConvert = new Button
            {
                Text = L.T("audio_convert"),
                Location = new Point(816, 144),
                Size = new Size(180, 28),
                BackColor = Color.FromArgb(226, 245, 233),
                FlatStyle = FlatStyle.Flat
            };
            btnAudioConvert.FlatAppearance.BorderColor = Color.FromArgb(130, 200, 160);
            btnAudioConvert.Click += (s, e) => AudioConvertSelected();

            txtLog = new TextBox
            {
                Location = new Point(12, 176),
                Size = new Size(972, 116),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(252, 252, 252),
                Font = new Font("Consolas", 9F),
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom | AnchorStyles.Top
            };

            panelBottom.Controls.AddRange(new Control[] { grpOptions, btnConvert, btnPreview, btnRestore, btnSelectAll, btnOpen, lblStatus, txtLog, btnAudio, btnAudioConvert });

            Controls.Add(lv);
            Controls.Add(panelBottom);
            Controls.Add(panelTop);
        }

        // ---------------- 环境 ----------------
        private static string DetectGameFolder()
        {
            string p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), GameFolderName);
            return Directory.Exists(p) ? p : null;
        }

        private void BrowseFolder()
        {
            using var dlg = new FolderBrowserDialog { Description = L.T("browse_desc"), ShowNewFolderButton = false };
            if (Directory.Exists(txtRoot.Text)) dlg.SelectedPath = txtRoot.Text;
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                txtRoot.Text = dlg.SelectedPath;
                Scan();
            }
        }

        private void OpenLibrary()
        {
            string p = txtRoot.Text.Trim();
            if (Directory.Exists(p)) System.Diagnostics.Process.Start("explorer.exe", p);
            else Log(L.T("log_lib_missing", p));
        }

        // ---------------- 扫描 ----------------
        private void Scan(bool keepChecked = false, bool silent = false)
        {
            var checkedDirs = keepChecked
                ? lv.Items.Cast<ListViewItem>().Where(i => i.Checked).Select(i => (string)i.Tag).ToHashSet()
                : new HashSet<string>();

            lv.BeginUpdate();
            lv.Items.Clear();
            pendingDirs.Clear();
            string root = txtRoot.Text.Trim();
            if (!Directory.Exists(root))
            {
                lv.EndUpdate();
                if (!silent) Log(L.T("log_no_lib"));
                lblStatus.Text = L.T("st_missing");
                return;
            }

            int ok = 0, bad = 0;
            foreach (string dir in Directory.GetDirectories(root).OrderBy(d => d))
            {
                string score = Path.Combine(dir, "score.json");
                if (!File.Exists(score)) { bad++; continue; }
                try
                {
                    var notes = TraceConverter.LoadNotes(score, out _);
                    var st = TraceConverter.Analyze(notes);
                    var it = new ListViewItem(ReadManifestTitle(dir)) { Tag = dir, Checked = checkedDirs.Contains(dir) };
                    it.SubItems.Add(ReadManifestDifficulty(dir));

                    var au = TraceConverter.CheckAudio(dir);
                    string audioText = au.Exists
                        ? Path.GetExtension(au.FileName).TrimStart('.').ToLowerInvariant() + (au.Supported ? "" : L.T("audio_bad_tag"))
                        : L.T("audio_missing_tag");
                    it.SubItems.Add(audioText);
                    bool audioBad = au.Problem != null;

                    it.SubItems.Add(st.Notes.ToString());
                    it.SubItems.Add(st.Tap.ToString());
                    it.SubItems.Add(st.Flick.ToString());
                    it.SubItems.Add(st.LongHead.ToString());
                    it.SubItems.Add(st.LongTail.ToString());
                    it.SubItems.Add(st.AlreadyTrace.ToString());
                    if (audioBad)
                    {
                        it.ForeColor = Color.FromArgb(200, 60, 40);
                        it.ToolTipText = L.T("tip_audio_problem", au.Problem);
                    }
                    else if (st.Tap + st.Flick + st.LongHead + st.LongTail > 0)
                        it.ForeColor = Color.FromArgb(20, 20, 20);
                    else
                        it.ForeColor = Color.Gray;
                    lv.Items.Add(it);
                    ok++;
                }
                catch (Exception ex)
                {
                    bad++;
                    Log(L.T("log_read_fail", Path.GetFileName(dir), ex.Message));
                }
            }
            lv.EndUpdate();
            lastScanTime = DateTime.Now;
            int audioBadCount = lv.Items.Cast<ListViewItem>()
                .Count(i => i.SubItems.Count > 2 && i.SubItems[2].Text.Contains("⚠"));
            lblStatus.Text = L.T("st_ok", ok)
                + (bad > 0 ? L.T("st_ok_skip", bad) : "")
                + (audioBadCount > 0 ? L.T("st_audio_bad", audioBadCount) : "");
            if (!silent) Log(L.T("log_scan", ok, bad, root));
            if (audioBadCount > 0 && !silent)
                Log(L.T("log_scan_audio", audioBadCount));
            if (chkWatch.Checked) ToggleWatch();
            if (!silent && DateTime.Now == lastScanTime)
                Log(L.T("log_hint_f5"));
        }

        private static string ReadManifestTitle(string dir)
        {
            try
            {
                string mp = Path.Combine(dir, "manifest.json");
                if (File.Exists(mp))
                {
                    var m = JsonNode.Parse(File.ReadAllText(mp));
                    string t = m?["title"]?.GetValue<string>();
                    if (!string.IsNullOrWhiteSpace(t)) return t;
                }
            }
            catch { }
            return Path.GetFileName(dir);
        }

        private static string ReadManifestDifficulty(string dir)
        {
            try
            {
                string mp = Path.Combine(dir, "manifest.json");
                if (File.Exists(mp))
                {
                    var m = JsonNode.Parse(File.ReadAllText(mp));
                    string d = m?["musicDifficultyType"]?.GetValue<string>() ?? "";
                    int lv2 = 0;
                    try { lv2 = m?["playLevel"]?.GetValue<int>() ?? 0; } catch { }
                    return (d.ToUpperInvariant() + " " + lv2).Trim();
                }
            }
            catch { }
            return "";
        }

        // ---------------- 转换 ----------------
        private ConvertOptions ReadOptions()
        {
            return new ConvertOptions
            {
                TapToTrace = chkTap.Checked,
                FlickToTrace = chkFlick.Checked,
                LongHeadToTrace = chkHead.Checked,
                LongTailToTrace = chkTail.Checked,
                Color = rbGreen.Checked ? ColorMode.ForceDefault : rbYellow.Checked ? ColorMode.ForceCritical : ColorMode.Keep
            };
        }

        private List<ListViewItem> CheckedItems()
        {
            return lv.Items.Cast<ListViewItem>().Where(i => i.Checked).ToList();
        }

        private void ToggleAll()
        {
            bool anyUnchecked = lv.Items.Cast<ListViewItem>().Any(i => !i.Checked);
            foreach (ListViewItem i in lv.Items) i.Checked = anyUnchecked;
        }

        private void PreviewSelected()
        {
            var items = CheckedItems();
            if (items.Count == 0) { Log(L.T("log_need_select")); return; }
            var opt = ReadOptions();
            long tap = 0, flick = 0, head = 0, tail = 0;
            foreach (var it in items)
            {
                var notes = TraceConverter.LoadNotes(Path.Combine((string)it.Tag, "score.json"), out _);
                var st = TraceConverter.Analyze(notes);
                tap += opt.TapToTrace ? st.Tap : 0;
                flick += opt.FlickToTrace ? st.Flick : 0;
                head += opt.LongHeadToTrace ? st.LongHead : 0;
                tail += opt.LongTailToTrace ? st.LongTail : 0;
            }
            Log(L.T("log_preview", items.Count, tap, flick, head, tail, tap + flick + head + tail));
            lblStatus.Text = L.T("st_est", tap + flick + head + tail);
        }

        private void ConvertSelected()
        {
            var items = CheckedItems();
            if (items.Count == 0) { Log(L.T("log_need_select")); return; }
            var opt = ReadOptions();
            if (!opt.TapToTrace && !opt.FlickToTrace && !opt.LongHeadToTrace && !opt.LongTailToTrace)
            {
                Log(L.T("log_no_options"));
                return;
            }

            int audioWarn = items.Count(i => i.SubItems.Count > 2 && i.SubItems[2].Text.Contains("⚠"));
            string body = L.T("msg_convert_body", items.Count)
                + (chkBackup.Checked ? L.T("msg_backup_on") : L.T("msg_backup_off"))
                + (audioWarn > 0 ? L.T("msg_convert_audio_warn", audioWarn) : "")
                + L.T("msg_convert_tail");

            var confirm = MessageBox.Show(this, body, L.T("msg_convert_title"), MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
            if (confirm != DialogResult.OK) return;

            int done = 0;
            long t = 0, f = 0, h = 0, tl = 0;
            foreach (var it in items)
            {
                string dir = (string)it.Tag;
                try
                {
                    var r = TraceConverter.ConvertFolder(dir, opt, chkBackup.Checked);
                    t += r.Tap; f += r.Flick; h += r.LongHead; tl += r.LongTail;
                    if (r.Total > 0) done++;
                    Log(L.T("log_convert_item", it.Text, r.Tap, r.Flick, r.LongHead, r.LongTail));
                }
                catch (Exception ex)
                {
                    Log(L.T("log_convert_fail", it.Text, ex.Message));
                }
            }
            Log(L.T("log_done", done, t + f + h + tl, t, f, h, tl));
            lblStatus.Text = L.T("st_converted", done);
            Scan(keepChecked: true, silent: true);
        }

        private void RestoreSelected()
        {
            var items = CheckedItems();
            if (items.Count == 0) { Log(L.T("log_need_restore")); return; }
            int n = 0;
            foreach (var it in items)
            {
                string score = Path.Combine((string)it.Tag, "score.json");
                string bak = TraceConverter.LatestBackup(score);
                if (bak == null) { Log(L.T("log_restore_none", it.Text)); continue; }
                try
                {
                    File.Copy(bak, score, true);
                    Log(L.T("log_restore_item", it.Text, Path.GetFileName(bak)));
                    n++;
                }
                catch (Exception ex) { Log(L.T("log_restore_fail", it.Text, ex.Message)); }
            }
            Log(L.T("log_restore_done", n));
            Scan(keepChecked: true, silent: true);
        }

        // ---------------- 监视模式 ----------------
        private void ToggleWatch()
        {
            if (chkWatch.Checked)
            {
                string root = txtRoot.Text.Trim();
                if (!Directory.Exists(root))
                {
                    Log(L.T("log_watch_bad"));
                    chkWatch.Checked = false;
                    return;
                }
                watcher?.Dispose();
                watcher = new FileSystemWatcher(root)
                {
                    IncludeSubdirectories = false,
                    NotifyFilter = NotifyFilters.DirectoryName | NotifyFilters.FileName
                };
                watcher.Created += (s, e) => pendingDirs.Enqueue(e.FullPath);
                watcher.Renamed += (s, e) => pendingDirs.Enqueue(e.FullPath);
                watcher.EnableRaisingEvents = true;

                watchTimer ??= new System.Windows.Forms.Timer { Interval = 1200 };
                watchTimer.Tick -= WatchTimer_Tick;
                watchTimer.Tick += WatchTimer_Tick;
                watchTimer.Start();
                Log(L.T("log_watch_on"));
            }
            else
            {
                watcher?.Dispose();
                watcher = null;
                watchTimer?.Stop();
                Log(L.T("log_watch_off"));
            }
        }

        private void WatchTimer_Tick(object sender, EventArgs e)
        {
            while (pendingDirs.TryDequeue(out string path))
            {
                if (!Directory.Exists(path)) continue;
                string score = Path.Combine(path, "score.json");
                if (!File.Exists(score)) continue;
                try
                {
                    var opt = ReadOptions();
                    var r = TraceConverter.ConvertFolder(path, opt, true);
                    Log(L.T("log_watch_auto", ReadManifestTitle(path), r.Total));
                    Scan(keepChecked: true, silent: true);
                }
                catch (Exception ex)
                {
                    Log(L.T("log_watch_fail", path, ex.Message));
                }
            }
        }

        // ---------------- 音频体检 ----------------
        private void AudioCheckDialog()
        {
            var bad = new List<(string dir, string title, TraceConverter.AudioInfo info)>();
            foreach (ListViewItem it in lv.Items)
            {
                string dir = (string)it.Tag;
                var au = TraceConverter.CheckAudio(dir);
                if (au.Problem != null) bad.Add((dir, it.Text, au));
            }

            if (bad.Count == 0)
            {
                Log(L.T("log_audit_ok"));
                MessageBox.Show(this, L.T("audit_ok_body"), L.T("audit_title"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var sb = new System.Text.StringBuilder();
            sb.AppendLine(L.T("audit_head", bad.Count));
            foreach (var b in bad)
                sb.AppendLine($"· {b.title}  →  {b.info.Problem}（{b.info.FileName}）");
            sb.AppendLine();
            bool hasFfmpeg = TraceConverter.HasFfmpeg();
            var fixable = bad.Where(b => TraceConverter.FindConvertibleAudio(b.dir) != null).ToList();
            sb.AppendLine(hasFfmpeg ? L.T("audit_ff_yes", fixable.Count) : L.T("audit_ff_no"));
            sb.AppendLine();
            sb.AppendLine(L.T("audit_ask"));

            Log(sb.ToString().Replace("\n", " ").Replace("\r", ""));

            if (!hasFfmpeg || fixable.Count == 0)
            {
                MessageBox.Show(this, sb.ToString(), L.T("audit_title"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show(this, sb.ToString(), L.T("audit_title"), MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK)
                return;

            int okN = 0;
            foreach (var b in fixable)
            {
                try
                {
                    if (TraceConverter.FixAudio(b.dir, out string msg))
                    {
                        okN++;
                        Log(L.T("log_fix_ok", b.title, msg));
                    }
                    else Log(L.T("log_fix_fail", b.title, msg));
                }
                catch (Exception ex) { Log(L.T("log_fix_fail", b.title, ex.Message)); }
            }
            Log(L.T("log_audit_done", okN, fixable.Count));
            Scan(keepChecked: true, silent: true);
        }

        // ---------------- 音频转换（手动选格式） ----------------
        private void AudioConvertSelected()
        {
            var items = CheckedItems();
            if (items.Count == 0)
            {
                MessageBox.Show(this, L.T("log_need_bad"), L.T("audio_convert"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var bad = new List<(string dir, string title)>();
            foreach (var it in items)
            {
                string dir = (string)it.Tag;
                var au = TraceConverter.CheckAudio(dir);
                bool convertible = TraceConverter.FindConvertibleAudio(dir) != null;
                if (au.Problem != null && convertible) bad.Add((dir, it.Text));
            }

            if (bad.Count == 0)
            {
                var names = string.Join(", ", items.Select(i => i.Text).Take(5));
                MessageBox.Show(this, L.T("log_all_supported", names), L.T("audio_convert"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var dlg = new AudioConvertDialog(bad);
            dlg.ShowDialog(this);
            Log(L.T("log_conv_participate", bad.Count));
            Scan(keepChecked: true);
        }

        private void Log(string msg)
        {
            txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {msg}{Environment.NewLine}");
        }
    }
}



