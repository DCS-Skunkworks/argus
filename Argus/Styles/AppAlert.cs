using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;

namespace Argus.Styles;

public partial class AppAlert : ContentControl
{
    [GeneratedStyledProperty]
    public partial string? Title { get; set; }

    [GeneratedStyledProperty]
    public partial string? Message { get; set; }

    [GeneratedStyledProperty]
    public partial ICommand? DismissCommand { get; set; }
}
