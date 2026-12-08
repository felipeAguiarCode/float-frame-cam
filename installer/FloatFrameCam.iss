#define AppTitle "Float Frame Cam"
#ifndef PortableDir
  #error "Compile com scripts/publish.ps1 ou forneça /DPortableDir."
#endif
#ifndef AppVersion
  #error "Compile com scripts/publish.ps1 ou forneça /DAppVersion."
#endif

[Setup]
AppId={{42DF44AA-CEAE-40C9-967C-0A44B45EA83F}
AppName={#AppTitle}
AppVersion={#AppVersion}
VersionInfoVersion={#AppVersion}
AppPublisher=Float Frame Cam
DefaultDirName={localappdata}\Programs\FloatFrameCam
DefaultGroupName={#AppTitle}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0.22621
OutputDir=..\dist
OutputBaseFilename=FloatFrameCam-Setup
SetupIconFile=..\src\FloatFrameCam.App\Resources\app.ico
UninstallDisplayIcon={app}\FloatFrameCam.exe
WizardStyle=modern
Compression=lzma2
SolidCompression=yes
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "desktopicon"; Description: "Criar atalho na área de trabalho"; Flags: unchecked

[Files]
Source: "{#PortableDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{userprograms}\{#AppTitle}"; Filename: "{app}\FloatFrameCam.exe"
Name: "{userdesktop}\{#AppTitle}"; Filename: "{app}\FloatFrameCam.exe"; Tasks: desktopicon
