using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input.Platform;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;

namespace Argus.Styles;

public partial class AppCodeBlock : TemplatedControl
{
    private static readonly TimeSpan CopiedDuration = TimeSpan.FromSeconds(2);

    private IDisposable? _copiedReset;

    [GeneratedStyledProperty]
    public partial string? FileName { get; set; }

    [GeneratedStyledProperty]
    public partial string? Code { get; set; }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task Copy()
    {
        if (TopLevel.GetTopLevel(this)?.Clipboard is not { } clipboard)
        {
            return;
        }

        try
        {
            await clipboard.SetTextAsync(Code);
        }
        catch (COMException)
        {
            return;
        }

        _copiedReset?.Dispose();
        PseudoClasses.Set(":copied", true);
        _copiedReset = DispatcherTimer.RunOnce(
            () => PseudoClasses.Set(":copied", false),
            CopiedDuration
        );
    }
}
