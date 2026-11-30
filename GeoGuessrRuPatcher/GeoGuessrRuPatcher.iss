; GeoGuessr Duels RU Patcher - Inno Setup 6
; Run build-installer.ps1 from this project directory before compiling.

#define AppName "GeoGuessr Duels — русификатор"
#define AppVersion "1.0.2"
#define AppPublisher "fluttY"
#define InstallDirName "GeoGuessrRuPatcher"
#define AppExeName "GeoGuessrRuPatcher.exe"
#define PublishDir "bin\Release\net8.0-windows\publish"

[Setup]
AppId=GeoGuessr RuPatcher
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={autopf}\{#InstallDirName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\{#AppExeName}
SetupIconFile=app.ico
OutputDir=Output
OutputBaseFilename={#InstallDirName}_Setup_{#AppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
Uninstallable=yes
CloseApplications=yes
RestartApplications=no

[Tasks]
Name: "desktopicon"; Description: "Создать ярлык на рабочем столе"; GroupDescription: "Дополнительные ярлыки:"; Flags: unchecked

[Files]
; Устанавливаем весь publish-каталог, а не один EXE. Это поддерживает как
; framework-dependent, так и self-contained публикацию.
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExeName}"; WorkingDir: "{app}"; Description: "Запустить {#AppName}"; Flags: nowait postinstall skipifsilent runascurrentuser
