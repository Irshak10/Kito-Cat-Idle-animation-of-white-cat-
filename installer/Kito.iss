; Builds KitoSetup.exe. Run installer\build.ps1 instead of compiling this file directly.

#define PublishFolder "..\artifacts\publish"
; 1.0.0.0 becomes 1.0.0. The version is set in Kito.App.csproj.
#define AppVersion RemoveFileExt(GetVersionNumbersString(PublishFolder + "\Kito.exe"))

[Setup]
AppId={{7C0B5B0E-3B1F-4E0C-9B57-5B0D6E1F2A94}
AppName=Kito
AppVersion={#AppVersion}
AppPublisher=Irshak10
AppPublisherURL=https://github.com/Irshak10/Kito-Cat
VersionInfoVersion={#AppVersion}
DefaultDirName={autopf}\Kito
DisableProgramGroupPage=yes
DisableDirPage=yes
; Installs for the current user only, so no administrator rights are needed.
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19045
; The same name as in App.xaml.cs: setup asks the user to close Kito first if she is running.
AppMutex=Local\Kito.SingleInstance
SetupIconFile=..\src\Kito.App\Kito.ico
UninstallDisplayIcon={app}\Kito.exe
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes
OutputDir=..\artifacts
OutputBaseFilename=KitoSetup

[Files]
Source: "{#PublishFolder}\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{autoprograms}\Kito"; Filename: "{app}\Kito.exe"

[Registry]
; Kito writes this value herself when "Start with Windows" is switched on.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "Kito"; Flags: dontcreatekey uninsdeletevalue

[Run]
Filename: "{app}\Kito.exe"; Description: "Start Kito now"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: files; Name: "{localappdata}\Kito\settings.json"
Type: files; Name: "{localappdata}\Kito\settings.json.new"
Type: dirifempty; Name: "{localappdata}\Kito"
