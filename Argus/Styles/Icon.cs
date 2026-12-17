using Avalonia;
using Avalonia.Controls;

namespace Argus.Styles;

public static class Icon
{
    public static readonly AttachedProperty<string?> PathProperty =
        AvaloniaProperty.RegisterAttached<Control, string?>("Path", typeof(Icon));

    public static string? GetPath(Control control) => control.GetValue(PathProperty);

    public static void SetPath(Control control, string? value) =>
        control.SetValue(PathProperty, value);
}
