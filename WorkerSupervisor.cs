using System.Diagnostics;

namespace SpotifyAutoMute;

/// <summary>
/// Runs the tray app as a child process and relaunches it if it dies, because the runtime can kill it
/// with exceptions no try/catch can intercept (see CLAUDE.md). Exits when the worker exits normally.
/// </summary>
public sealed class WorkerSupervisor
{
    public const string WorkerArgument = "--worker";

    private const int MaxCrashesInWindow = 5;
    private static readonly TimeSpan CrashWindow = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan RestartDelay = TimeSpan.FromSeconds(1);

    private readonly SpotifyAudioMuter muter = new();
    private readonly Queue<DateTime> recentCrashTimes = new();

    public void Run()
    {
        while (true)
        {
            int exitCode = RunWorker();
            if (exitCode == 0)
                return;

            Log.Error($"The worker died with exit code {exitCode:X}; restarting it");

            // A worker that died during an ad leaves Spotify muted: the mute lives on Spotify's audio session.
            muter.UnmuteSpotify();

            if (IsCrashLooping())
            {
                Log.Error($"The worker died {MaxCrashesInWindow} times within {CrashWindow.TotalSeconds} seconds; giving up");
                MessageBox.Show("Spotify AutoMute keeps crashing and has stopped. See SpotifyAutoMute.log and the Windows Event Log.", "Spotify AutoMute");
                return;
            }

            Thread.Sleep(RestartDelay);
        }
    }

    private static int RunWorker()
    {
        var startInfo = new ProcessStartInfo(Environment.ProcessPath!);
        startInfo.ArgumentList.Add(WorkerArgument);

        using var worker = Process.Start(startInfo)!;
        worker.WaitForExit();
        return worker.ExitCode;
    }

    private bool IsCrashLooping()
    {
        var now = DateTime.UtcNow;
        recentCrashTimes.Enqueue(now);

        while (now - recentCrashTimes.Peek() > CrashWindow)
            recentCrashTimes.Dequeue();

        return recentCrashTimes.Count >= MaxCrashesInWindow;
    }
}
