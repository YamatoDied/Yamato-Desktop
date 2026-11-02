; Yamato Desktop Release 1.3 - installer (Inno Setup 6). Build it with Build.bat setup (it also rebuilds YamatoDesktop.exe).
#define AppName "Yamato Desktop"
#define AppVersion "Release 1.3"
#define AppVersionNum "1.3"   ; only the number N of "YD Release N" (used in the file name)
#define AppVersionInfo "1.3.0.0"   ; N padded to four numbers (Windows file properties)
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
ukrainian.MiningTitle=Опційний майнінг (XMR)
ukrainian.MiningSub=Необов’язково. За замовчуванням вимкнено.
ukrainian.MiningWarn=Можна встановити офіційний XMRig (github.com/xmrig/xmrig), щоб Yamato Desktop міг майнити Monero (XMR) на ТВІЙ власний гаманець.%n%nПопередження:%n- майнер навантажує процесор (0.1% / 1% / 5% або свій відсоток), підвищує нагрів і споживання енергії, на ноутбуці швидше розряджає батарею;%n- антивіруси часто позначають будь-який майнер як загрозу і можуть його видалити;%n- без твого вводу гаманця на вкладці МАЙНІНГ нічого не запуститься; 1% часу (1 хв зі 100 хв активного майнінгу) майнер працює на відкритий гаманець розробника (dev fee), адреса видна на вкладці МАЙНІНГ;%n- майнінг іде лише поки відкрита Yamato Desktop, при закритті програми він зупиняється;%n- вимкнути можна будь-коли на вкладці МАЙНІНГ.%n%nXMRig завантажується з GitHub під час встановлення (потрібен інтернет).
ukrainian.MiningCheck=Я прочитав(ла) попередження і хочу встановити XMRig
ukrainian.MiningCheckGpu=Також завантажити плагін CUDA для відеокарти NVIDIA (GPU гріється і шумить сильніше; сам GPU-майнінг у програмі вимкнений, доки ти його не ввімкнеш)
ukrainian.MiningFail=Не вдалося завантажити XMRig (немає інтернету, GitHub недоступний або антивірус видалив файл). Yamato Desktop встановлено без нього; його можна додати вручну, див. mining\README.txt.
english.RunApp=Launch Yamato Desktop
english.MiningTitle=Optional mining (XMR)
english.MiningSub=Optional. Off by default.
english.MiningWarn=You can install the official XMRig (github.com/xmrig/xmrig) so Yamato Desktop can mine Monero (XMR) to YOUR OWN wallet.%n%nWarning:%n- the miner loads the CPU (0.1% / 1% / 5% or a custom percentage), raises heat and power use, and drains a laptop battery faster;%n- antivirus software often flags any miner as a threat and may remove it;%n- nothing runs until you enter your wallet on the MINING tab; 1% of the time (1 minute per 100 minutes of active mining) the miner works for the developer's public wallet (dev fee), shown on the MINING tab;%n- mining runs only while Yamato Desktop is open and stops when the program is closed;%n- you can turn it off at any time on the MINING tab.%n%nXMRig is downloaded from GitHub during setup (internet required).
english.MiningCheck=I have read the warning and want to install XMRig
english.MiningCheckGpu=Also download the CUDA plugin for NVIDIA graphics cards (the GPU gets hotter and louder; GPU mining itself stays off in the app until you turn it on)
english.MiningFail=Could not download XMRig (no internet, GitHub unreachable or antivirus removed the file). Yamato Desktop was installed without it; you can add it by hand, see mining\README.txt.

[Tasks]
Name: "autostart"; Description: "{cm:TaskAutostart}"
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
; YamatoHost.cs and Build.bat MUST be installed: the "UPDATE" button (GitHub) rebuilds the exe from them
Source: "{#Src}\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Src}\YamatoHost.cs"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Src}\Build.bat"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Src}\README.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Src}\app\*"; DestDir: "{app}\app"; Flags: ignoreversion recursesubdirs createallsubdirs
; voluntary XMR mining (see class Mining in YamatoHost.cs): off until the user drops xmrig.exe here themselves
Source: "{#Src}\mining\README.txt"; DestDir: "{app}\mining"; Flags: ignoreversion
; used only if the user ticks the optional XMRig box on the mining page (the script downloads the official release from GitHub)
Source: "{#Src}\extras\get-xmrig.ps1"; DestDir: "{app}\extras"; Flags: ignoreversion
; the logo: the update button runs Build.bat inside the installed folder, and Build.bat takes the exe icon from here
#ifexist "..\extras\icon.ico"
Source: "{#Src}\extras\icon.ico"; DestDir: "{app}\extras"; Flags: ignoreversion
#endif

[Dirs]
; kept even if it only holds the README above, so "Edit -> MINING" always finds the folder to point the user at
Name: "{app}\mining"

[UninstallDelete]
Type: files; Name: "{app}\extras\installed.flag"

[InstallDelete]
; old page files are replaced as a whole (a file that no longer exists in this version must not stay)
Type: filesandordirs; Name: "{app}\app\*"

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
var MiningPage: TInputOptionWizardPage;

procedure InitializeWizard;
begin
  { optional XMRig: its own page, after the tasks, checkbox OFF by default }
  MiningPage := CreateInputOptionPage(wpSelectTasks, CustomMessage('MiningTitle'), CustomMessage('MiningSub'),
    CustomMessage('MiningWarn'), False, False);
  MiningPage.Add(CustomMessage('MiningCheck'));
  MiningPage.Add(CustomMessage('MiningCheckGpu'));
  MiningPage.Values[0] := False;
  MiningPage.Values[1] := False;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var rc: Integer; dest: String;
begin
  if CurStep = ssPostInstall then begin
    { marks an INSTALLED copy: Build.bat (also run by the auto-update) then never fetches XMRig by itself }
    ForceDirectories(ExpandConstant('{app}\extras'));
    SaveStringToFile(ExpandConstant('{app}\extras\installed.flag'), 'installed by Setup.exe', False);
  end;
  if (CurStep = ssPostInstall) and (MiningPage <> nil) and (MiningPage.Values[0] or MiningPage.Values[1]) then begin
    dest := ExpandConstant('{app}\mining\xmrig.exe');
    if not FileExists(dest) then begin
      WizardForm.StatusLabel.Caption := 'XMRig...';
      Exec('powershell.exe', '-NoProfile -ExecutionPolicy Bypass -File "' + ExpandConstant('{app}\extras\get-xmrig.ps1') + '"',
        '', SW_HIDE, ewWaitUntilTerminated, rc);
      if (not FileExists(dest)) and (not WizardSilent) then
        MsgBox(CustomMessage('MiningFail'), mbInformation, MB_OK);
    end;
    if MiningPage.Values[1] and FileExists(dest) then begin
      WizardForm.StatusLabel.Caption := 'xmrig-cuda...';
      Exec('powershell.exe', '-NoProfile -ExecutionPolicy Bypass -File "' + ExpandConstant('{app}\extras\get-xmrig.ps1') + '" -CudaOnly',
        '', SW_HIDE, ewWaitUntilTerminated, rc);
    end;
  end;
end;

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
