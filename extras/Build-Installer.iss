; Yamato Desktop - installer (Inno Setup 6). Build it with Build.bat setup (it also rebuilds YamatoDesktop.exe).
#define AppName "Yamato Desktop"
#define AppVersion "Release 1.5"
#define AppVersionNum "1.5"   ; only the number N of "YD Release N" (used in the file name)
#define AppVersionInfo "1.5.0.0"   ; N padded to four numbers (Windows file properties)
#define AppExe "YamatoDesktop.exe"
#define Src ".."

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
OutputDir={#Src}\extras
OutputBaseFilename=YamatoDesktop-Release-{#AppVersionNum}-Setup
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
AppMutex=YamatoDesktopHostSingleInstance
CloseApplications=force
RestartApplications=no
LanguageDetectionMethod=uilanguage

[Languages]
Name: "ukrainian"; MessagesFile: "compiler:Languages\Ukrainian.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
ukrainian.TaskAutostart=Запускати Yamato Desktop разом із Windows
english.TaskAutostart=Start Yamato Desktop with Windows
ukrainian.NoBrowser=Не знайдено Microsoft Edge або Google Chrome. Yamato Desktop показує шпалери через один із них. Встановити все одно?
english.NoBrowser=Neither Microsoft Edge nor Google Chrome was found. Yamato Desktop shows the wallpaper through one of them. Install anyway?
ukrainian.AskSettings=Видалити також збережені налаштування, шпалери й прогрес?
english.AskSettings=Also delete the saved settings, wallpapers and progress?
ukrainian.RunApp=Запустити Yamato Desktop
english.RunApp=Launch Yamato Desktop

[Tasks]
Name: "autostart"; Description: "{cm:TaskAutostart}"
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
; YamatoHost.cs and Build.bat MUST be installed: the "UPDATE" button (GitHub) rebuilds the exe from them
Source: "{#Src}\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Src}\YamatoHost.cs"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Src}\Build.bat"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Src}\README.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Src}\app\*"; DestDir: "{app}\app"; Excludes: "\data\*"; Flags: ignoreversion recursesubdirs createallsubdirs
; the logo: the update button runs Build.bat inside the installed folder, and Build.bat takes the exe icon from here
#ifexist "..\extras\icon.ico"
Source: "{#Src}\extras\icon.ico"; DestDir: "{app}\extras"; Flags: ignoreversion
#endif

[InstallDelete]
; old page files are replaced as a whole (a file that no longer exists in this version must not stay)
Type: filesandordirs; Name: "{app}\app\*"
; a miner left by an older version (xmrig.exe, its logs and config) is removed on update; this version has no mining at all
Type: filesandordirs; Name: "{app}\mining"
Type: files; Name: "{app}\extras\get-xmrig.ps1"
Type: files; Name: "{app}\extras\installed.flag"

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"
Name: "{autoprograms}\{#AppName} - README"; Filename: "{app}\README.txt"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "YamatoDesktop"; ValueData: """{app}\{#AppExe}"""; Flags: uninsdeletevalue; Tasks: autostart
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "YamatoDesktop"; Flags: deletevalue; Tasks: not autostart

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:RunApp}"; WorkingDir: "{app}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "taskkill"; Parameters: "/f /t /im {#AppExe}"; Flags: runhidden; RunOnceId: "KillYD"

[Code]
function BrowserFound(): Boolean;
var pf, pf86, la: String;
begin
  pf := ExpandConstant('{commonpf64}'); pf86 := ExpandConstant('{commonpf32}'); la := ExpandConstant('{localappdata}');
  Result := FileExists(pf86 + '\Microsoft\Edge\Application\msedge.exe') or FileExists(pf + '\Microsoft\Edge\Application\msedge.exe')
         or FileExists(pf + '\Google\Chrome\Application\chrome.exe') or FileExists(pf86 + '\Google\Chrome\Application\chrome.exe')
         or FileExists(la + '\Google\Chrome\Application\chrome.exe');
end;

function InitializeSetup(): Boolean;
begin
  Result := True;
  if (not WizardSilent) and (not BrowserFound()) then
    Result := MsgBox(CustomMessage('NoBrowser'), mbConfirmation, MB_YESNO) = IDYES;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var rc: Integer;
begin
  { the running program (and its browser window) must not hold the files }
  Exec('taskkill', '/f /t /im {#AppExe}', '', SW_HIDE, ewWaitUntilTerminated, rc);
  Sleep(600);
  Result := '';
end;

procedure CurUninstallStepChanged(S: TUninstallStep);
var d: String;
begin
  if S = usPostUninstall then begin
    d := ExpandConstant('{localappdata}\YamatoDesktop');
    if DirExists(d) and (not UninstallSilent) then
      if MsgBox(CustomMessage('AskSettings'), mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
        DelTree(d, True, True, True);
  end;
end;
