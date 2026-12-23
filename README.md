# Kito

A lightweight Windows desktop pet: a white pixel art cat who lives on your screen. Requirements and plan are in [AGENTS.md](AGENTS.md).

She walks along the taskbar, follows your cursor, taps along while you type, sleeps at night and rolls on the sand. Right-click her or her tray icon to feed her, play with her or change the settings.

## Install

Run `KitoSetup.exe`. It needs Windows 10 22H2 or Windows 11 (x64), no administrator rights and no other downloads.

The installer is not code-signed, so Windows may show "Windows protected your PC". If you got the file from someone you trust, choose **More info**, then **Run anyway**.

To remove Kito, choose Exit in her menu, then uninstall her in Windows Settings under Apps. This also deletes her saved settings.

## Privacy

Kito works offline and sends nothing anywhere. To react to typing, she only counts that a key was used; the app never asks Windows which one.

## Development requirements

- .NET 10 SDK
- Inno Setup 6, only for building the installer
- Node.js, only for changing the artwork (`node tools/draw-sprites.js`)

## Build, test and run

```powershell
dotnet build -c Release
dotnet test tests/Kito.Core.Tests
dotnet run --project src/Kito.App -c Release
```

## Performance tests

These start the real app in several situations at once and fail if a limit in AGENTS.md is exceeded. Several copies of Kito appear on the taskbar for about 1.5 minutes.

```powershell
dotnet test tests/Kito.Performance -c Release --logger "console;verbosity=detailed"
```

The memory test takes over an hour and runs only on request:

```powershell
$env:KITO_LONG_RUN = 1; dotnet test tests/Kito.Performance -c Release --filter LongRunTests; $env:KITO_LONG_RUN = $null
```

## Build the installer

```powershell
.\installer\build.ps1
```

The result is `artifacts\KitoSetup.exe`. To run the performance tests on the packaged app instead of the normal build, add `-p:KitoExe="<full path to Kito.exe>"` to the test command. Set the version in `src/Kito.App/Kito.App.csproj`.
