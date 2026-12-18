@echo off
rem Yamato Desktop (Windows x64): builds YamatoCore.exe and YamatoDesktop-<major.minor>-Setup.exe directly in the root folder.
rem Does NOT stop, kill, or replace any running Yamato process on the machine.
rem Options: --skip-tests (skip headless verification), --no-shot (skip the GPU shader check, e.g. CI runners without a GPU),
rem          --no-setup (skip installer), setup (require Inno Setup 6).
setlocal
cd /d "%~dp0"

set "SKIP_TESTS=0"
set "NO_SHOT=0"
set "DO_SETUP=1"
set "REQ_SETUP=0"
:parse_args
if "%~1"=="" goto :after_args
if /i "%~1"=="--skip-tests" set "SKIP_TESTS=1"
if /i "%~1"=="--no-shot" set "NO_SHOT=1"
if /i "%~1"=="--no-setup" set "DO_SETUP=0"
if /i "%~1"=="setup" ( set "DO_SETUP=1" & set "REQ_SETUP=1" )
shift
goto :parse_args
:after_args

set "SETUP="
set "WORK_DIR=%TEMP%\YamatoDesktop"
set "PUB_DIR=%WORK_DIR%\publish"
set "OBJ_DIR=%WORK_DIR%\obj/"
set "BIN_DIR=%WORK_DIR%\bin/"

dotnet publish YamatoCore.csproj -c Release -r win-x64 -p:PublishSingleFile=true -p:BaseIntermediateOutputPath="%OBJ_DIR%" -p:BaseOutputPath="%BIN_DIR%" -o "%PUB_DIR%" --nologo -v q
if errorlevel 1 ( echo BUILD FAILED & exit /b 1 )

copy /y "%PUB_DIR%\YamatoCore.exe" "%~dp0YamatoCore.exe" > nul
if errorlevel 1 (
  echo COPY FAILED: Close running YamatoCore.exe before rebuilding.
  exit /b 1
)

if "%SKIP_TESTS%"=="1" goto :after_tests
rem The L1 suites live only in the test build (same sources, -p:YamatoTests=true, its own obj/bin): YamatoCore.exe for users does not carry them
echo.
echo Building the test build...
set "TPUB_DIR=%WORK_DIR%\publish-tests"
dotnet publish YamatoCore.csproj -c Release -r win-x64 -p:PublishSingleFile=true -p:YamatoTests=true -p:BaseIntermediateOutputPath="%WORK_DIR%\obj-tests/" -p:BaseOutputPath="%WORK_DIR%\bin-tests/" -o "%TPUB_DIR%" --nologo -v q
if errorlevel 1 ( echo TEST BUILD FAILED & exit /b 1 )
set "TEXE=%TPUB_DIR%\YamatoCore.exe"
echo Running headless tests (isolated from user profile):
"%TEXE%" --text
if errorlevel 1 ( echo TEST FAILED: --text & exit /b 1 )
"%TEXE%" --test-config
if errorlevel 1 ( echo TEST FAILED: --test-config & exit /b 1 )
"%TEXE%" --test-desk
if errorlevel 1 ( echo TEST FAILED: --test-desk & exit /b 1 )
"%TEXE%" --test-shell
if errorlevel 1 ( echo TEST FAILED: --test-shell & exit /b 1 )
"%TEXE%" --test-panel
if errorlevel 1 ( echo TEST FAILED: --test-panel & exit /b 1 )
"%TEXE%" --test-rel
if errorlevel 1 ( echo TEST FAILED: --test-rel & exit /b 1 )
rem The program for users must refuse the suites (exit 2), not run them
"%~dp0YamatoCore.exe" --test-rel > nul
if not "%ERRORLEVEL%"=="2" ( echo CHECK FAILED: expected release refusal with exit code 2 & exit /b 1 )
if "%NO_SHOT%"=="1" ( echo ^(--no-shot: skipped the GPU shader check^) & goto :after_tests )
"%~dp0YamatoCore.exe" --shot "%TEMP%\yamato-core-test" > "%TEMP%\yamato-core-test.txt"
if errorlevel 1 ( type "%TEMP%\yamato-core-test.txt" & echo TEST FAILED: --shot & exit /b 1 )
type "%TEMP%\yamato-core-test.txt" | findstr /c:"FAILED" /c:"OK"
:after_tests

if not "%DO_SETUP%"=="1" goto :hashes
set "ISCC="
for %%p in ("%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" "%ProgramFiles%\Inno Setup 6\ISCC.exe" "%LocalAppData%\Programs\Inno Setup 6\ISCC.exe") do if exist "%%~p" set "ISCC=%%~p"
if not defined ISCC (
  if "%REQ_SETUP%"=="1" (
    echo Inno Setup 6 ^(ISCC.exe^) not found. Install Inno Setup 6 and re-run with setup.
    exit /b 1
  )
  echo ^(Inno Setup 6 not found: built YamatoCore.exe without Setup.exe^)
  goto :hashes
)
echo.
echo Building installer...
"%ISCC%" /Qp "installer\Build-Installer.iss"
if errorlevel 1 ( echo INSTALLER BUILD FAILED & exit /b 1 )
rem The installer is named after the exe's version (major.minor), whose one source is <Version> in YamatoCore.csproj
set "VER_MM="
for /f "usebackq delims=" %%v in (`powershell -NoProfile -Command "$v=[Diagnostics.FileVersionInfo]::GetVersionInfo([IO.Path]::GetFullPath('YamatoCore.exe')); '' + $v.FileMajorPart + '.' + $v.FileMinorPart"`) do set "VER_MM=%%v"
if not defined VER_MM ( echo CANNOT READ VERSION & exit /b 1 )
set "SETUP=YamatoDesktop-%VER_MM%-Setup.exe"
if not exist "%~dp0%SETUP%" ( echo INSTALLER NOT FOUND: %SETUP% & exit /b 1 )
echo Installer: %~dp0%SETUP%
:hashes
rem Write only the files produced by this invocation, including single-exe builds.
powershell -NoProfile -Command "$ErrorActionPreference='Stop'; $files=@('YamatoCore.exe'); if($env:SETUP){$files+=$env:SETUP}; $sha=[Security.Cryptography.SHA256]::Create(); $expected=([xml](Get-Content -Raw YamatoCore.csproj)).SelectSingleNode('/Project/PropertyGroup/Version').InnerText+'.0'; $lines=foreach($file in $files){if((Get-Item -LiteralPath $file).VersionInfo.FileVersion.Trim() -ne $expected){throw 'Version mismatch'}; $stream=[IO.File]::OpenRead($file); try{[BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-','').ToLowerInvariant()+'  '+$file}finally{$stream.Dispose()}}; [IO.File]::WriteAllLines('docs\SHA256SUMS.txt',[string[]]$lines,[Text.Encoding]::ASCII)"
if errorlevel 1 ( echo SHA256SUMS FAILED & exit /b 1 )
echo SHA-256 sums: %~dp0docs\SHA256SUMS.txt
:after_setup

echo.
echo Done: %~dp0YamatoCore.exe
exit /b 0
