using Foundation;
using UIKit;
using OpenSekaiTraceTool;

namespace Ostc.iOS
{
    [Register("AppDelegate")]
    public class AppDelegate : UIApplicationDelegate
    {
        public override UIWindow Window { get; set; }
        public static MainViewController Main { get; private set; }

        public override bool FinishedLaunching(UIApplication application, NSDictionary launchOptions)
        {
            // 必须在任何 Core 文件/设置访问前注入 iOS 沙盒目录
            IosPaths.Init();
            try
            {
                AppSettings.DataDirectoryOverride = IosPaths.AppData;
                AppSettings.Load();
            }
            catch { }

            Window = new UIWindow(UIScreen.MainScreen.Bounds);
            Main = new MainViewController();
            var nav = new UINavigationController(Main);
            nav.NavigationBar.PrefersLargeTitles = false;
            Window.RootViewController = nav;
            Window.MakeKeyAndVisible();

            // App 未运行时被“用其他应用打开”唤起
            if (launchOptions != null && launchOptions.ContainsKey(UIApplication.LaunchOptionsUrlKey))
            {
                if (launchOptions[UIApplication.LaunchOptionsUrlKey] is NSUrl url)
                    HandleIncoming(url);
            }
            return true;
        }

        // App 在后台/运行中被文件打开
        public override bool OpenUrl(UIApplication app, NSUrl url, NSDictionary options)
        {
            HandleIncoming(url);
            return true;
        }

        private void HandleIncoming(NSUrl url)
        {
            try
            {
                string staged = IosFiles.StageUrl(url);
                IncomingQueue.Add(staged);
            }
            catch (System.Exception ex)
            {
                Console.WriteLine("OSTC incoming import failed: " + ex.Message);
            }
        }
    }
}
