using Foundation;
using UIKit;
using UniformTypeIdentifiers;
using System.IO.Compression;

namespace Ostc.iOS
{
    /// <summary>iOS 沙盒目录。全部产物放在 App 的 Documents 下，
    /// 因 Info.plist 开了 UIFileSharingEnabled，用户可在“文件”App 里直接取。</summary>
    public static class IosPaths
    {
        public static string Docs { get; private set; } = "";
        public static string Imports { get; private set; } = "";
        public static string Exports { get; private set; } = "";
        public static string Work { get; private set; } = "";
        public static string AppData { get; private set; } = "";

        public static void Init()
        {
            var urls = NSFileManager.DefaultManager.GetUrls(
                NSSearchPathDirectory.DocumentDirectory, NSSearchPathDomain.User);
            Docs = urls != null && urls.Length > 0 ? urls[0].Path : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            Imports = Path.Combine(Docs, "Imports");
            Exports = Path.Combine(Docs, "Exports");
            Work = Path.Combine(Path.GetTempPath(), "OstcWork"); // 临时解压/中转放系统缓存，不污染“文件”App
            AppData = Path.Combine(Docs, "appdata");
            foreach (var d in new[] { Imports, Exports, Work, AppData })
            {
                try { Directory.CreateDirectory(d); } catch { }
            }
        }
    }

    /// <summary>系统“用其他应用打开”进来、但主界面还没加载时的暂存队列。</summary>
    public static class IncomingQueue
    {
        public static readonly List<string> Pending = new();
        public static event Action<string> Imported;

        public static void Add(string stagedPath)
        {
            lock (Pending) { Pending.Add(stagedPath); }
            try { Imported?.Invoke(stagedPath); } catch { }
        }

        public static List<string> Drain()
        {
            lock (Pending)
            {
                var copy = new List<string>(Pending);
                Pending.Clear();
                return copy;
            }
        }
    }

    public static class IosFiles
    {
        public static string SanitizeName(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "item";
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            s = s.Replace('/', '_').Replace('\\', '_').Replace(':', '_');
            s = s.Trim();
            return s.Length == 0 ? "item" : s;
        }

        /// <summary>重名时加 _2/_3，文件和目录都检查。</summary>
        public static string UniquePath(string desired)
        {
            if (!File.Exists(desired) && !Directory.Exists(desired)) return desired;
            string dir = Path.GetDirectoryName(desired);
            string name = Path.GetFileNameWithoutExtension(desired);
            string ext = Path.GetExtension(desired);
            for (int i = 2; i < 10000; i++)
            {
                var p = Path.Combine(dir ?? "", name + "_" + i + ext);
                if (!File.Exists(p) && !Directory.Exists(p)) return p;
            }
            return Path.Combine(dir ?? "", name + "_" + Guid.NewGuid().ToString("N").Substring(0, 6) + ext);
        }

        public static void DeleteAny(string p)
        {
            try
            {
                if (Directory.Exists(p)) Directory.Delete(p, true);
                else if (File.Exists(p)) File.Delete(p);
            }
            catch { }
        }

        /// <summary>把文件 App / 其他 App 给的安全域 URL 复制进 Imports 持久保存，返回本地路径。</summary>
        public static string StageUrl(NSUrl url)
        {
            bool scoped = false;
            try { scoped = url.StartAccessingSecurityScopedResource(); } catch { }
            try
            {
                string name = url.LastPathComponent;
                if (string.IsNullOrWhiteSpace(name)) name = "item_" + DateTime.Now.ToString("HHmmss");
                string dest = UniquePath(Path.Combine(IosPaths.Imports, SanitizeName(name)));

                var fm = NSFileManager.DefaultManager;
                NSError err;
                bool ok = fm.Copy(url, NSUrl.FromFilename(dest), out err);
                if (!ok)
                {
                    bool isDir = false;
                    try { isDir = url.HasDirectoryPath; } catch { }
                    if (isDir) CopyDirectory(url.Path, dest);
                    else File.Copy(url.Path, dest, true);
                }
                return dest;
            }
            finally
            {
                if (scoped) { try { url.StopAccessingSecurityScopedResource(); } catch { } }
            }
        }

        public static void CopyDirectory(string src, string dst)
        {
            Directory.CreateDirectory(dst);
            foreach (var f in Directory.GetFiles(src))
            {
                try { File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), true); } catch { }
            }
            foreach (var d in Directory.GetDirectories(src))
                CopyDirectory(d, Path.Combine(dst, Path.GetFileName(d)));
        }

        public static void ExtractZip(string zip, string destDir)
        {
            Directory.CreateDirectory(destDir);
            ZipFile.ExtractToDirectory(zip, destDir, System.Text.Encoding.UTF8, true);
        }

        public static void ZipDirectory(string srcDir, string zipPath)
        {
            if (File.Exists(zipPath)) File.Delete(zipPath);
            ZipFile.CreateFromDirectory(srcDir, zipPath, CompressionLevel.Optimal, false, System.Text.Encoding.UTF8);
        }

        /// <summary>在解压目录/文件夹里定位谱面目录：优先含 manifest.json，其次 score.json。</summary>
        public static string FindChartDir(string root)
        {
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) return null;
            if (File.Exists(Path.Combine(root, "manifest.json")) ||
                File.Exists(Path.Combine(root, "score.json")))
                return root;

            try
            {
                var manifests = Directory.GetFiles(root, "manifest.json", SearchOption.AllDirectories);
                if (manifests.Length > 0) return Path.GetDirectoryName(manifests[0]);
                var scores = Directory.GetFiles(root, "score.json", SearchOption.AllDirectories);
                if (scores.Length > 0) return Path.GetDirectoryName(scores[0]);
            }
            catch { }
            return null;
        }

        public static string HumanSize(long bytes)
        {
            if (bytes <= 0) return "";
            string[] u = { "B", "KB", "MB", "GB" };
            double v = bytes; int i = 0;
            while (v >= 1024 && i < u.Length - 1) { v /= 1024; i++; }
            return v.ToString(i == 0 ? "0" : "0.0") + " " + u[i];
        }

        public static long SizeOf(string path)
        {
            try
            {
                if (File.Exists(path)) return new FileInfo(path).Length;
                if (Directory.Exists(path))
                    return Directory.GetFiles(path, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);
            }
            catch { }
            return 0;
        }

        /// <summary>调系统分享面板。iPad 必须给 popover 锚点，否则崩溃。</summary>
        public static void SharePaths(UIViewController vc, IEnumerable<string> paths, UIView sourceView = null)
        {
            var items = new List<NSObject>();
            foreach (var p in paths)
            {
                if (File.Exists(p) || Directory.Exists(p))
                    items.Add(NSUrl.FromFilename(p));
            }
            if (items.Count == 0) return;

            var av = new UIActivityViewController(items.ToArray(), null);
            if (av.PopoverPresentationController != null)
            {
                av.PopoverPresentationController.SourceView = sourceView ?? vc.View;
                var b = sourceView?.Bounds ?? vc.View.Bounds;
                av.PopoverPresentationController.SourceRect = new CoreGraphics.CGRect(
                    b.X + b.Width * 0.5, b.Y + b.Height - 8.0, 1.0, 1.0);
                av.PopoverPresentationController.PermittedArrowDirections = UIPopoverArrowDirection.Down;
            }
            vc.PresentViewController(av, true, null);
        }
    }

    /// <summary>文件 App 多选器（文件 + 文件夹 + 常见谱面格式）。
    /// 用 C# 事件而不是手写 delegate 子类，避免绑定版本间协议类名/方法名差异。</summary>
    public static class Picker
    {
        public static void Pick(UIViewController vc, Action<NSUrl[]> done)
        {
            UTType T(string id) => UTType.CreateFromIdentifier(id) ?? UTTypes.Data;
            var types = new[]
            {
                T("public.data"),
                T("public.zip-archive"),
                T("public.json"),
                T("public.plain-text"),
                T("public.folder")
            };
            var picker = new UIDocumentPickerViewController(types, true)
            {
                AllowsMultipleSelection = true
            };

            EventHandler<UIDocumentPickedAtUrlsEventArgs> picked = null;
            EventHandler cancelled = null;
            picked = (s, e) =>
            {
                picker.DismissViewController(true, null);
                picker.DidPickDocumentAtUrls -= picked;
                picker.WasCancelled -= cancelled;
                done?.Invoke(e.Urls ?? Array.Empty<NSUrl>());
            };
            cancelled = (s, e) =>
            {
                picker.DismissViewController(true, null);
                picker.DidPickDocumentAtUrls -= picked;
                picker.WasCancelled -= cancelled;
            };
            picker.DidPickDocumentAtUrls += picked;
            picker.WasCancelled += cancelled;

            vc.PresentViewController(picker, true, null);
        }
    }

    /// <summary>纯代码 UI 小工具，统一深色/浅色系统外观。</summary>
    public static class Ui
    {
        public static UILabel Label(string text, float size = 14, bool bold = false, UIColor color = null)
        {
            return new UILabel
            {
                Text = text ?? "",
                Font = bold ? UIFont.BoldSystemFontOfSize(size) : UIFont.SystemFontOfSize(size),
                TextColor = color ?? UIColor.Label,
                Lines = 0,
                LineBreakMode = UILineBreakMode.WordWrap
            };
        }

        public static UIButton Button(string title, EventHandler onClick, bool primary = false, float size = 16)
        {
            var b = UIButton.FromType(UIButtonType.System);
            b.SetTitle(title, UIControlState.Normal);
            b.TitleLabel.Font = UIFont.BoldSystemFontOfSize(size);
            b.Layer.CornerRadius = 10;
            b.ClipsToBounds = true;
            if (primary)
            {
                b.BackgroundColor = UIColor.SystemBlue;
                b.SetTitleColor(UIColor.White, UIControlState.Normal);
                b.ContentEdgeInsets = new UIEdgeInsets(12, 16, 12, 16);
            }
            else
            {
                b.BackgroundColor = UIColor.SecondarySystemBackground;
                b.SetTitleColor(UIColor.SystemBlue, UIControlState.Normal);
                b.ContentEdgeInsets = new UIEdgeInsets(10, 14, 10, 14);
            }
            if (onClick != null) b.TouchUpInside += onClick;
            return b;
        }

        public static UIStackView HStack(params UIView[] views)
        {
            return new UIStackView(views)
            {
                Axis = UILayoutConstraintAxis.Horizontal,
                Spacing = 8,
                Alignment = UIStackViewAlignment.Center,
                Distribution = UIStackViewDistribution.Fill
            };
        }

        public static UIStackView VStack(float spacing = 12, params UIView[] views)
        {
            return new UIStackView(views)
            {
                Axis = UILayoutConstraintAxis.Vertical,
                Spacing = spacing,
                Alignment = UIStackViewAlignment.Fill,
                Distribution = UIStackViewDistribution.Fill
            };
        }

        /// <summary>在 parent 上铺满一个可滚动容器，返回内部纵向 stack。
        /// 结构：scroll(四边贴 SafeArea) -> content(四边贴 ContentLayoutGuide，宽度锁
        /// FrameLayoutGuide) -> stack(四边贴 content 并留边距)。
        /// 注意：NSLayoutDimension 两参数的 ConstraintEqualTo(anchor, x) 第二参是 multiplier
        /// 而不是常量；“宽度 = 另一宽度 - 常量”不能写成 WidthAnchor.ConstraintEqualTo(other,-32)
        /// （会被当成 multiplier=-32，约束失效后多行 label 被压成一个字宽逐字竖排）。</summary>
        public static UIScrollView MakeScrollStack(UIView parent, out UIStackView stack)
        {
            var scroll = new UIScrollView
            {
                TranslatesAutoresizingMaskIntoConstraints = false,
                KeyboardDismissMode = UIScrollViewKeyboardDismissMode.Interactive,
                AlwaysBounceVertical = true
            };
            parent.AddSubview(scroll);

            var content = new UIView { TranslatesAutoresizingMaskIntoConstraints = false };
            scroll.AddSubview(content);

            stack = new UIStackView
            {
                Axis = UILayoutConstraintAxis.Vertical,
                Spacing = 12,
                Alignment = UIStackViewAlignment.Fill,
                Distribution = UIStackViewDistribution.Fill,
                TranslatesAutoresizingMaskIntoConstraints = false
            };
            content.AddSubview(stack);

            NSLayoutConstraint.ActivateConstraints(new[]
            {
                scroll.LeadingAnchor.ConstraintEqualTo(parent.SafeAreaLayoutGuide.LeadingAnchor),
                scroll.TrailingAnchor.ConstraintEqualTo(parent.SafeAreaLayoutGuide.TrailingAnchor),
                scroll.TopAnchor.ConstraintEqualTo(parent.SafeAreaLayoutGuide.TopAnchor),
                scroll.BottomAnchor.ConstraintEqualTo(parent.SafeAreaLayoutGuide.BottomAnchor),

                content.LeadingAnchor.ConstraintEqualTo(scroll.ContentLayoutGuide.LeadingAnchor),
                content.TrailingAnchor.ConstraintEqualTo(scroll.ContentLayoutGuide.TrailingAnchor),
                content.TopAnchor.ConstraintEqualTo(scroll.ContentLayoutGuide.TopAnchor),
                content.BottomAnchor.ConstraintEqualTo(scroll.ContentLayoutGuide.BottomAnchor),
                // 关键：内容宽度锁定为滚动框宽度，只允许纵向滚动，避免水平方向塌缩。
                content.WidthAnchor.ConstraintEqualTo(scroll.FrameLayoutGuide.WidthAnchor),

                stack.LeadingAnchor.ConstraintEqualTo(content.LeadingAnchor, 16),
                stack.TrailingAnchor.ConstraintEqualTo(content.TrailingAnchor, -16),
                stack.TopAnchor.ConstraintEqualTo(content.TopAnchor, 16),
                stack.BottomAnchor.ConstraintEqualTo(content.BottomAnchor, -28)
            });
            return scroll;
        }

        public static void Alert(UIViewController vc, string title, string msg)
        {
            var a = UIAlertController.Create(title, msg, UIAlertControllerStyle.Alert);
            a.AddAction(UIAlertAction.Create("好", UIAlertActionStyle.Default, null));
            vc.PresentViewController(a, true, null);
        }

        public static UIView SectionBox(string title, UIView content)
        {
            var label = Label(title, 13, true, UIColor.SecondaryLabel);
            var box = new UIView
            {
                BackgroundColor = UIColor.SecondarySystemBackground,
                Layer = { CornerRadius = 10 }
            };
            content.TranslatesAutoresizingMaskIntoConstraints = false;
            box.AddSubview(content);
            box.AddSubview(label);
            label.TranslatesAutoresizingMaskIntoConstraints = false;
            NSLayoutConstraint.ActivateConstraints(new[]
            {
                label.TopAnchor.ConstraintEqualTo(box.TopAnchor, 10),
                label.LeadingAnchor.ConstraintEqualTo(box.LeadingAnchor, 12),
                label.TrailingAnchor.ConstraintEqualTo(box.TrailingAnchor, -12),
                content.TopAnchor.ConstraintEqualTo(label.BottomAnchor, 8),
                content.LeadingAnchor.ConstraintEqualTo(box.LeadingAnchor, 12),
                content.TrailingAnchor.ConstraintEqualTo(box.TrailingAnchor, -12),
                content.BottomAnchor.ConstraintEqualTo(box.BottomAnchor, -12)
            });
            return box;
        }
    }
}
