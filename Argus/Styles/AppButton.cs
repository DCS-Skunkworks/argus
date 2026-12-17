using Avalonia;
using Avalonia.Controls;

namespace Argus.Styles;

public partial class AppButton : Button
{
    [GeneratedStyledProperty]
    public partial string? IconPath { get; set; }
}
