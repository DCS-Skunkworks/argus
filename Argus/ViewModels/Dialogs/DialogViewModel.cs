using System;
using RentADeveloper.ResXLocalization;

namespace Argus.ViewModels.Dialogs;

public abstract class DialogViewModel(ResourceKey title) : ViewModelBase
{
    public event Action<bool>? CloseRequested;

    public ResourceKey Title { get; } = title;

    protected void Close(bool result)
    {
        CloseRequested?.Invoke(result);
    }
}
