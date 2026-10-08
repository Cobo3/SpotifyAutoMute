namespace SpotifyAutoMute;

public sealed class TrayApp : ApplicationContext
{
    private readonly NotifyIcon notifyIcon;
    private readonly ToolStripMenuItem statusItem;
    private readonly ToolStripMenuItem enabledItem;
    private readonly SpotifyAudioMuter muter = new();
    private readonly SpotifyAdWatcher watcher;

    public TrayApp()
    {
        statusItem = new ToolStripMenuItem("Starting...") { Enabled = false };
        enabledItem = new ToolStripMenuItem("Mute ads") { Checked = true, CheckOnClick = true };
        enabledItem.CheckedChanged += OnEnabledChanged;
        var exitItem = new ToolStripMenuItem("Exit");
        exitItem.Click += OnExitClicked;

        var menu = new ContextMenuStrip();
        menu.Items.Add(statusItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(enabledItem);
        menu.Items.Add(exitItem);

        notifyIcon = new NotifyIcon
        {
            Icon = LoadIcon(),
            Text = "Spotify AutoMute",
            ContextMenuStrip = menu,
            Visible = true,
        };

        // Created after the menu: creating a WinForms control installs the UI SynchronizationContext the watcher captures.
        watcher = new SpotifyAdWatcher();
        watcher.AdStateChanged += OnAdStateChanged;
        watcher.Start();
    }

    private static Icon LoadIcon()
    {
        using var stream = typeof(TrayApp).Assembly.GetManifestResourceStream("icon.ico")
            ?? throw new InvalidOperationException("The embedded icon.ico resource is missing.");
        return new Icon(stream, SystemInformation.SmallIconSize);
    }

    private void OnAdStateChanged(bool isAdPlaying)
    {
        statusItem.Text = isAdPlaying ? "Ad playing: Spotify muted" : "Spotify: no ad";
        ApplyMute(isAdPlaying && enabledItem.Checked);
    }

    private void OnEnabledChanged(object? sender, EventArgs e)
    {
        ApplyMute(watcher.IsAdPlaying && enabledItem.Checked);
    }

    private void ApplyMute(bool shouldMute)
    {
        if (shouldMute)
            muter.MuteSpotify();
        else
            muter.UnmuteSpotify();
    }

    private void OnExitClicked(object? sender, EventArgs e)
    {
        ExitThread();
    }

    protected override void ExitThreadCore()
    {
        muter.UnmuteSpotify();
        watcher.Dispose();
        notifyIcon.Visible = false;
        notifyIcon.Dispose();
        base.ExitThreadCore();
    }
}
