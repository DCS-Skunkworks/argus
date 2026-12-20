using CommunityToolkit.Mvvm.ComponentModel;

namespace Argus.ViewModels;

public partial class ReadyViewModel : ViewModelBase
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Text))]
    public partial string Name { get; set; } = "";

    [ObservableProperty]
    public partial string DcsBiosPath { get; set; } = "";

    public string Text => $"{Name} is installed. Start DCS and your panels and apps will connect.";

    public void Show(string name, string dcsBiosPath)
    {
        Name = name;
        DcsBiosPath = dcsBiosPath;
    }
}
