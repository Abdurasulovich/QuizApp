using CommunityToolkit.Mvvm.ComponentModel;

namespace Quiz.ViewModels;

public partial class OptionItem : ObservableObject, IDisposable
{
    private static readonly Color DefaultLight = Color.FromArgb("#F5F5F7");
    private static readonly Color DefaultDark = Color.FromArgb("#2C2C2E");
    private static readonly Color CorrectBg = Color.FromArgb("#34C759");
    private static readonly Color WrongBg = Color.FromArgb("#FF3B30");
    private static readonly Color DefaultFgLight = Color.FromArgb("#1C1C1E");
    private static readonly Color DefaultFgDark = Colors.White;
    private static readonly Color RevealedFg = Colors.White;

    public int Id { get; init; }
    public string Text { get; init; } = string.Empty;
    public bool IsCorrect { get; init; }

    [ObservableProperty] private bool isSelected;
    [ObservableProperty] private bool revealCorrect;
    [ObservableProperty] private bool revealWrong;

    private readonly EventHandler<AppThemeChangedEventArgs> _themeHandler;

    public OptionItem()
    {
        _themeHandler = (_, _) =>
        {
            OnPropertyChanged(nameof(BackgroundColor));
            OnPropertyChanged(nameof(TextColor));
        };

        if (Application.Current is not null)
            Application.Current.RequestedThemeChanged += _themeHandler;
    }

    private static bool IsDark =>
        Application.Current?.RequestedTheme == AppTheme.Dark;

    public Color BackgroundColor
    {
        get
        {
            if (RevealWrong) return WrongBg;
            if (RevealCorrect) return CorrectBg;
            return IsDark ? DefaultDark : DefaultLight;
        }
    }

    public Color TextColor
    {
        get
        {
            if (RevealCorrect || RevealWrong) return RevealedFg;
            return IsDark ? DefaultFgDark : DefaultFgLight;
        }
    }

    partial void OnRevealCorrectChanged(bool value)
    {
        OnPropertyChanged(nameof(BackgroundColor));
        OnPropertyChanged(nameof(TextColor));
    }

    partial void OnRevealWrongChanged(bool value)
    {
        OnPropertyChanged(nameof(BackgroundColor));
        OnPropertyChanged(nameof(TextColor));
    }

    public void Dispose()
    {
        if (Application.Current is not null)
            Application.Current.RequestedThemeChanged -= _themeHandler;
    }
}