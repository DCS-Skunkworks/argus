using Avalonia;
using Avalonia.Controls;

namespace Argus.Styles;

public partial class AppNavLink : HyperlinkButton
{
    [GeneratedStyledProperty]
    public partial string? IconPath { get; set; }
}
