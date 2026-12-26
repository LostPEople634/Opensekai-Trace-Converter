using Foundation;
using UIKit;
using System.Text;
using System.Text.Json.Nodes;
using OpenSekaiTraceTool;

namespace Ostc.iOS
{
    /// <summary>功能①：OpenSekai 谱面 Trace 化，输出新的 *_trace.zip（不改原文件）。</summary>
    public class TraceViewController : UIViewController
    {
        private readonly List<string> _inputs = new();
        private UILabel _inputsLabel;
        private UISwitch _swTap, _swFlick, _swHead, _swTail;
        private UISegmentedControl _colorSeg;
        private UIButton _btnRun, _btnShare, _btnPick, _btnClear;
        private UIActivityIndicatorView _spinner;
        private UILabel _result;
        private List<string> _outputs = new();

        public override void ViewDidLoad()
        {
            base.ViewDidLoad();
            Title = "① Trace 化谱面";
            View.BackgroundColor = UIColor.SystemBackground;
            Ui.MakeScrollStack(View, out var st);

            st.AddArrangedSubview(Ui.Label(
                "把点击 / 上滑 / 长条头尾转成 Trace 音符，输出新的 *_trace.zip（保留音频曲绘，不改原文件）。",
                12, false, UIColor.SecondaryLabel));

            _btnPick = Ui.Button("＋ 选择谱面（可多选）", PickFiles);
            _btnClear = Ui.Button("清空已选", (s, e) => { _inputs.Clear(); RefreshInputs(); }, false, 13);
            _inputsLabel = Ui.Label("（未选择）", 12, false, UIColor.TertiaryLabel);
            st.AddArrangedSubview(Ui.SectionBox("输入（.zip / 文件夹 / .sus / .usc / .sekai）",
                Ui.VStack(8, _btnPick, _btnClear, _inputsLabel)));

            _swTap = new UISwitch { On = true };
            _swFlick = new UISwitch { On = true };
            _swHead = new UISwitch { On = true };
            _swTail = new UISwitch { On = true };
            var optStack = Ui.VStack(8,
                SwitchRow(_swTap, "点击键 → Trace（绿线）"),
                SwitchRow(_swFlick, "上滑键 → Trace（带箭头红线）"),
                SwitchRow(_swHead, "长条开头 → Trace 长条"),
                SwitchRow(_swTail, "长条结尾 → Trace 结尾"));

            _colorSeg = MakeSeg(new[] { "保持原色", "全部绿", "全部黄" });
            st.AddArrangedSubview(Ui.SectionBox("转换选项",
                Ui.VStack(10, optStack, Ui.Label("颜色", 13, true), _colorSeg)));

            _btnRun = Ui.Button("开始 Trace 化并生成 zip", Run, true);
            _spinner = new UIActivityIndicatorView(UIActivityIndicatorViewStyle.Medium) { HidesWhenStopped = true };
            st.AddArrangedSubview(Ui.HStack(_btnRun, _spinner));

            _result = Ui.Label("结果会显示在这里。", 11, false, UIColor.SecondaryLabel);
            _result.Font = UIFont.FromName("Menlo", 11) ?? UIFont.SystemFontOfSize(11);
            st.AddArrangedSubview(Ui.SectionBox("执行日志", _result));

            _btnShare = Ui.Button("分享 / 保存全部产物", ShareOutputs, true);
            _btnShare.Enabled = false;
            st.AddArrangedSubview(_btnShare);
        }

        private static UIStackView SwitchRow(UISwitch sw, string text)
            => Ui.HStack(sw, Ui.Label(text, 13));

        private static UISegmentedControl MakeSeg(string[] titles)
        {
            var seg = new UISegmentedControl();
            foreach (var t in titles) seg.InsertSegment(t, seg.NumberOfSegments, false);
            seg.SelectedSegment = 0;
            return seg;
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
                Ui.Alert(this, "还没选谱面", "先点“选择谱面”，从文件 App 选 .zip / 文件夹 / .sus / .usc / .sekai。");
                return;
            }
            if (!_swTap.On && !_swFlick.On && !_swHead.On && !_swTail.On)
            {
                Ui.Alert(this, "没有勾选任何转换项", "四个开关至少开一个，否则不会改动音符。");
                return;
            }

            nint colorSel = _colorSeg.SelectedSegment;
            var opt = new ConvertOptions
            {
                TapToTrace = _swTap.On,
                FlickToTrace = _swFlick.On,
                LongHeadToTrace = _swHead.On,
                LongTailToTrace = _swTail.On,
                Color = colorSel == 1 ? ColorMode.ForceDefault
                      : colorSel == 2 ? ColorMode.ForceCritical
                      : ColorMode.Keep
            };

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
                        string work = Path.Combine(IosPaths.Work, "t_" + Guid.NewGuid().ToString("N").Substring(0, 8));
                        try
                        {
                            Directory.CreateDirectory(work);
                            string outZip = ProcessOne(input, opt, work, log);
                            if (outZip != null) _outputs.Add(outZip);
                        }
                        catch (System.Exception ex)
                        {
                            log.AppendLine("❌ " + Path.GetFileName(input) + "：" + ex.Message);
                        }
                        finally { try { Directory.Delete(work, true); } catch { } }
                    }
                });

                _result.TextColor = UIColor.Label;
                _result.Text = log.ToString().TrimEnd();
                _btnShare.Enabled = _outputs.Count > 0;
                if (_outputs.Count > 0)
                    Ui.Alert(this, "转换完成", $"成功生成 {_outputs.Count} 个 Trace 化谱面包，点底部按钮分享 / 保存。");
                else
                    Ui.Alert(this, "没有生成产物", "看一下执行日志里的报错，或换一个谱面试试。");
            }
            finally { SetBusy(false); }
        }

        private string ProcessOne(string input, ConvertOptions opt, string work, StringBuilder log)
        {
            string chartDir;
            string ext = Path.GetExtension(input).ToLowerInvariant();

            if (Directory.Exists(input))
            {
                string copy = Path.Combine(work, "src");
                IosFiles.CopyDirectory(input, copy);
                chartDir = IosFiles.FindChartDir(copy);
            }
            else if (ext == ".zip")
            {
                string unz = Path.Combine(work, "unzipped");
                IosFiles.ExtractZip(input, unz);
                chartDir = IosFiles.FindChartDir(unz);
            }
            else
            {
                // .sus/.usc/.sekai/.json：先用核心标准流程转成 OpenSekai zip，再 Trace 化
                var fmt = ChartConverter.Detect(input);
                ChartConverter.Load(input, fmt, out var score, out var meta);
                string packZip = Path.Combine(work, "pack.zip");
                ChartConverter.Save(packZip, ChartFormat.Zip, score, meta);
                string unz = Path.Combine(work, "unzipped");
                IosFiles.ExtractZip(packZip, unz);
                chartDir = IosFiles.FindChartDir(unz);
                log.AppendLine("ℹ️ " + Path.GetFileName(input) + " 经 " + ChartConverter.Name(fmt) + " 中转后 Trace 化");
            }

            if (chartDir == null || !File.Exists(Path.Combine(chartDir, "score.json")))
                throw new System.Exception("没找到 score.json / manifest.json，不是可转换的 OpenSekai 谱面");

            var r = TraceConverter.ConvertFolder(chartDir, opt, false);
            string title = ReadTitle(chartDir);
            string outZip = IosFiles.UniquePath(
                Path.Combine(IosPaths.Exports, IosFiles.SanitizeName(title) + "_trace.zip"));
            IosFiles.ZipDirectory(chartDir, outZip);

            log.AppendLine("✅ " + Path.GetFileName(input) + " → " + Path.GetFileName(outZip));
            log.AppendLine("   Tap " + r.Tap + " / Flick " + r.Flick +
                           " / 长条头 " + r.LongHead + " / 长条尾 " + r.LongTail + "，共 " + r.Total);
            if (r.Total == 0)
                log.AppendLine("   ⚠ 没有可转换音符（可能已经是 Trace 谱，或类型不匹配），输出为原谱打包。");
            return outZip;
        }

        private static string ReadTitle(string chartDir)
        {
            try
            {
                string mp = Path.Combine(chartDir, "manifest.json");
                if (File.Exists(mp) && JsonNode.Parse(File.ReadAllText(mp)) is JsonObject m)
                {
                    string t = m["scoreTitle"]?.GetValue<string>() ?? m["title"]?.GetValue<string>();
                    if (!string.IsNullOrWhiteSpace(t)) return t;
                }
            }
            catch { }
            return "trace_chart";
        }

        private void ShareOutputs(object sender, EventArgs e)
        {
            if (_outputs.Count == 0) return;
            IosFiles.SharePaths(this, _outputs, _btnShare);
        }
    }
}
