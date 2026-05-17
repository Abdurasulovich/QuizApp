#if ANDROID
using Android.OS;
using Android.Views;
using AndroidX.Core.View;
#endif
using CommunityToolkit.Maui.Core;

namespace Quiz.Controls;

public class CustomNavigationBarBehavior : Behavior<Page>
{
#pragma warning disable CA1416 // Dereference of a possibly null reference.
    public static readonly BindableProperty NavigationBarStyleProperty =
        BindableProperty.CreateAttached(
            "NavigationBarStyle",
            typeof(NavigationBarStyle),
            typeof(CustomNavigationBarBehavior),
            NavigationBarStyle.Default,
            propertyChanged: OnNavigationBarStyleChanged);

    public static NavigationBarStyle GetNavigationBarStyle(BindableObject view) =>
        (NavigationBarStyle)view.GetValue(NavigationBarStyleProperty);
    public static void SetNavigationBarStyle(BindableObject view, NavigationBarStyle value) =>
        view.SetValue(NavigationBarStyleProperty, value);
    private static void OnNavigationBarStyleChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not Page page)
            return;

        if (newValue is not NavigationBarStyle style)
            return;

#if ANDROID
        ApplyAndroid(style);
#endif
    }

#if ANDROID
    private static void ApplyAndroid(NavigationBarStyle style)
    {
        if (Platform.CurrentActivity?.Window is not { } window)
            return;

        var isLightIcons = style == NavigationBarStyle.DarkContent;

        if (Build.VERSION.SdkInt >= BuildVersionCodes.R)
        {
            var insetsController = WindowCompat.GetInsetsController(window, window.DecorView);
#pragma warning disable CS8602 // Dereference of a possibly null reference.
            insetsController.AppearanceLightNavigationBars = isLightIcons;
#pragma warning restore CS8602 // Dereference of a possibly null reference.
        }
        else if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
        {
#pragma warning disable CS0618 // Type or member is obsolete
            var flags = window.DecorView.SystemUiVisibility;
#pragma warning restore CS0618 // Type or member is obsolete
            if (isLightIcons)
                flags |= (StatusBarVisibility)SystemUiFlags.LightNavigationBar;
            else
                flags &= ~(StatusBarVisibility)SystemUiFlags.LightNavigationBar;
#pragma warning disable CS0618 // Type or member is obsolete
            window.DecorView.SystemUiVisibility = flags;
#pragma warning restore CS0618 // Type or member is obsolete
        }
    }
#pragma warning restore CA1416 // Dereference of a possibly null reference.
#endif
}