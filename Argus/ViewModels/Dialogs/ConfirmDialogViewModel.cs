using CommunityToolkit.Mvvm.Input;
using RentADeveloper.ResXLocalization;

namespace Argus.ViewModels.Dialogs;

public partial class ConfirmDialogViewModel(
    ResourceKey title,
    ResourceKey text,
    ResourceKey actionLabel,
    bool isDanger = false
) : DialogViewModel(title)
{
    public ResourceKey Text { get; } = text;

    public ResourceKey ActionLabel { get; } = actionLabel;

    public bool IsDanger { get; } = isDanger;

    [RelayCommand]
    private void Confirm()
    {
        Close(true);
    }

    [RelayCommand]
    private void Cancel()
    {
        Close(false);
    }
}
