using System;
using Avalonia;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using SvgControl = Avalonia.Svg.Skia.Svg;

namespace Argus.Styles;

public partial class AppIcon : SvgControl
{
    public AppIcon(IServiceProvider serviceProvider)
        : base(serviceProvider) { }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == TextElement.ForegroundProperty)
        {
            CurrentColor = (change.NewValue as ISolidColorBrush)?.Color;
        }
    }
}
