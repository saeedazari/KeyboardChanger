; Inno Setup script for KeyboardChanger.
;
; Build the payload first (see README "Publish" and docs/REMAINING-WORK.md phase 8):
;   dotnet publish src/KeyboardChanger.Desktop/KeyboardChanger.Desktop.csproj -c Release ^
;     -r win-x64 --self-contained true -p:PublishSingleFile=true ^
;     -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=false ^
;     -p:PublishReadyToRun=true -o artifacts/publish/win-x64
;
; Then compile with Inno Setup 6:
;   iscc installer\KeyboardChanger.iss
; Producing artifacts\installer\KeyboardChanger-Setup-1.0.0.exe
;
; The install is per-user (no UAC) because the application runs unhooked from services and
; elevation is never needed: the hook and SendInput work as the logged-on user.

#define MyAppName "KeyboardChanger"
; Keep in step with <Version> in src/KeyboardChanger.Desktop/KeyboardChanger.Desktop.csproj.
#define MyAppVersion "1.1.4"
#define MyAppPublisher "KeyboardChanger contributors"
#define MyAppExeName "KeyboardChanger.exe"
#define PublishDir "..\artifacts\publish\win-x64"

[Setup]
; A stable AppId makes upgrades replace the previous install instead of stacking a second one.
AppId={{6D2B7C1E-4A3F-4C8B-9E5D-2F7A1B3C4D5E}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
VersionInfoVersion={#MyAppVersion}
DefaultDirName={localappdata}\Programs\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\artifacts\installer
OutputBaseFilename=KeyboardChanger-Setup-{#MyAppVersion}
SetupIconFile=..\src\KeyboardChanger.Desktop\Assets\KeyboardChanger.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName} {#MyAppVersion}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
CloseApplicationsFilter={#MyAppExeName}
; The published build is a single self-contained executable; nothing else is installed.
DisableDirPage=auto

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\*.dll"; DestDir: "{app}"; Flags: ignoreversion skipifsourcedoesntexist
; Licensing and provenance of the shipped data, required by the dictionary and layout sources.
Source: "..\resources\dictionaries\LICENSES.md"; DestDir: "{app}\resources\dictionaries"; Flags: ignoreversion
Source: "..\resources\keyboard-layouts\SOURCE.md"; DestDir: "{app}\resources\keyboard-layouts"; Flags: ignoreversion
Source: "..\docs\REMAINING-WORK.md"; DestDir: "{app}\docs"; Flags: ignoreversion skipifsourcedoesntexist

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
; Start with Windows is NOT installed here: the in-app setting (HKCU Run key) stays the single
; source of truth, so uninstalling and reinstalling never surprises the user with autostart.
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[Code]
// The application removes its own Run value when the setting is turned off; a user who uninstalls
// while it is on would otherwise be left with a Run entry pointing at a missing executable.
procedure RemoveAutoStartEntry();
var
  RunKey: String;
begin
  RunKey := 'Software\Microsoft\Windows\CurrentVersion\Run';
  if RegValueExists(HKEY_CURRENT_USER, RunKey, 'KeyboardChanger') then
    RegDeleteValue(HKEY_CURRENT_USER, RunKey, 'KeyboardChanger');
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  SettingsDir: String;
begin
  if CurUninstallStep <> usPostUninstall then
    exit;

  RemoveAutoStartEntry();

  // Settings hold preferences and counters only, never typed text, so keeping them is harmless and
  // makes a reinstall feel continuous. Removing them stays the user's choice, and a silent
  // uninstall never waits for an answer.
  SettingsDir := ExpandConstant('{userappdata}\KeyboardChanger');
  if DirExists(SettingsDir) and not UninstallSilent then
  begin
    if MsgBox('Also delete your KeyboardChanger settings and counters?' + #13#10 +
              SettingsDir, mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
      DelTree(SettingsDir, True, True, True);
  end;
end;
