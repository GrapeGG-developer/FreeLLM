; FreeLLM Installer - Inno Setup Script
; Build with: iscc "FreeLLM-Installer.iss"

#define MyAppName "FreeLLM"
#define MyAppVersion "1.0.0.0"
#define MyAppPublisher "FreeLLM"
#define MyAppURL "https://github.com/GrapeGG-developer/FreeLLM"
#define MyAppExeName "FreeLLM.exe"
#define MyAppIcon "..\Design\assets\Logo3.ico"

[Setup]
AppId={{A1B2C3D4-E5F6-7890-ABCD-EF1234567890}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
AllowNoIcons=yes
OutputDir=.
OutputBaseFilename=FreeLLM-{#MyAppVersion}-Setup
SetupIconFile={#MyAppIcon}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
CloseApplications=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "autostart"; Description: "Запускать FreeLLM вместе с Windows"; GroupDescription: "Дополнительные значки:"; Flags: unchecked

[Files]
; Single self-contained executable — all images and web assets are embedded.
Source: "..\bin\Release\net8.0-windows\win-x64\publish\FreeLLM.exe"; DestDir: "{app}"; Flags: ignoreversion
; NOTE: Don't use "Flags: ignoreversion" on any shared system files

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent
Filename: "{app}\{#MyAppExeName}"; Parameters: "--hidden"; Description: "Запустить FreeLLM в фоне"; Flags: nowait postinstall skipifsilent; Tasks: autostart

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "FreeLLM"; ValueData: """{app}\{#MyAppExeName}"" --hidden"; Flags: uninsdeletevalue; Tasks: autostart

[UninstallRun]
Filename: "taskkill"; Parameters: "/IM FreeLLM.exe /F"; Flags: runhidden; RunOnceId: "KillFreeLLM"

[UninstallDelete]
Type: filesandordirs; Name: "{app}"
Type: filesandordirs; Name: "{autodesktop}\{#MyAppName}.lnk"

[Code]
function ShouldSkipPage(PageID: Integer): Boolean;
begin
  if PageID = wpSelectDir then
    Result := True  // Skip directory selection for simplicity
  else
    Result := False;
end;
