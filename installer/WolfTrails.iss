; Wolf Trails Inno Setup script - per-user install
; Preserves %LocalAppData%\WolfTrails during uninstall and upgrade

#define MyAppName 'Wolf Trails'
#define MyAppVersion '1.2.7'
#define MyAppPublisher 'Wolf Trails'
#define MyAppExeName 'WolfTrails.exe'


[Setup]
AppId={{B7E4C9F2-5A31-4D8E-B2C7-9F1A6D3E8C04}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={localappdata}\{#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=output
OutputBaseFilename=WolfTrailsSetup-{#MyAppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Files]
Source: "..\Release\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch {#MyAppName}"; Flags: nowait postinstall skipifsilent

; NOTE: We intentionally do NOT add an UninstallDelete section for
; %LocalAppData%\WolfTrails so that learning progress is preserved
; during both upgrade and uninstall.
