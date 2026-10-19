namespace SpotifyAutoMute;

public static class Log
{
    private static readonly string FilePath = Path.Combine(AppContext.BaseDirectory, "SpotifyAutoMute.log");

    public static void Error(string message, Exception exception)
    {
        Error($"{message}: {exception}");
    }

    public static void Error(string message)
    {
        File.AppendAllText(FilePath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}{Environment.NewLine}");
    }
}
