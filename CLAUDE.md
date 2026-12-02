# Spotify AutoMute

Windows tray app (C#, .NET 10, WinForms) that mutes only Spotify's audio while a Spotify ad plays. Toni uses the free tier of the desktop app on Windows 10.

## How we work here
- Overrides the global review workflow: this project needs no review from Toni. Claude owns the code, the tests and the docs, and commits to `main` itself. Still one commit per concern, nothing left staged.
- Toni still decides what the app should do. Ask when the intent is unclear.
- Public on GitHub: https://github.com/Cobo3/SpotifyAutoMute (MIT). Push `main` after committing. Everything committed is world-readable: no personal data, paths or machine names in code, docs or commit messages. The repo-local `user.email` is Toni's GitHub noreply address so his real email never lands in commits; keep it that way.
- `README.md` is for strangers using the app; keep it in step when behaviour or requirements change.
- Windows PowerShell 5.1: pass multi-line commit messages with `git commit -m @'...'@`. `-F -` with a here-string does not work.

## Ad detection (observed on Toni's machine, Oct 2026)
Source: the Windows media session (`GlobalSystemMediaTransportControlsSessionManager`), event-driven. An ad is `!Controls.IsNextEnabled && AlbumTitle is empty`, implemented in `SpotifyAdWatcher.IsAdAsync`.
- Ads: skip disabled, album empty, about 30 s each. Window title and artist are the advertiser's text (Spanish, no "Advertisement"), so matching text or artists cannot work.
- Songs: skip enabled, album filled.
- After the free skip limit, songs also have skip disabled, which is why the album check exists.
- The window title can change before the media session does; `IsNextEnabled` flipping to true is the reliable cue to unmute.
- If Spotify changes what it reports, `IsAdAsync` is the only place to adapt.

## Running and testing
- Kando launches Spotify and the Release exe: `start "" "<spotify>" & start "" "<repo>\bin\Release\net10.0-windows10.0.19041.0\SpotifyAutoMute.exe"`. Moving the repo breaks that path.
- Two processes run: a supervisor (no arguments, owns the single-instance mutex) and the tray app it launches with `--worker` (`WorkerSupervisor`). Killing only the worker makes the supervisor restart it; to stop everything use tray Exit, or kill the supervisor first and then the worker. Five worker deaths within a minute make the supervisor give up with a message box.
- The exe is locked while the app runs. Stop both processes before `dotnet build -c Release`. Do not leave the app stopped afterwards: relaunch the Release exe.
- Errors the code catches go to `SpotifyAutoMute.log` next to the exe. Crashes the runtime kills the process for, such as exceptions on the finalizer thread, only show up in the Windows Event Log (Application, `.NET Runtime` id 1026 and `Application Error` id 1000).
- Ads cannot be triggered on demand, so detection changes are verified by logging real ads while Toni listens.
- A crash during an ad leaves Spotify muted: the mute lives on Spotify's audio session.
- `tools/make-icon.ps1` regenerates `icon.ico`.

## Releasing
- Bump `<Version>` in the csproj, commit, then publish a self-contained single-file exe (outside the repo):
  `dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none "-p:PathMap=$(MSBuildProjectDirectory)=." -o <out>`
- `DebugType=none` and `PathMap` keep Toni's local paths (his Windows username) out of the exe; a default publish embeds them. Verify on an uncompressed publish with `grep -a -c "Users.Cobo"`.
- Smoke test the published exe: supervisor plus `--worker` start, killing the worker relaunches it. Toni's own copy must be stopped first (single-instance mutex) and relaunched afterwards.
- Zip the exe as `SpotifyAutoMute.zip` and `gh release create vX.Y.Z` with it. The README links to `releases/latest`.
- Unsigned, so SmartScreen warns; the README tells users how to get past it.

## Known issues and plan
- Done: `IsAdAsync` returned a null dereference about once a day (Windows gives no playback info or media properties); null now means "unknown" and the state is kept.
- Open: the process crashed once (2026-10-19) with `AccessViolationException` in `WinRT.IObjectReference.Finalize`. Cause unknown; guess is how the session events are subscribed and unsubscribed. A crash dump is in `C:\ProgramData\Microsoft\Windows\WER\ReportArchive`.
- Done: `WorkerSupervisor` relaunches the worker after a crash and unmutes Spotify. Tested by killing the worker, by the crash-loop guard, and by tray Exit (Toni confirmed both processes end); not tested: a real crash during an ad.
- Later: investigate the crash root cause.
