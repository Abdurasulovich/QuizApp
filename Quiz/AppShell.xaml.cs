using CommunityToolkit.Maui.Behaviors;
using CommunityToolkit.Maui.Core;
using Quiz.Views;


namespace Quiz
{
    public partial class AppShell : Shell
    {
        private StatusBarBehavior _statusBarBehavior;

        public AppShell()
        {
            try
            {

                InitializeComponent();

#if IOS15_0_OR_GREATER || ANDROID
                _statusBarBehavior = this.Behaviors.OfType<StatusBarBehavior>().FirstOrDefault();

                UpdateStatusBar(App.Current.RequestedTheme);

                App.Current.RequestedThemeChanged += (s, e) =>
                {
                    UpdateStatusBar(e.RequestedTheme);
                };
#endif
                RegisterRoutes();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"AppShell Error: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack: {ex.StackTrace}");
            }
        }

        private static void RegisterRoutes()
        {
            Routing.RegisterRoute(nameof(QuestionPage), typeof(QuestionPage));
            Routing.RegisterRoute(nameof(ResultPage), typeof(ResultPage));

            System.Diagnostics.Debug.WriteLine("AppShell initialized");
        }
        private void UpdateStatusBar(AppTheme theme)
        {
            var window = Application.Current?.Windows.FirstOrDefault();
            if (window == null) return;
            if (_statusBarBehavior == null) return;

#if ANDROID
        var activity = window.Handler?.PlatformView as Android.App.Activity;

        if (theme == AppTheme.Dark)
        {
            _statusBarBehavior.StatusBarColor = Color.Parse("#1f1f1f");
            _statusBarBehavior.StatusBarStyle = StatusBarStyle.LightContent;

            activity.Window?.SetNavigationBarColor(Android.Graphics.Color.ParseColor("#141414"));
            activity.Window?.SetStatusBarColor(Android.Graphics.Color.ParseColor("#1f1f1f"));
        }
        else
        {
            _statusBarBehavior.StatusBarColor = Color.Parse("#F2F4F6");
            _statusBarBehavior.StatusBarStyle = StatusBarStyle.DarkContent;

            activity.Window?.SetNavigationBarColor(Android.Graphics.Color.ParseColor("#FFFFFF"));
            activity.Window?.SetStatusBarColor(Android.Graphics.Color.ParseColor("#F2F4F6"));
        }
#endif

#if IOS
        if (theme == AppTheme.Dark)
        {
            _statusBarBehavior.StatusBarColor = Color.Parse("#1f1f1f");
            _statusBarBehavior.StatusBarStyle = StatusBarStyle.LightContent;
        }
        else
        {
            _statusBarBehavior.StatusBarColor = Color.Parse("#F2F4F6");
            _statusBarBehavior.StatusBarStyle = StatusBarStyle.DarkContent;
        }
#endif
        }
    }
}
