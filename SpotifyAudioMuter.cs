using System.Diagnostics;
using NAudio.CoreAudioApi;

namespace SpotifyAutoMute;

/// <summary>Mutes and unmutes Spotify's audio sessions without touching other applications.</summary>
public sealed class SpotifyAudioMuter
{
    private const string SpotifyProcessName = "Spotify";

    public void MuteSpotify()
    {
        SetSpotifyMute(true);
    }

    public void UnmuteSpotify()
    {
        SetSpotifyMute(false);
    }

    private static void SetSpotifyMute(bool mute)
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            var sessions = device.AudioSessionManager.Sessions;

            for (int i = 0; i < sessions.Count; i++)
            {
                var session = sessions[i];
                if (IsSpotifyProcess(session.GetProcessID))
                    session.SimpleAudioVolume.Mute = mute;
            }
        }
        catch (Exception exception)
        {
            Log.Error($"Could not {(mute ? "mute" : "unmute")} Spotify", exception);
        }
    }

    private static bool IsSpotifyProcess(uint processId)
    {
        try
        {
            using var process = Process.GetProcessById((int)processId);
            return process.ProcessName.Equals(SpotifyProcessName, StringComparison.OrdinalIgnoreCase);
        }
        catch (ArgumentException)
        {
            return false; // The process exited between listing the sessions and checking it.
        }
    }
}
