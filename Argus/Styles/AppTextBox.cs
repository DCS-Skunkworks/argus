using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;

namespace Argus.Styles;

public partial class AppTextBox : TextBox
{
    public static readonly IValueConverter FirstError = new FuncValueConverter<
        IEnumerable<object>?,
        string?
    >(errors => errors?.FirstOrDefault()?.ToString());

    [GeneratedStyledProperty]
    public partial string? Label { get; set; }

    [GeneratedStyledProperty]
    public partial string? Hint { get; set; }

    [GeneratedStyledProperty]
    public partial string? IconPath { get; set; }
}
