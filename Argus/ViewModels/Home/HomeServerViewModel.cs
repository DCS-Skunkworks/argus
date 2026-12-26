using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Argus.Localization;
using Argus.Options;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RentADeveloper.ResXLocalization;
using Services.Bios.Client;
using Services.Bios.Installer;

namespace Argus.ViewModels.Home;

public partial class HomeServerViewModel(
    IOptions options,
    IBiosConfigService configService,
    IBiosClientFactoryService clientFactory
) : ViewModelBase
{
    public bool IsNotInstalled => State == ServerState.NotInstalled;

    public bool IsChecking => State == ServerState.Checking;

    public bool IsRunning => State == ServerState.Running;

    public bool IsNotRunning => State == ServerState.NotRunning;

    public bool IsFilesNotFound => State == ServerState.FilesNotFound;

    public bool IsConnectionFailed => State == ServerState.ConnectionFailed;

    public bool CanRetry => IsFilesNotFound || IsConnectionFailed;

    public ResourceKey? Text =>
        State switch
        {
            ServerState.NotInstalled => HomeKeys.Server_NotInstalled_Text,
            ServerState.Checking => null,
            ServerState.Running => HomeKeys.Server_Running_Text,
            ServerState.NotRunning => HomeKeys.Server_NotRunning_Text,
            ServerState.FilesNotFound => HomeKeys.Server_FilesNotFound_Text,
            ServerState.ConnectionFailed => HomeKeys.Server_ConnectionFailed_Text,
            _ => throw new ArgumentOutOfRangeException(nameof(State)),
        };

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(IsNotInstalled),
        nameof(IsChecking),
        nameof(IsRunning),
        nameof(IsNotRunning),
        nameof(IsFilesNotFound),
        nameof(IsConnectionFailed),
        nameof(CanRetry),
        nameof(Text)
    )]
    public partial ServerState State { get; set; } = ServerState.Checking;

    public int Port => options.ApplicationOptions.Bios.ListenerServers[0].ReceivePort;

    private (string? Path, BiosVersion? Version)? _connection;
    private IBiosClient? _client;

    public void Connect(BiosVersion? version)
    {
        var connection = (options.ApplicationOptions.Bios.DcsBiosConfigurationPath, version);
        if (connection == _connection && !CanRetry)
        {
            return;
        }

        _connection = connection;
        OpenCommand.Execute(null);
    }

    public Task Disconnect()
    {
        OpenCommand.Cancel();
        _connection = null;
        State = ServerState.NotInstalled;
        return CloseClient();
    }

    [RelayCommand]
    private async Task Open(CancellationToken cancellationToken)
    {
        await CloseClient();
        State = ServerState.Checking;
        var path = options.ApplicationOptions.Bios.DcsBiosConfigurationPath!;
        var configuration = await Task.Run(() => configService.ReloadConfiguration(path));
        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        if (configuration is not { Status: ReloadConfigurationStatus.Success, Data: { } data })
        {
            State = ServerState.FilesNotFound;
            return;
        }

        await StartClient(data);
    }

    private async Task StartClient(IBiosConfiguration configuration)
    {
        var server = options.ApplicationOptions.Bios.ListenerServers[0];
        try
        {
            _client = clientFactory
                .Create(
                    new Server(
                        Server.ServerType.Udp,
                        IPAddress.Parse(server.IpAddress),
                        (ushort)server.SendPort,
                        (ushort)server.ReceivePort
                    ),
                    configuration.Configurations
                )
                .Data!;
            _client.OnDcsBiosConnected += ShowRunning;
            _client.OnDcsBiosDisconnected += ShowNotRunning;
            State = ServerState.NotRunning;
            await _client.Start();
        }
        catch (SocketException)
        {
            await CloseClient();
            State = ServerState.ConnectionFailed;
        }
    }

    private async Task CloseClient()
    {
        if (_client is not { } client)
        {
            return;
        }

        _client = null;
        client.OnDcsBiosConnected -= ShowRunning;
        client.OnDcsBiosDisconnected -= ShowNotRunning;
        await client.Stop();
    }

    private void ShowRunning(object? sender, EventArgs e)
    {
        State = ServerState.Running;
    }

    private void ShowNotRunning(object? sender, EventArgs e)
    {
        State = ServerState.NotRunning;
    }
}

public enum ServerState
{
    NotInstalled,
    Checking,
    Running,
    NotRunning,
    FilesNotFound,
    ConnectionFailed,
}
