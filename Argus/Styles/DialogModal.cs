using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;

namespace Argus.Styles;

public partial class DialogModal : ContentControl
{
    private IInputElement? _previousFocus;

    [GeneratedStyledProperty]
    public partial string? Title { get; set; }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != IsVisibleProperty)
        {
            return;
        }

        if (IsVisible)
        {
            _previousFocus ??= TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
            Dispatcher.UIThread.Post(
                () => FocusManager.FindFirstFocusableElement(this)?.Focus(),
                DispatcherPriority.Loaded
            );
        }
        else
        {
            Dispatcher.UIThread.Post(RestoreFocus, DispatcherPriority.Loaded);
        }
    }

    private void RestoreFocus()
    {
        if (IsVisible)
        {
            return;
        }

        _previousFocus?.Focus();
        _previousFocus = null;
    }
}
