using System.Threading.Tasks;
using Argus.Options;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Argus.ViewModels;

public partial class SetupViewModel(IWritableOptions options, FindDcsViewModel findDcs)
    : ViewModelBase
{
    public FindDcsViewModel FindDcs { get; } = findDcs;

    public bool CanCancel =>
        options.ApplicationOptions.CompletedSetupVersion >= ApplicationOptions.CurrentSetupVersion;

    public bool IsFindDcs => Step == SetupStep.FindDcs;

    [ObservableProperty]
    public partial bool IsOpen { get; set; } =
        options.ApplicationOptions.CompletedSetupVersion < ApplicationOptions.CurrentSetupVersion;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFindDcs))]
    public partial SetupStep Step { get; set; }

    [RelayCommand]
    private void Open()
    {
        Step = SetupStep.Welcome;
        IsOpen = true;
    }

    [RelayCommand]
    private async Task GetStarted()
    {
        await FindDcs.Load();
        Step = SetupStep.FindDcs;
    }

    [RelayCommand]
    private void Back()
    {
        Step = SetupStep.Welcome;
    }

    [RelayCommand]
    private async Task Continue()
    {
        if (FindDcs.Selected is not { } folder)
        {
            return;
        }

        await options.Save(o => o.Bios.DcsPath = folder.Path);
        IsOpen = false;
    }

    [RelayCommand]
    private void Cancel()
    {
        IsOpen = false;
    }
}

public enum SetupStep
{
    Welcome,
    FindDcs,
}
