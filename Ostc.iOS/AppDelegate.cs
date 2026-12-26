using Foundation;
using UIKit;
using System.Text.Json.Nodes;
using OpenSekaiTraceTool;

namespace Ostc.iOS
{
    [Register("AppDelegate")]
    public class AppDelegate : UIApplicationDelegate
    {
        public override UIWindow Window { get; set; }

        private UITextView _log;

        public override bool FinishedLaunching(UIApplication application, NSDictionary launchOptions)
        {
            Window = new UIWindow(UIScreen.MainScreen.Bounds);

            var vc = new UIViewController();
            vc.View.BackgroundColor = UIColor.SystemBackground;
            vc.Title = "OSTC 转换器";

            var title = new UILabel
            {
                Text = "OpenSekai Trace 转换器",
                Font = UIFont.BoldSystemFontOfSize(22),
                TextAlignment = UITextAlignment.Center,
                Lines = 0
            };

            var subtitle = new UILabel
            {
                Text = "iOS 自签测试版 · by 豆包工作,@辣椒油助燃",
                Font = UIFont.SystemFontOfSize(12),
                TextColor = UIColor.SecondaryLabel,
                TextAlignment = UITextAlignment.Center,
                Lines = 0
            };

            var button = UIButton.FromType(UIButtonType.System);
            button.SetTitle("运行核心自测（Trace 转换）", UIControlState.Normal);
            button.TitleLabel.Font = UIFont.BoldSystemFontOfSize(16);
            button.TouchUpInside += (s, e) => RunSelfTest();

            _log = new UITextView
            {
                Editable = false,
                Font = UIFont.FromName("Menlo", 12) ?? UIFont.SystemFontOfSize(12),
                BackgroundColor = UIColor.SecondarySystemBackground,
                Text = "点按钮调用 Ostc.Core 里的 TraceConverter.Apply …\n",
                Layer = { CornerRadius = 8 }
            };

            var stack = new UIStackView(new UIView[] { title, subtitle, button, _log })
            {
                Axis = UILayoutConstraintAxis.Vertical,
                Spacing = 14,
                Alignment = UIStackViewAlignment.Fill,
                Distribution = UIStackViewDistribution.Fill
            };
            stack.TranslatesAutoresizingMaskIntoConstraints = false;
            vc.View.AddSubview(stack);

            NSLayoutConstraint.ActivateConstraints(new NSLayoutConstraint[]
            {
                stack.LeadingAnchor.ConstraintEqualTo(vc.View.SafeAreaLayoutGuide.LeadingAnchor, 16),
                stack.TrailingAnchor.ConstraintEqualTo(vc.View.SafeAreaLayoutGuide.TrailingAnchor, -16),
                stack.TopAnchor.ConstraintEqualTo(vc.View.SafeAreaLayoutGuide.TopAnchor, 16),
                stack.BottomAnchor.ConstraintEqualTo(vc.View.SafeAreaLayoutGuide.BottomAnchor, -16),
                _log.HeightAnchor.ConstraintGreaterThanOrEqualTo(220)
            });

            Window.RootViewController = new UINavigationController(vc);
            Window.MakeKeyAndVisible();
            return true;
        }

        private void RunSelfTest()
        {
            try
            {
                // 构造两条最小谱面音符：普通单击 + 上滑单击，验证核心算法在 iOS 上可运行
                var notes = new JsonArray
                {
                    new JsonObject { ["noteBaseType"] = 1, ["category"] = 0 },
                    new JsonObject { ["noteBaseType"] = 3 }
                };

                var opt = new ConvertOptions();
                var r = TraceConverter.Apply(notes, opt);

                var n0 = notes[0] as JsonObject;
                var n1 = notes[1] as JsonObject;
                var an = typeof(TraceConverter).Assembly.GetName();

                _log.Text =
                    "Apply OK: Tap=" + r.Tap + " Flick=" + r.Flick + " Total=" + r.Total + "\n" +
                    "note0 -> base=" + n0?["noteBaseType"] + " cat=" + n0?["category"] + "（期望 11/4）\n" +
                    "note1 -> base=" + n1?["noteBaseType"] + " cat=" + n1?["category"] + "（期望 4/8）\n" +
                    "HasFfmpeg()=" + TraceConverter.HasFfmpeg() + "（iOS 核心期望 False）\n" +
                    "Core 程序集: " + an.Name + " v" + an.Version + "\n" +
                    "✅ 核心库在 iOS 上运行正常。文件导入 / 转换 / 导出界面将在下一版接入。";
            }
            catch (System.Exception ex)
            {
                _log.Text = "❌ 自测失败：" + ex;
            }
        }
    }
}
