# Kito

A lightweight Windows desktop pet: a white pixel art cat who lives on your screen. Requirements and plan are in [AGENTS.md](AGENTS.md).

## Requirements

- Windows 10 22H2 or Windows 11, x64
- .NET 10 SDK

## Build, test and run

```powershell
dotnet build -c Release
dotnet test -c Release
dotnet run --project src/Kito.App
```
