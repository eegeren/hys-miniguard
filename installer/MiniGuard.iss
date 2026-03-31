#define MyAppName "MiniGuard"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "MiniGuard"
#define MyAppExeName "MiniGuard.exe"
#define MySourceDir "..\artifacts\publish\MiniGuard"

[Setup]
AppId={{7C4E3835-7F0C-4C5F-BEAA-44A793688AB1}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\MiniGuard
DefaultGroupName=MiniGuard
DisableProgramGroupPage=yes
OutputDir=..\artifacts\installer
OutputBaseFilename=MiniGuard-Setup
Compression=lzma
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesInstallIn64BitMode=x64
UninstallDisplayIcon={app}\{#MyAppExeName}

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "desktopicon"; Description: "Masaustu kisayolu olustur"; GroupDescription: "Ek secenekler:"

[Files]
Source: "{#MySourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\MiniGuard"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\MiniGuard"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "MiniGuard'i baslat"; Flags: nowait postinstall skipifsilent







