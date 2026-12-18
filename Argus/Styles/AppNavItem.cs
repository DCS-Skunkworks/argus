using Avalonia;
using Avalonia.Controls;

namespace Argus.Styles;

public partial class AppNavItem : ListBoxItem
{
    [GeneratedStyledProperty]
    public partial string? IconPath { get; set; }

    [GeneratedStyledProperty]
    public partial object? Page { get; set; }
}
