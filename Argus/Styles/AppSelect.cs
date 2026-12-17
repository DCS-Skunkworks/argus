using Avalonia;
using Avalonia.Controls;

namespace Argus.Styles;

public partial class AppSelect : ComboBox
{
    [GeneratedStyledProperty]
    public partial string? Label { get; set; }

    [GeneratedStyledProperty]
    public partial string? Hint { get; set; }
}
