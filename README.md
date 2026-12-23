# Kito

A lightweight Windows desktop pet: a white pixel art cat who lives on your screen. Requirements and plan are in [AGENTS.md](AGENTS.md).

## Requirements

- Windows 10 22H2 or Windows 11, x64
- .NET 10 SDK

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
