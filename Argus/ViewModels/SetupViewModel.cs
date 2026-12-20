using Argus.Options;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Argus.ViewModels;

public partial class SetupViewModel(IOptions options) : ViewModelBase
{
    [ObservableProperty]
    public partial bool IsOpen { get; set; } =
        options.ApplicationOptions.CompletedSetupVersion < ApplicationOptions.CurrentSetupVersion;

    [RelayCommand]
    private void Open()
    {
        IsOpen = true;
    }

    [RelayCommand]
    private void GetStarted()
    {
        IsOpen = false;
    }
}
