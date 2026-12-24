#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif
#ifndef TargetRid
  #define TargetRid "win-x64"
#endif
#ifndef PublishDir
  #define PublishDir "..\publish"
#endif
#ifndef OutputDir
  #define OutputDir "..\installer-output"
#endif

#if TargetRid == "win-arm64"
  #define InstallArch "arm64"
#elif TargetRid == "win-x64"
  #define InstallArch "x64compatible"
#else
  #error Unsupported TargetRid
#endif

[Setup]
AppId={{F59B9BBF-82F5-439A-A719-383E6C9E68AA}
AppName=Leafmark Desktop
AppVersion={#AppVersion}
AppPublisher=Leafmark
AppPublisherURL=https://github.com/ryuXmetsu/Leafmark-Desktop
DefaultDirName={localappdata}\Programs\Leafmark Desktop
DefaultGroupName=Leafmark Desktop
PrivilegesRequired=lowest
ArchitecturesAllowed={#InstallArch}
ArchitecturesInstallIn64BitMode={#InstallArch}
OutputDir={#OutputDir}
OutputBaseFilename=leafmark-desktop-{#AppVersion}-{#TargetRid}-setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
SetupIconFile=..\assets\leafmark.ico
UninstallDisplayIcon={app}\LeafmarkDesktop.exe
CloseApplications=yes

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked

[Files]
Source: "..\assets\leafmark.ico"; DestDir: "{app}\icons"; DestName: "leafmark-109.ico"; Flags: ignoreversion
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Leafmark Desktop"; Filename: "{app}\LeafmarkDesktop.exe"; IconFilename: "{app}\icons\leafmark-109.ico"; IconIndex: 0
Name: "{group}\Uninstall Leafmark Desktop"; Filename: "{uninstallexe}"
Name: "{autodesktop}\Leafmark Desktop"; Filename: "{app}\LeafmarkDesktop.exe"; IconFilename: "{app}\icons\leafmark-109.ico"; IconIndex: 0; Check: ShouldCreateDesktopShortcut

[Run]
Filename: "{app}\LeafmarkDesktop.exe"; Description: "Launch Leafmark Desktop"; Flags: nowait postinstall skipifsilent


[Code]
procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
begin
  if (CurStep = ssDone) and (ExpandConstant('{param:RESTARTLEAFMARK|0}') = '1') then
  begin
    if not ExecAsOriginalUser(ExpandConstant('{app}\LeafmarkDesktop.exe'), '',
      ExpandConstant('{app}'), SW_SHOWNORMAL, ewNoWait, ResultCode) then
      Log('Could not relaunch Leafmark Desktop. Error: ' + IntToStr(ResultCode));
  end;
end;
function ShouldCreateDesktopShortcut: Boolean;
begin
  Result := WizardIsTaskSelected('desktopicon') or
    FileExists(ExpandConstant('{autodesktop}\Leafmark Desktop.lnk'));
end;