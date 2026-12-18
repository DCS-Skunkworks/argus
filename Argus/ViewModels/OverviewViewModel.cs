using Argus.Options;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Argus.ViewModels;

public partial class OverviewViewModel(IOptions options) : ViewModelBase
{
    [ObservableProperty]
    public partial string Greeting { get; set; } = options.ApplicationOptions.Bios.DcsPath;
}
