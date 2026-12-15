using Avalonia;
using Avalonia.Controls;

namespace Argus.Styles;

public static class Icon
{
    public static readonly AttachedProperty<string?> PathProperty =
        AvaloniaProperty.RegisterAttached<Button, string?>("Path", typeof(Icon));

    public static string? GetPath(Button button) => button.GetValue(PathProperty);

    public static void SetPath(Button button, string? value) =>
        button.SetValue(PathProperty, value);
}
