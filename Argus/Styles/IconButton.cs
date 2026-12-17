using Avalonia;
using Avalonia.Controls;

namespace Argus.Styles;

public partial class IconButton : Button
{
    [GeneratedStyledProperty]
    public partial string? IconPath { get; set; }
}
