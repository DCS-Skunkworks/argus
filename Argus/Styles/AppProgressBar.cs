using Avalonia;
using Avalonia.Controls;

namespace Argus.Styles;

public partial class AppProgressBar : ProgressBar
{
    [GeneratedStyledProperty]
    public partial string? Label { get; set; }
}
