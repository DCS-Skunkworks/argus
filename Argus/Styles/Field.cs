using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;

namespace Argus.Styles;

public static class Field
{
    public static readonly AttachedProperty<string?> LabelProperty =
        AvaloniaProperty.RegisterAttached<TextBox, string?>("Label", typeof(Field));

    public static readonly AttachedProperty<string?> HintProperty =
        AvaloniaProperty.RegisterAttached<TextBox, string?>("Hint", typeof(Field));

    public static readonly IValueConverter FirstError = new FuncValueConverter<
        IEnumerable<object>?,
        string?
    >(errors => errors?.FirstOrDefault()?.ToString());

    public static string? GetLabel(TextBox textBox) => textBox.GetValue(LabelProperty);

    public static void SetLabel(TextBox textBox, string? value) =>
        textBox.SetValue(LabelProperty, value);

    public static string? GetHint(TextBox textBox) => textBox.GetValue(HintProperty);

    public static void SetHint(TextBox textBox, string? value) =>
        textBox.SetValue(HintProperty, value);
}
