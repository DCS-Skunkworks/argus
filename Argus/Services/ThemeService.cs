using System;
using Argus.Options;
using Avalonia;
using Avalonia.Styling;

namespace Argus.Services;

public class ThemeService : IThemeService
{
    public void Apply(Theme theme)
    {
        Application.Current!.RequestedThemeVariant = theme switch
        {
            Theme.System => ThemeVariant.Default,
            Theme.Light => ThemeVariant.Light,
            Theme.Dark => ThemeVariant.Dark,
            _ => throw new ArgumentOutOfRangeException(nameof(theme), theme, null),
        };
    }
}
