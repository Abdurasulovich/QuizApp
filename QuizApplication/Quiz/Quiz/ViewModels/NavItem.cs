using CommunityToolkit.Mvvm.ComponentModel;

namespace Quiz.ViewModels;

public partial class NavItem : ObservableObject
{
    private static readonly Color CurrentBg = Color.FromArgb("#0A84FF");
    private static readonly Color CorrectBg = Color.FromArgb("#34C759");
    private static readonly Color WrongBg = Color.FromArgb("#FF3B30");

    private static readonly Color DefaultLight = Color.FromArgb("#E5E5EA");
    private static readonly Color DefaultDark = Color.FromArgb("#2C2C2E");

    private readonly EventHandler<AppThemeChangedEventArgs> _themeHandler;

    public int Index { get; init; }
    public int DisplayNumber => Index + 1;

    [ObservableProperty] private bool isCurrent;
    [ObservableProperty] private bool isAnswered;
    [ObservableProperty] private bool isCorrect;

    public NavItem()
    {
        _themeHandler = (_, _) =>
        {
            OnPropertyChanged(nameof(BackgroundColor));
            OnPropertyChanged(nameof(LabelTextColor)); // <-- qo'shimcha
        };

        if (Application.Current is not null)
            Application.Current.RequestedThemeChanged += _themeHandler;
    }
    // NavItem.cs ga qo'shimcha
    public Color LabelTextColor
    {
        get
        {
            if (IsCurrent || IsAnswered) return Colors.White;

            return Application.Current?.RequestedTheme == AppTheme.Dark
                ? Colors.White
                : Color.FromArgb("#1C1C1E");
        }
    }

    public Color BackgroundColor
    {
        get
        {
            if (IsCurrent) return CurrentBg;
            if (IsAnswered) return IsCorrect ? CorrectBg : WrongBg;

            return Application.Current?.RequestedTheme == AppTheme.Dark
                ? DefaultDark
                : DefaultLight;
        }
    }

    partial void OnIsCurrentChanged(bool value)
    {
        OnPropertyChanged(nameof(BackgroundColor));
        OnPropertyChanged(nameof(LabelTextColor));
    }

    partial void OnIsAnsweredChanged(bool value)
    {
        OnPropertyChanged(nameof(BackgroundColor));
        OnPropertyChanged(nameof(LabelTextColor));
    }

    partial void OnIsCorrectChanged(bool value) => OnPropertyChanged(nameof(BackgroundColor));
}