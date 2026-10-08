using SpotifyAutoMute;

using var singleInstanceMutex = new Mutex(true, "SpotifyAutoMute.SingleInstance", out bool isFirstInstance);
if (!isFirstInstance)
    return;

ApplicationConfiguration.Initialize();

var trayApp = new TrayApp();
Application.Run(trayApp);
