using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Argus.Views.Dialogs;

public partial class DialogWindow : Window
{
    public DialogWindow()
    {
        InitializeComponent();
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        Avalonia.Input.FocusManager.FindFirstFocusableElement(this)?.Focus();
    }
}
