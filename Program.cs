using SpotifyAutoMute;

if (args.Contains(WorkerSupervisor.WorkerArgument))
{
    ApplicationConfiguration.Initialize();
    var trayApp = new TrayApp();
    Application.Run(trayApp);
    return;
}

using var singleInstanceMutex = new Mutex(true, "SpotifyAutoMute.SingleInstance", out bool isFirstInstance);
if (!isFirstInstance)
    return;

var supervisor = new WorkerSupervisor();
supervisor.Run();
