; Yamato Desktop 2.0 - installer (Inno Setup 6). Build with native\build.bat setup (or build-native.bat setup).
#define AppName "Yamato Desktop"
#define AppVersion "2.0.0"
#define AppVersionNum "2.0"
#define AppVersionInfo "2.0.0.0"
#define AppExe "YamatoCore.exe"
#define LegacyExe "YamatoDesktop.exe"
#define Src ".."
#define StagingDir "..\native\out\staging\win-x64"

[Setup]
AppId={{F9A3C2D1-7E4B-4F5A-9B8C-1D2E3F4A5B6C}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=YamatoDied
AppPublisherURL=https://github.com/YamatoDied/Yamato-Desktop
AppSupportURL=https://github.com/YamatoDied/Yamato-Desktop/issues
AppUpdatesURL=https://github.com/YamatoDied/Yamato-Desktop/releases
VersionInfoVersion={#AppVersionInfo}
VersionInfoProductName={#AppName}
DefaultDirName={autopf}\Yamato Desktop
UsePreviousAppDir=yes
DisableProgramGroupPage=yes
DisableReadyPage=no
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
OutputDir={#Src}\native\out\staging
OutputBaseFilename=YamatoDesktop-{#AppVersionNum}-Setup
#ifexist "..\extras\icon.ico"
SetupIconFile=..\extras\icon.ico
#endif
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
MinVersion=10.0
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
CloseApplications=force
RestartApplications=no
LanguageDetectionMethod=uilanguage

[Languages]
Name: "ukrainian"; MessagesFile: "compiler:Languages\Ukrainian.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
ukrainian.TaskAutostart=Запускати Yamato Desktop разом із Windows
english.TaskAutostart=Start Yamato Desktop with Windows
ukrainian.AskSettings=Видалити також збережені налаштування, шпалери й прогрес?
english.AskSettings=Also delete the saved settings, wallpapers and progress?
ukrainian.RunApp=Запустити Yamato Desktop
english.RunApp=Launch Yamato Desktop

[Tasks]
Name: "autostart"; Description: "{cm:TaskAutostart}"
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
Source: "{#StagingDir}\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Src}\README.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Src}\LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[InstallDelete]
; Clean up legacy 1.4/1.5 web host files on upgrade (user data in %LOCALAPPDATA%\YamatoDesktop is preserved)
Type: files; Name: "{app}\{#LegacyExe}"
Type: files; Name: "{app}\YamatoHost.cs"
Type: files; Name: "{app}\Build.bat"
Type: filesandordirs; Name: "{app}\app"
Type: filesandordirs; Name: "{app}\mining"
Type: files; Name: "{app}\extras\get-xmrig.ps1"
Type: files; Name: "{app}\extras\installed.flag"
Type: files; Name: "{app}\extras\icon.ico"
Type: dirifempty; Name: "{app}\extras"

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"
Name: "{autoprograms}\{#AppName} - README"; Filename: "{app}\README.txt"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Tasks: desktopicon

[Registry]
; Clean up legacy autostart entry when upgrading from 1.4/1.5
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "YamatoDesktop"; Flags: deletevalue
; Native Yamato Core autostart entry
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "YamatoCore"; ValueData: """{app}\{#AppExe}"""; Flags: uninsdeletevalue; Tasks: autostart
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "YamatoCore"; Flags: deletevalue; Tasks: not autostart

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:RunApp}"; WorkingDir: "{app}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{app}\{#AppExe}"; Parameters: "--quit"; Flags: runhidden; RunOnceId: "QuitYC"
Filename: "taskkill"; Parameters: "/f /t /im {#AppExe}"; Flags: runhidden; RunOnceId: "KillYC"
Filename: "{app}\{#AppExe}"; Parameters: "--guard 0"; Flags: runhidden; RunOnceId: "RestoreShellYC"

[Code]
function PrepareToInstall(var NeedsRestart: Boolean): String;
var rc: Integer;
begin
  { Gracefully stop native core if running, then clean up any remaining processes (native or legacy 1.4/1.5) }
  if FileExists(ExpandConstant('{app}\{#AppExe}')) then begin
    Exec(ExpandConstant('{app}\{#AppExe}'), '--quit', '', SW_HIDE, ewWaitUntilTerminated, rc);
    Sleep(600);
  end;
  Exec('taskkill', '/f /t /im {#AppExe}', '', SW_HIDE, ewWaitUntilTerminated, rc);
  Exec('taskkill', '/f /t /im {#LegacyExe}', '', SW_HIDE, ewWaitUntilTerminated, rc);
  Sleep(400);
  Result := '';
end;

procedure RestoreShellRegistryFlags();
begin
  if RegKeyExists(HKEY_CURRENT_USER, 'Software\YamatoDesktop') then begin
    RegWriteDWordValue(HKEY_CURRENT_USER, 'Software\YamatoDesktop', 'HideTaskbar', 0);
    RegWriteDWordValue(HKEY_CURRENT_USER, 'Software\YamatoDesktop', 'HideIcons', 0);
    RegDeleteValue(HKEY_CURRENT_USER, 'Software\YamatoDesktop', 'IconsWere');
    RegDeleteValue(HKEY_CURRENT_USER, 'Software\YamatoDesktop', 'TaskbarWas');
    RegDeleteValue(HKEY_CURRENT_USER, 'Software\YamatoDesktop', 'AppBars');
  end;
end;

procedure CurUninstallStepChanged(S: TUninstallStep);
var d: String;
begin
  if S = usPostUninstall then begin
    RestoreShellRegistryFlags();
    d := ExpandConstant('{localappdata}\YamatoDesktop');
    if DirExists(d) and (not UninstallSilent) then
      if MsgBox(CustomMessage('AskSettings'), mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
        DelTree(d, True, True, True);
  end;
end;
