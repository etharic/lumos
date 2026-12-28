#define MyAppName "Lumos"
#define MyAppVersion "1.0.1"
#define MyAppPublisher "Etharic"
#define MyAppExeName "Lumos.exe"

[Setup]
AppId={{D90A8D79-1A70-4D94-9F33-5F1B8E41B10C}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription=Lumos Setup
VersionInfoProductName={#MyAppName}
VersionInfoVersion={#MyAppVersion}
DefaultDirName={localappdata}\Programs\Lumos
DefaultGroupName=Lumos
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=..\artifacts\installer
OutputBaseFilename=Lumos-Setup-{#MyAppVersion}-win-x64
SetupIconFile=..\RedFilter\Assets\Lumos.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
CloseApplications=no
RestartApplications=no
ChangesAssociations=no

[Tasks]
Name: "startup"; Description: "Start Lumos with Windows"; GroupDescription: "Startup:"; Flags: checkedonce

[Files]
Source: "..\artifacts\publish\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Lumos"; Filename: "{app}\{#MyAppExeName}"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "Lumos"; ValueData: """{app}\{#MyAppExeName}"" --startup"; Tasks: startup; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "RedFilter"; Flags: deletevalue

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch Lumos"; Flags: nowait postinstall skipifsilent

[Code]
function IsLumosRunning(): Boolean;
var
  ResultCode: Integer;
begin
  Result := Exec(ExpandConstant('{cmd}'), '/C tasklist /FI "IMAGENAME eq Lumos.exe" /NH | find /I "Lumos.exe" >nul', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) and (ResultCode = 0);
end;

function InitializeSetup(): Boolean;
begin
  if IsLumosRunning() then
  begin
    MsgBox('Lumos is currently running. Exit Lumos from its system tray menu, then run this installer again. This protects display-state restoration during install or update.', mbInformation, MB_OK);
    Result := False;
  end
  else
    Result := True;
end;
