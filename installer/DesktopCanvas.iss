#define MyAppName "Desktop Canvas"
#define MyAppVersion "1.0.1"
#define MyAppPublisher "Desktop Canvas"
#define MyAppExeName "DesktopCanvas.App.exe"
#define PublishDir "..\src\DesktopCanvas.App\bin\Release\net9.0-windows\win-x64\publish"

[Setup]
AppId={{E9AB3B04-6E84-44C8-8C21-7B047E3DEB0B}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={localappdata}\Programs\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=..\output\installer
OutputBaseFilename=DesktopCanvasSetup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
SetupIconFile=..\src\DesktopCanvas.App\Assets\Icons\app-icon.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
AppMutex=Global\DesktopCanvas.App.SingleInstance
CloseApplications=yes
RestartApplications=no

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Uninstall {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch {#MyAppName}"; Flags: nowait postinstall skipifsilent
