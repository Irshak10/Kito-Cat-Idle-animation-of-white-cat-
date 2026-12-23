# Builds artifacts\KitoSetup.exe. Needs the .NET 10 SDK and Inno Setup 6.
$ErrorActionPreference = 'Stop'

$root = Split-Path $PSScriptRoot -Parent
$publish = Join-Path $root 'artifacts\publish'
$setup = Join-Path $root 'artifacts\KitoSetup.exe'
$sizeLimit = 100MB

$compiler = @(
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $compiler) {
    throw 'Inno Setup 6 was not found.'
}

# Start from an empty folder, so files from earlier builds cannot end up in the installer.
if (Test-Path -LiteralPath $publish) {
    Remove-Item -LiteralPath $publish -Recurse
}

dotnet publish (Join-Path $root 'src\Kito.App\Kito.App.csproj') -c Release -r win-x64 --self-contained -o $publish --nologo
if ($LASTEXITCODE -ne 0) {
    throw 'Publishing Kito failed.'
}

& $compiler /Qp (Join-Path $PSScriptRoot 'Kito.iss')
if ($LASTEXITCODE -ne 0) {
    throw 'Building the installer failed.'
}

$size = (Get-Item -LiteralPath $setup).Length
'{0}: {1:N1} MB' -f $setup, ($size / 1MB)
if ($size -gt $sizeLimit) {
    throw "The installer is larger than $($sizeLimit / 1MB) MB."
}
