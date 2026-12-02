# Spotify AutoMute

A small Windows tray app that mutes Spotify while an ad plays on the free tier, and unmutes it when the music comes back. Only Spotify is muted: other apps keep their sound.

## How it works

- It watches Spotify's Windows media session (the one behind the media keys and the volume flyout). An ad is a track with "next" disabled and no album; songs have an album.
- It mutes Spotify's own audio session through the Windows audio API, the same switch as Spotify's mute button in the Volume Mixer.
- A small supervisor process relaunches the app if it crashes, and unmutes Spotify so a crash during an ad never leaves it silent.

Tested on Windows 10 with the Spotify desktop app. It should work on Windows 11, which has the same APIs, but that is untested. If Spotify changes what it reports during ads, detection can break: `SpotifyAdWatcher.IsAdAsync` is the one place to adapt.

## Download

Get `SpotifyAutoMute.zip` from the [latest release](https://github.com/Cobo3/SpotifyAutoMute/releases/latest), unzip it anywhere and run `SpotifyAutoMute.exe`. It is a single self-contained exe for 64-bit Windows 10 (version 2004 or later) or 11: nothing to install, no .NET needed.

The exe isn't code-signed, so Windows SmartScreen may warn the first time: click **More info → Run anyway**.

## Use

The app sits in the tray. Right-click it to see whether an ad is playing, to turn muting off, or to exit. To start it with Windows, put a shortcut to the exe in `shell:startup`.

Errors are logged to `SpotifyAutoMute.log` next to the exe.

## Build from source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
dotnet build -c Release
.\bin\Release\net10.0-windows10.0.19041.0\SpotifyAutoMute.exe
```

## Notes

- Not affiliated with or endorsed by Spotify. It doesn't block or skip ads, it only silences them, and it doesn't touch Spotify's files or network traffic.
- Premium users have no ads, so they don't need it.

## License

[MIT](LICENSE)
