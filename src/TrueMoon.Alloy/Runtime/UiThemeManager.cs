using TrueMoon.Argentis.Styling;

namespace TrueMoon.Alloy.Runtime;

internal sealed class UiThemeManager(UiSession session) : IUiThemeManager
{
    private readonly Dictionary<string, Theme> _themes = new(StringComparer.Ordinal)
    {
        [Theme.Dark.Id!] = Theme.Dark,
        [Theme.Light.Id!] = Theme.Light
    };

    public Theme Current
    {
        get { session.VerifyAccess(); return session.Root.Theme; }
    }

    public void Register(Theme theme)
    {
        session.VerifyAccess();
        ArgumentNullException.ThrowIfNull(theme);
        ArgumentException.ThrowIfNullOrWhiteSpace(theme.Id);
        _themes[theme.Id] = theme;
    }

    public void Select(string id)
    {
        session.VerifyRendering();
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        var theme = _themes[id];
        if (!ReferenceEquals(theme, Current)) session.SetTheme(theme);
    }

    public void ToggleLightDark()
    {
        var current = Current;
        var palette = _themes[current.Id == Theme.Dark.Id ? Theme.Light.Id! : Theme.Dark.Id!];
        session.SetTheme(palette with
        {
            FontFamily = current.FontFamily, FontSize = current.FontSize,
            FontWeight = current.FontWeight, FontItalic = current.FontItalic, ReduceMotion = current.ReduceMotion
        });
    }
}
