using Foundation;
using UIKit;
using System.Text;
using OpenSekaiTraceTool;

namespace Ostc.iOS
{
    /// <summary>功能②：SUS / Sekai / USC / ZIP 互转，以及舞萌 Simai 文件夹导出（三键位模式）。</summary>
    public class ConvertViewController : UIViewController
    {
        private readonly List<string> _inputs = new();
        private UILabel _inputsLabel;
        private UISegmentedControl _targetSeg;
        private UISegmentedControl _modeSeg;
        private UIView _maiBox;
        private UIStepper _single, _a, _b, _level, _off;
        private UILabel _singleVal, _aVal, _bVal, _levelVal, _offVal;
        private UIButton _btnRun, _btnShare, _btnPick, _btnClear;
        private UIActivityIndicatorView _spinner;
        private UILabel _result;
        private List<string> _outputs = new();

        public override void ViewDidLoad()
        {
            base.ViewDidLoad();
            Title = "② 格式互转 / 舞萌";
            View.BackgroundColor = UIColor.SystemBackground;
            Ui.MakeScrollStack(View, out var st);

            st.AddArrangedSubview(Ui.Label(
                "把谱面转成 SUS / WebSekai / USC / OpenSekai zip，或导出舞萌 Simai 文件夹（maidata + 音频 + 曲绘，自动压 zip）。",
                12, false, UIColor.SecondaryLabel));

            _btnPick = Ui.Button("＋ 选择谱面（可多选）", PickFiles);
            _btnClear = Ui.Button("清空已选", (s, e) => { _inputs.Clear(); RefreshInputs(); }, false, 13);
            _inputsLabel = Ui.Label("（未选择）", 12, false, UIColor.TertiaryLabel);
            st.AddArrangedSubview(Ui.SectionBox("输入（.sus / .sekai / .usc / .zip / 文件夹）",
                Ui.VStack(8, _btnPick, _btnClear, _inputsLabel)));

            _targetSeg = MakeSeg(new[] { "SUS", "Sekai", "USC", "ZIP", "舞萌" });
            _targetSeg.ApportionsSegmentWidthsByContent = true;
            _targetSeg.ValueChanged += TargetChanged;
            st.AddArrangedSubview(Ui.SectionBox("目标格式", _targetSeg));

            // ---- 舞萌参数 ----
            _modeSeg = MakeSeg(new[] { "单键位", "全键分配(推荐)", "自定义两键" });
            _modeSeg.ValueChanged += (s, e) => UpdateMaiEnabled();

            _single = MakeStepper(1, 8, 1, 1);
            _a = MakeStepper(1, 8, 1, 1);
            _b = MakeStepper(1, 8, 5, 1);
            _level = MakeStepper(1, 15, 12, 1);
            _off = MakeStepper(-5000, 5000, 0, 50);
            _singleVal = ValLabel("1");
            _aVal = ValLabel("1");
            _bVal = ValLabel("5");
            _levelVal = ValLabel("12");
            _offVal = ValLabel("0");
            _single.ValueChanged += (s, e) => { _singleVal.Text = ((int)_single.Value).ToString(); };
            _a.ValueChanged += (s, e) => { _aVal.Text = ((int)_a.Value).ToString(); };
            _b.ValueChanged += (s, e) => { _bVal.Text = ((int)_b.Value).ToString(); };
            _level.ValueChanged += (s, e) => { _levelVal.Text = ((int)_level.Value).ToString(); };
            _off.ValueChanged += (s, e) => { _offVal.Text = ((int)_off.Value).ToString(); };

            var maiStack = Ui.VStack(10,
                _modeSeg,
                StepperRow("单键位置(1-8)", _single, _singleVal),
                StepperRow("两键 A", _a, _aVal),
                StepperRow("两键 B", _b, _bVal),
                StepperRow("舞萌难度(1-15)", _level, _levelVal),
                StepperRow("偏移微调(ms)", _off, _offVal),
                Ui.Label("说明：全键分配会尽量用满外圈 1-8；自定义两键只使用 A～B。" +
                         "长条中継点会自动在旁边空闲键补 Tap，不丢音。iOS 不转码音频，非 mp3 会保留原文件。",
                    10, false, UIColor.SecondaryLabel));
            _maiBox = Ui.SectionBox("舞萌 Simai 参数", maiStack);
            st.AddArrangedSubview(_maiBox);

            _btnRun = Ui.Button("开始转换", Run, true);
            _spinner = new UIActivityIndicatorView(UIActivityIndicatorViewStyle.Medium) { HidesWhenStopped = true };
            st.AddArrangedSubview(Ui.HStack(_btnRun, _spinner));

            _result = Ui.Label("结果会显示在这里。", 11, false, UIColor.SecondaryLabel);
            _result.Font = UIFont.FromName("Menlo", 11) ?? UIFont.SystemFontOfSize(11);
            st.AddArrangedSubview(Ui.SectionBox("执行日志", _result));

            _btnShare = Ui.Button("分享 / 保存全部产物", ShareOutputs, true);
            _btnShare.Enabled = false;
            st.AddArrangedSubview(_btnShare);

            TargetChanged(this, EventArgs.Empty);
        }

        private static UISegmentedControl MakeSeg(string[] titles)
        {
            var seg = new UISegmentedControl();
            foreach (var t in titles) seg.InsertSegment(t, seg.NumberOfSegments, false);
            seg.SelectedSegment = 0;
            return seg;
        }

        private static UIStepper MakeStepper(double min, double max, double val, double step)
            => new UIStepper { MinimumValue = min, MaximumValue = max, Value = val, StepValue = step };

        private static UILabel ValLabel(string t)
            => new UILabel { Text = t, Font = UIFont.BoldSystemFontOfSize(14), TextAlignment = UITextAlignment.Right };

        private static UIStackView StepperRow(string title, UIStepper stepper, UILabel val)
        {
            var lab = Ui.Label(title, 13);
            lab.WidthAnchor.ConstraintGreaterThanOrEqualTo(110).Active = true;
            val.WidthAnchor.ConstraintEqualTo(48).Active = true;
            return Ui.HStack(lab, stepper, val);
        }

        private void TargetChanged(object sender, EventArgs e)
        {
            bool mai = _targetSeg.SelectedSegment == 4;
            if (_maiBox != null) _maiBox.Hidden = !mai;
            UpdateMaiEnabled();
        }

        private void UpdateMaiEnabled()
        {
            if (_modeSeg == null) return;
            bool mai = _targetSeg.SelectedSegment == 4;
            nint mode = _modeSeg.SelectedSegment; // 0 Single 1 Spread 2 Two
            _single.Enabled = mai && mode == 0;
            _a.Enabled = mai && mode == 2;
            _b.Enabled = mai && mode == 2;
            _level.Enabled = mai;
            _off.Enabled = mai;
        }

        private void RefreshInputs()
        {
            if (_inputs.Count == 0)
            {
                _inputsLabel.Text = "（未选择）";
                _inputsLabel.TextColor = UIColor.TertiaryLabel;
            }
            else
            {
                _inputsLabel.TextColor = UIColor.Label;
                _inputsLabel.Text = string.Join("\n", _inputs.Select(p => "• " + Path.GetFileName(p)));
            }
        }

        private void PickFiles(object sender, EventArgs e)
        {
            Picker.Pick(this, async urls =>
            {
                int add = 0;
                foreach (var u in urls)
                {
                    try
                    {
                        var staged = await Task.Run(() => IosFiles.StageUrl(u));
                        if (!_inputs.Contains(staged)) { _inputs.Add(staged); add++; }
                    }
                    catch (System.Exception ex)
                    {
                        Ui.Alert(this, "导入失败", ex.Message);
                    }
                }
                RefreshInputs();
                if (add == 0 && _inputs.Count > 0)
                    Ui.Alert(this, "提示", "所选项目已在列表中。");
            });
        }

        private void SetBusy(bool busy)
        {
            _btnRun.Enabled = !busy;
            _btnPick.Enabled = !busy;
            _btnClear.Enabled = !busy;
            if (busy) _spinner.StartAnimating(); else _spinner.StopAnimating();
        }

        private async void Run(object sender, EventArgs e)
        {
            if (_inputs.Count == 0)
            {
                Ui.Alert(this, "还没选谱面", "先点“选择谱面”，从文件 App 选 .sus / .sekai / .usc / .zip 或文件夹。");
                return;
            }

            nint targetSel = _targetSeg.SelectedSegment;
            bool toMai = targetSel == 4;
            var target = targetSel switch
            {
                0 => ChartFormat.Sus,
                1 => ChartFormat.Sekai,
                2 => ChartFormat.Usc,
                _ => ChartFormat.Zip
            };

            MaiOptions mo = null;
            if (toMai)
            {
                nint mode = _modeSeg.SelectedSegment;
                mo = new MaiOptions
                {
                    Level = (int)_level.Value,
                    SinglePos = (int)_single.Value,
                    PosA = (int)_a.Value,
                    PosB = (int)_b.Value,
                    ExtraOffsetMs = _off.Value,
                    Mode = mode == 0 ? MaiMapMode.Single
                         : mode == 2 ? MaiMapMode.Two
                         : MaiMapMode.Spread
                };
            }

            _outputs = new List<string>();
            var log = new StringBuilder();
            SetBusy(true);
            try
            {
                var inputs = _inputs.ToList();
                await Task.Run(() =>
                {
                    foreach (var input in inputs)
                    {
                        try
                        {
                            string output = ProcessOne(input, toMai, target, mo, log);
                            if (output != null) _outputs.Add(output);
                        }
                        catch (System.Exception ex)
                        {
                            log.AppendLine("❌ " + Path.GetFileName(input) + "：" + ex.Message);
                        }
                    }
                });

                _result.TextColor = UIColor.Label;
                _result.Text = log.ToString().TrimEnd();
                _btnShare.Enabled = _outputs.Count > 0;
                if (_outputs.Count > 0)
                    Ui.Alert(this, "转换完成", $"成功生成 {_outputs.Count} 个产物，点底部按钮分享 / 保存。");
                else
                    Ui.Alert(this, "没有生成产物", "看一下执行日志里的报错，或换一个谱面试试。");
            }
            finally { SetBusy(false); }
        }

        private string ProcessOne(string input, bool toMai, ChartFormat target, MaiOptions mo, StringBuilder log)
        {
            var src = ChartConverter.Detect(input);
            ChartConverter.Load(input, src, out var score, out var meta);
            if (string.IsNullOrWhiteSpace(meta.Title))
                meta.Title = Path.GetFileNameWithoutExtension(input);

            string baseName = IosFiles.SanitizeName(meta.Title);

            if (toMai)
            {
                string folder = IosFiles.UniquePath(Path.Combine(IosPaths.Exports, baseName + "_maimai"));
                var mr = MaiExporter.Export(folder, score, meta, mo);

                string zip = IosFiles.UniquePath(Path.Combine(IosPaths.Exports, baseName + "_maimai.zip"));
                IosFiles.ZipDirectory(folder, zip);

                log.AppendLine("✅ " + Path.GetFileName(input) + " → 舞萌 " + Path.GetFileName(folder));
                log.AppendLine("   Tap " + mr.Taps + " / Break " + mr.Breaks + " / Hold " + mr.Holds +
                               " / Touch " + mr.Touches + " / TouchHold " + mr.TouchHolds +
                               " / 中继Tap " + mr.Relays + " / 跳过 " + mr.Skipped + " / 溢出 " + mr.Overflow);
                foreach (var w in MaiExporter.Warnings.Distinct().Take(10))
                    log.AppendLine("   ⚠ " + w);
                log.AppendLine("   📦 已打包：" + Path.GetFileName(zip) + "（文件夹也在“文件”App 里）");
                return zip;
            }
            else
            {
                string outPath = IosFiles.UniquePath(Path.Combine(IosPaths.Exports, baseName + ChartConverter.Ext(target)));
                ChartConverter.Save(outPath, target, score, meta);

                log.AppendLine("✅ " + Path.GetFileName(input) + "（" + ChartConverter.Name(src) +
                               "）→ " + Path.GetFileName(outPath));
                log.AppendLine("   " + ChartConverter.Summary(score));
                foreach (var w in ChartConverter.LastWarnings(target).Distinct().Take(8))
                    log.AppendLine("   ⚠ " + w);
                return outPath;
            }
        }

        private void ShareOutputs(object sender, EventArgs e)
        {
            if (_outputs.Count == 0) return;
            IosFiles.SharePaths(this, _outputs, _btnShare);
        }
    }
}
