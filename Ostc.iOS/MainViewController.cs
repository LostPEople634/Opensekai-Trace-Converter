using Foundation;
using UIKit;
using System.Text.Json.Nodes;
using OpenSekaiTraceTool;

namespace Ostc.iOS
{
    /// <summary>主菜单：两大功能入口 + 导入暂存 + 导出产物管理。</summary>
    public class MainViewController : UIViewController
    {
        private UIStackView _importsStack;
        private UIStackView _exportsStack;
        private UILabel _importEmpty;
        private UILabel _exportEmpty;

        public override void ViewDidLoad()
        {
            base.ViewDidLoad();
            Title = "OSTC 转换器";
            View.BackgroundColor = UIColor.SystemBackground;

            NavigationItem.RightBarButtonItem = new UIBarButtonItem(
                "说明/自测", UIBarButtonItemStyle.Plain,
                (s, e) => NavigationController?.PushViewController(new AboutViewController(), true));

            Ui.MakeScrollStack(View, out var root);

            var title = Ui.Label("OpenSekai Trace 转换器", 22, true);
            title.TextAlignment = UITextAlignment.Center;
            var sub = Ui.Label("iOS 自签测试版 alpha.2 · by 豆包工作,@辣椒油助燃", 12, false, UIColor.SecondaryLabel);
            sub.TextAlignment = UITextAlignment.Center;

            var btnTrace = Ui.Button("① Trace 化谱面（zip / 文件夹 / sus·usc·sekai）",
                (s, e) => NavigationController?.PushViewController(new TraceViewController(), true), true);
            var btnConvert = Ui.Button("② 格式互转 · 舞萌 Simai 导出",
                (s, e) => NavigationController?.PushViewController(new ConvertViewController(), true), true);

            var btnPick = Ui.Button("＋ 从“文件”App 选择谱面（可多选）", PickFiles);
            _importEmpty = Ui.Label("（还没有导入文件）", 12, false, UIColor.TertiaryLabel);
            _importsStack = Ui.VStack(6);
            var importBox = Ui.SectionBox("导入暂存（复制到本 App，可删除）",
                Ui.VStack(8, btnPick, _importEmpty, _importsStack));

            _exportEmpty = Ui.Label("（还没有导出产物）", 12, false, UIColor.TertiaryLabel);
            _exportsStack = Ui.VStack(6);
            var exportBox = Ui.SectionBox("导出产物（点文件名即可分享 / 存到“文件”）",
                Ui.VStack(8, _exportEmpty, _exportsStack));

            var tip = Ui.Label(
                "也可以在微信 / QQ / “文件”App 里选“用其他应用打开 → OSTC转换器”直接导入。\n" +
                "所有转换都在手机本地完成，不会上传谱面或账号信息。\n" +
                "免费 Apple ID 自签一般 7 天左右到期，到期后连电脑用爱思重签、覆盖安装即可。",
                11, false, UIColor.SecondaryLabel);

            root.AddArrangedSubview(title);
            root.AddArrangedSubview(sub);
            root.AddArrangedSubview(btnTrace);
            root.AddArrangedSubview(btnConvert);
            root.AddArrangedSubview(importBox);
            root.AddArrangedSubview(exportBox);
            root.AddArrangedSubview(tip);

            IncomingQueue.Imported += OnIncoming;
            IncomingQueue.Drain();
        }

        private void OnIncoming(string path)
        {
            try { InvokeOnMainThread(RefreshAll); } catch { }
        }

        public override void ViewWillAppear(bool animated)
        {
            base.ViewWillAppear(animated);
            RefreshAll();
        }

        private void PickFiles(object sender, EventArgs e)
        {
            Picker.Pick(this, async urls =>
            {
                int ok = 0;
                foreach (var u in urls)
                {
                    try
                    {
                        await Task.Run(() => IosFiles.StageUrl(u));
                        ok++;
                    }
                    catch (System.Exception ex)
                    {
                        Ui.Alert(this, "导入失败", ex.Message);
                    }
                }
                RefreshAll();
                if (ok > 0)
                    Ui.Alert(this, "导入完成", $"已复制 {ok} 项到本 App。\n点上方 ① 或 ② 选择它开始转换。");
            });
        }

        public void RefreshAll()
        {
            if (_importsStack == null || _exportsStack == null) return;
            Clear(_importsStack);
            Clear(_exportsStack);

            var imports = ListEntries(IosPaths.Imports);
            _importEmpty.Hidden = imports.Count > 0;
            foreach (var p in imports) _importsStack.AddArrangedSubview(BuildImportRow(p));

            var exports = ListEntries(IosPaths.Exports);
            _exportEmpty.Hidden = exports.Count > 0;
            foreach (var p in exports) _exportsStack.AddArrangedSubview(BuildExportRow(p));
        }

        private static List<string> ListEntries(string dir)
        {
            var list = new List<string>();
            try
            {
                if (Directory.Exists(dir))
                    list.AddRange(Directory.GetFileSystemEntries(dir));
            }
            catch { }
            return list.OrderByDescending(p =>
            {
                try { return Directory.GetLastWriteTime(p); } catch { return DateTime.MinValue; }
            }).ToList();
        }

        private UIView BuildImportRow(string path)
        {
            bool dir = Directory.Exists(path);
            var name = Ui.Label((dir ? "📁 " : "📄 ") + Path.GetFileName(path), 13);
            var sub = Ui.Label((dir ? "文件夹" : "文件") + " · " + IosFiles.HumanSize(IosFiles.SizeOf(path)),
                10, false, UIColor.SecondaryLabel);
            var texts = Ui.VStack(2, name, sub);

            var del = Ui.Button("删除", (s, e) => ConfirmDeleteImport(path), false, 12);
            del.SetTitleColor(UIColor.SystemRed, UIControlState.Normal);
            del.WidthAnchor.ConstraintEqualTo(62).Active = true;

            var row = Ui.HStack(texts, del);
            texts.SetContentHuggingPriority(250f, UILayoutConstraintAxis.Horizontal);
            return row;
        }

        private void ConfirmDeleteImport(string path)
        {
            var a = UIAlertController.Create("删除导入项",
                "只删除本 App 里的暂存副本，不会动你在“文件”/微信里的原文件。\n\n" + Path.GetFileName(path),
                UIAlertControllerStyle.Alert);
            a.AddAction(UIAlertAction.Create("取消", UIAlertActionStyle.Cancel, null));
            a.AddAction(UIAlertAction.Create("删除", UIAlertActionStyle.Destructive,
                _ => { IosFiles.DeleteAny(path); RefreshAll(); }));
            PresentViewController(a, true, null);
        }

        private UIView BuildExportRow(string path)
        {
            bool dir = Directory.Exists(path);
            var share = Ui.Button((dir ? "📦 " : "📄 ") + Path.GetFileName(path),
                (s, e) => IosFiles.SharePaths(this, new[] { path }, (UIView)s), false, 12);
            share.ContentHorizontalAlignment = UIControlContentHorizontalAlignment.Left;
            share.SetContentHuggingPriority(250f, UILayoutConstraintAxis.Horizontal);

            var del = Ui.Button("删除", (s, e) =>
            {
                IosFiles.DeleteAny(path);
                RefreshAll();
            }, false, 12);
            del.SetTitleColor(UIColor.SystemRed, UIControlState.Normal);
            del.WidthAnchor.ConstraintEqualTo(58).Active = true;

            return Ui.HStack(share, del);
        }

        private static void Clear(UIStackView stack)
        {
            foreach (var v in stack.ArrangedSubviews)
            {
                stack.RemoveArrangedSubview(v);
                v.RemoveFromSuperview();
            }
        }
    }

    /// <summary>使用说明 + 保留 alpha.1 的核心自测，方便真机排障。</summary>
    public class AboutViewController : UIViewController
    {
        private UILabel _result;

        public override void ViewDidLoad()
        {
            base.ViewDidLoad();
            Title = "说明 / 核心自测";
            View.BackgroundColor = UIColor.SystemBackground;
            Ui.MakeScrollStack(View, out var st);

            string info =
                "【① Trace 化谱面】\n" +
                "把 OpenSekai 谱面里的点击、上滑、长条头/尾转成 Trace 音符，输出一个新的 *_trace.zip（保留音频和曲绘，不修改你的原文件）。支持 .zip 谱面包、解压后的谱面文件夹，也支持 .sus/.usc/.sekai（会先经标准格式中转）。\n\n" +
                "【② 格式互转 · 舞萌导出】\n" +
                "· 互转：SUS / WebSekai(.sekai) / USC / OpenSekai(.zip)。\n" +
                "· 舞萌 Simai：导出 Visual MaiMai / MiaCode / AstroDX 通用的 maidata.txt + 音频 + 曲绘文件夹，并自动压成 zip。\n" +
                "· 三种键位：单键位（全部放同一个外圈键）、全键分配（按轨道尽量用满 1-8，默认）、自定义两键（只使用 A～B 两键）。\n" +
                "· PJSK 长条中间的中継点不会丢：会在长条旁边空闲键上补一个 Tap，并自动避开正在按住的同键。\n\n" +
                "【iOS 与电脑版的差异】\n" +
                "· 手机访问不到电脑上的游戏曲库目录，请用“文件 App 选择”或从微信/QQ/文件 App 分享导入。\n" +
                "· 产物保存在“文件 App → 我的 iPhone → OSTC转换器”，也可在本页直接分享到微信/QQ/AirDrop。\n" +
                "· iOS 不调用外部 ffmpeg：音频请尽量用 .mp3/.ogg/.wav；舞萌导出遇到非 mp3 会保留原始音频文件并提示。\n\n" +
                "【隐私与签名】\n" +
                "全部计算在本机完成，不上传文件、不读取 Apple ID。免费自签证书一般 7 天有效，过期 App 会闪退/打不开，连电脑用爱思对新 IPA 重签覆盖安装即可。";

            st.AddArrangedSubview(Ui.Label(info, 13));

            var btn = Ui.Button("运行核心自测（Trace 转换）", RunSelfTest, true);
            st.AddArrangedSubview(btn);

            _result = Ui.Label("点按钮调用 Ostc.Core 里的 TraceConverter.Apply …", 11, false, UIColor.SecondaryLabel);
            _result.Font = UIFont.FromName("Menlo", 11) ?? UIFont.SystemFontOfSize(11);
            st.AddArrangedSubview(_result);
        }

        private void RunSelfTest(object sender, EventArgs e)
        {
            try
            {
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

                _result.TextColor = UIColor.Label;
                _result.Text =
                    "Apply OK: Tap=" + r.Tap + " Flick=" + r.Flick + " Total=" + r.Total + "\n" +
                    "note0 -> base=" + n0?["noteBaseType"] + " cat=" + n0?["category"] + "（期望 11/4）\n" +
                    "note1 -> base=" + n1?["noteBaseType"] + " cat=" + n1?["category"] + "（期望 4/8）\n" +
                    "HasFfmpeg()=" + TraceConverter.HasFfmpeg() + "（iOS 期望 False）\n" +
                    "Core 程序集: " + an.Name + " v" + an.Version + "\n" +
                    "✅ 核心库在 iOS 上运行正常。";
            }
            catch (System.Exception ex)
            {
                _result.TextColor = UIColor.SystemRed;
                _result.Text = "❌ 自测失败：" + ex;
            }
        }
    }
}
