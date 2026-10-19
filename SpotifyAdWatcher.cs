using Windows.Media.Control;

namespace SpotifyAutoMute;

/// <summary>
/// Watches Spotify's Windows media session and reports whether an ad is playing.
/// Must be created and started on the UI thread; events are raised on it.
/// </summary>
public sealed class SpotifyAdWatcher : IDisposable
{
    public event Action<bool>? AdStateChanged;

    public bool IsAdPlaying { get; private set; }

    private readonly SynchronizationContext uiContext = SynchronizationContext.Current
        ?? throw new InvalidOperationException("SpotifyAdWatcher must be created on a thread with a SynchronizationContext.");

    private GlobalSystemMediaTransportControlsSessionManager? manager;
    private GlobalSystemMediaTransportControlsSession? subscribedSession;

    public async void Start()
    {
        try
        {
            manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            manager.SessionsChanged += OnSessionsChanged;
            await RefreshAsync();
        }
        catch (Exception exception)
        {
            Log.Error("Could not start the Spotify watcher", exception);
        }
    }

    private void OnSessionsChanged(GlobalSystemMediaTransportControlsSessionManager sender, SessionsChangedEventArgs args)
    {
        uiContext.Post(async _ => await RefreshAsync(), null);
    }

    private void OnSessionStateChanged(GlobalSystemMediaTransportControlsSession sender, object args)
    {
        uiContext.Post(async _ => await RefreshAsync(), null);
    }

    private async Task RefreshAsync()
    {
        try
        {
            var spotifySession = FindSpotifySession();
            SubscribeTo(spotifySession);
            if (spotifySession == null)
            {
                SetAdPlaying(false);
                return;
            }

            bool? isAdPlaying = await IsAdAsync(spotifySession);
            if (isAdPlaying.HasValue)
                SetAdPlaying(isAdPlaying.Value);
        }
        catch (Exception exception)
        {
            Log.Error("Could not read the Spotify session", exception);
        }
    }

    private GlobalSystemMediaTransportControlsSession? FindSpotifySession()
    {
        return manager?.GetSessions()
            .FirstOrDefault(session => session.SourceAppUserModelId.Contains("Spotify", StringComparison.OrdinalIgnoreCase));
    }

    private void SubscribeTo(GlobalSystemMediaTransportControlsSession? session)
    {
        if (session == subscribedSession)
            return;

        if (subscribedSession != null)
        {
            subscribedSession.MediaPropertiesChanged -= OnSessionStateChanged;
            subscribedSession.PlaybackInfoChanged -= OnSessionStateChanged;
        }

        subscribedSession = session;

        if (session != null)
        {
            session.MediaPropertiesChanged += OnSessionStateChanged;
            session.PlaybackInfoChanged += OnSessionStateChanged;
        }
    }

    /// <summary>
    /// Observed on the free tier: ads have skip disabled and no album, songs have both.
    /// Checking the album as well avoids muting a song once the free skip limit disables skipping.
    /// Returns null when Windows gives no playback info or media properties (it does, per the error log):
    /// the state is unknown and the caller keeps the last known one.
    /// </summary>
    private static async Task<bool?> IsAdAsync(GlobalSystemMediaTransportControlsSession session)
    {
        var playbackInfo = session.GetPlaybackInfo();
        var mediaProperties = await session.TryGetMediaPropertiesAsync();
        if (playbackInfo == null || mediaProperties == null)
            return null;

        return !playbackInfo.Controls.IsNextEnabled && string.IsNullOrEmpty(mediaProperties.AlbumTitle);
    }

    private void SetAdPlaying(bool isAdPlaying)
    {
        if (isAdPlaying == IsAdPlaying)
            return;

        IsAdPlaying = isAdPlaying;
        AdStateChanged?.Invoke(isAdPlaying);
    }

    public void Dispose()
    {
        SubscribeTo(null);
        if (manager != null)
            manager.SessionsChanged -= OnSessionsChanged;
    }
}
