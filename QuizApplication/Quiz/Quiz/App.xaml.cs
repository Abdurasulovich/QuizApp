using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Platform;

namespace Quiz
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
#if ANDROID
            Microsoft.Maui.Handlers.EntryHandler.Mapper
                .AppendToMapping(nameof(Entry),
                (handler, view) =>
                {
                    handler.PlatformView.BackgroundTintList =
                        Android.Content.Res.ColorStateList.ValueOf(Colors.Transparent.ToPlatform());

#pragma warning disable CA1416 // Validate platform compatibility
                    handler.PlatformView.TextCursorDrawable?.SetTint(Android.Graphics.Color.ParseColor("#135bec"));
#pragma warning restore CA1416 // Validate platform compatibility
                });
#elif IOS
            Microsoft.Maui.Handlers.EntryHandler.Mapper
            .AppendToMapping(nameof(Entry),
            (handler, view) =>
            {
                handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
                handler.PlatformView.TintColor = UIKit.UIColor.FromRGB(19, 91, 236); // #135bec
            });
#endif
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell());
        }
    }
}