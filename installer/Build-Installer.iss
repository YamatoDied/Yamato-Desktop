; Yamato Desktop - installer (Inno Setup 6). Build from root with Build.bat setup.
; The version is read from the built YamatoCore.exe (its source is <Version> in YamatoCore.csproj).
#define AppName "Yamato Desktop"
#define AppExe "YamatoCore.exe"
#define LegacyExe "YamatoDesktop.exe"
#define Src ".."
#define OutDir ".."
#define VerMajor
#define VerMinor
#define VerPatch
#define VerBuild
#if !FileExists(AddBackslash(SourcePath) + Src + "\" + AppExe)
  #error YamatoCore.exe not found: build it first (Build.bat)
#endif
#expr GetVersionComponents(AddBackslash(SourcePath) + Src + "\" + AppExe, VerMajor, VerMinor, VerPatch, VerBuild)
#define AppVersion Str(VerMajor) + "." + Str(VerMinor) + "." + Str(VerPatch)
#define AppVersionNum Str(VerMajor) + "." + Str(VerMinor)
#define AppVersionInfo AppVersion + "." + Str(VerBuild)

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
OutputDir={#OutDir}
OutputBaseFilename=YamatoDesktop-{#AppVersionNum}-Setup
#ifexist "icon.ico"
SetupIconFile=icon.ico
#endif
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
MinVersion=10.0.18362
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
CloseApplications=no
RestartApplications=no
LanguageDetectionMethod=uilanguage

[Languages]
Name: "ukrainian"; MessagesFile: "compiler:Languages\Ukrainian.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
ukrainian.CloseFirst=Закрийте Yamato через меню в системному треї, потім повторіть спробу. Перевірте доступ на запис до папки програми.
english.CloseFirst=Exit Yamato from its tray menu and try again. Check write access to the installation folder.
ukrainian.TaskAutostart=Запускати Yamato Desktop разом із Windows
english.TaskAutostart=Start Yamato Desktop with Windows
ukrainian.PowerPending=У Yamato залишились налаштування живлення для відновлення. Щоб повернути попередні значення, скасуйте видалення та відкрийте «Економія» → «Відновити». Продовжити видалення зі збереженням даних?
english.PowerPending=Power changes are still pending. To restore previous values, cancel and open Power saver, then Restore. Continue uninstalling and keep data?
ukrainian.AskSettings=Видалити також збережені налаштування, шпалери й прогрес?
english.AskSettings=Also delete the saved settings, wallpapers and progress?
ukrainian.RunApp=Запустити Yamato Desktop
english.RunApp=Launch Yamato Desktop

[Tasks]
Name: "autostart"; Description: "{cm:TaskAutostart}"
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
Source: "{#Src}\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Src}\README.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Src}\LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[InstallDelete]
; Clean up legacy 1.4/1.5 web host files on upgrade (user data in %LOCALAPPDATA%\YamatoDesktop is preserved)
Type: files; Name: "{app}\{#LegacyExe}"
Type: files; Name: "{app}\YamatoHost.cs"
Type: files; Name: "{app}\Build.bat"
Type: filesandordirs; Name: "{app}\app"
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

[Code]
{ Never address a process by its image name or send a global --quit.
  Probe only the files in this installation. Failure leaves all processes intact. }
function OpenExclusive(FileName: String; Access, Share, Security, Disposition, Flags, Template: LongWord): Integer;
  external 'CreateFileW@kernel32.dll stdcall';
function ReleaseFile(Handle: Integer): Boolean;
  external 'CloseHandle@kernel32.dll stdcall';

function Available(const Path: String): Boolean;
var H: Integer;
begin
  Result := True;
  if not FileExists(Path) then exit;
  H := OpenExclusive(Path, $40000000, 0, 0, 3, 0, 0);
  Result := H <> -1;
  if Result then ReleaseFile(H);
end;

function CanChangeFiles(): Boolean;
begin
  Result := Available(ExpandConstant('{app}\{#AppExe}')) and
            Available(ExpandConstant('{app}\{#LegacyExe}'));
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if not CanChangeFiles() then Result := CustomMessage('CloseFirst');
end;

function InitializeUninstall(): Boolean;
begin
  Result := CanChangeFiles();
  if not Result and not UninstallSilent then MsgBox(CustomMessage('CloseFirst'), mbError, MB_OK);
  if Result and not UninstallSilent and FileExists(ExpandConstant('{localappdata}\YamatoDesktop\power-restore.json')) then
    Result := MsgBox(CustomMessage('PowerPending'), mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES;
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
    if FindWindowByClassName('YamatoCoreWnd') <> 0 then exit;
    RestoreShellRegistryFlags();
    d := ExpandConstant('{localappdata}\YamatoDesktop');
    if FileExists(d + '\power-restore.json') then exit;
    if DirExists(d) and (not UninstallSilent) then
      if MsgBox(CustomMessage('AskSettings'), mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
        DelTree(d, True, True, True);
  end;
end;
