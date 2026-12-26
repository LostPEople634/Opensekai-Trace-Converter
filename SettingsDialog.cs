namespace OpenSekaiTraceTool
{
    /// <summary>设置窗口：字体 / 字号 / 语言</summary>
    public class SettingsDialog : Form
    {
        private ComboBox cbFont, cbSize, cbLang;
        private Label lblFont, lblSize, lblLang, lblNote, lblPreview;
        private Button btnOk, btnCancel;

        public SettingsDialog()
        {
            BuildUi();
        }

        private void BuildUi()
        {
            Text = L.T("set_title");
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(460, 300);
            Font = new Font("Microsoft YaHei UI", 9F);
            BackColor = Color.FromArgb(246, 247, 250);

            lblFont = new Label { Text = L.T("set_font"), Location = new Point(16, 22), AutoSize = true };
            cbFont = new ComboBox { Location = new Point(90, 18), Width = 340, DropDownStyle = ComboBoxStyle.DropDownList };

            lblSize = new Label { Text = L.T("set_size"), Location = new Point(16, 60), AutoSize = true };
            cbSize = new ComboBox { Location = new Point(90, 56), Width = 90, DropDownStyle = ComboBoxStyle.DropDownList };
            foreach (float s in new[] { 8F, 9F, 10F, 11F, 12F, 13F, 14F }) cbSize.Items.Add(s.ToString("0"));

            lblLang = new Label { Text = L.T("set_lang"), Location = new Point(16, 98), AutoSize = true };
            cbLang = new ComboBox { Location = new Point(90, 94), Width = 340, DropDownStyle = ComboBoxStyle.DropDownList };
            foreach (string code in L.AllLangs) cbLang.Items.Add(L.LangDisplay(code));

            lblPreview = new Label
            {
                Text = L.T("set_preview"),
                Location = new Point(16, 138),
                Size = new Size(428, 34),
                BorderStyle = BorderStyle.FixedSingle,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.White
            };

            lblNote = new Label
            {
                Text = L.T("set_note"),
                Location = new Point(16, 180),
                Size = new Size(428, 44),
                ForeColor = Color.FromArgb(120, 120, 120)
            };

            // 不在这里设 DialogResult.OK：改为保存成功后手动关闭，保存失败时留在窗口并提示
            btnOk = new Button { Text = L.T("ok"), Location = new Point(266, 250), Size = new Size(86, 30) };
            btnCancel = new Button { Text = L.T("cancel"), Location = new Point(358, 250), Size = new Size(86, 30), DialogResult = DialogResult.Cancel };
            btnOk.Click += (s, e) => Save();
            AcceptButton = btnOk;
            CancelButton = btnCancel;

            Controls.AddRange(new Control[] { lblFont, cbFont, lblSize, cbSize, lblLang, cbLang, lblPreview, lblNote, btnOk, btnCancel });

            FillFonts();
            cbSize.SelectedItem = AppSettings.FontSize.ToString("0");
            if (cbSize.SelectedIndex < 0) cbSize.SelectedItem = "9";
            cbLang.SelectedIndex = Math.Max(0, Array.IndexOf(L.AllLangs, AppSettings.Language));
        }

        private void FillFonts()
        {
            var names = new List<string>();
            try
            {
                foreach (var f in FontFamily.Families)
                {
                    if (string.IsNullOrWhiteSpace(f.Name)) continue;
                    names.Add(f.Name);
                }
            }
            catch { }
            names.Sort(StringComparer.OrdinalIgnoreCase);
            string cur = AppSettings.FontFamilyName;
            if (!names.Contains(cur)) names.Insert(0, cur);
            foreach (string n in names) cbFont.Items.Add(n);
            cbFont.SelectedItem = cur;
            if (cbFont.SelectedIndex < 0) cbFont.SelectedIndex = 0;
        }

        private void Save()
        {
            string fam = cbFont.SelectedItem as string ?? AppSettings.FontFamilyName;
            float size = 9F;
            float.TryParse(cbSize.SelectedItem as string ?? "9", out size);
            if (size < 7F) size = 9F;
            string lang = L.AllLangs[Math.Max(0, cbLang.SelectedIndex)];

            AppSettings.FontFamilyName = fam;
            AppSettings.FontSize = size;
            AppSettings.Language = lang;
            L.Lang = lang;

            if (!AppSettings.Save(out string err))
            {
                MessageBox.Show(this, L.T("msg_save_fail", err), L.T("set_title"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
