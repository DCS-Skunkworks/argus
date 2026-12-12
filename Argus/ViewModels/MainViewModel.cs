using Argus.Options;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Argus.ViewModels;

public partial class MainViewModel(IOptions options) : ViewModelBase
{
    [ObservableProperty]
    public partial string Greeting { get; set; } = options.ApplicationOptions.Bios.DcsPath;
}
