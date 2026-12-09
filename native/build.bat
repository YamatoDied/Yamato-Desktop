@echo off
rem Yamato Core 2.0 (Windows x64): canonical staging build in native\out\staging\win-x64.
rem Does NOT stop, kill, or replace any running Yamato process on the machine.
rem Options: --skip-tests (skip headless verification), setup (build staging installer via Inno Setup 6).
setlocal
cd /d "%~dp0"

set "SKIP_TESTS=0"
set "DO_SETUP=0"
:parse_args
if "%~1"=="" goto :after_args
if /i "%~1"=="--skip-tests" set "SKIP_TESTS=1"
if /i "%~1"=="setup" set "DO_SETUP=1"
shift
goto :parse_args
:after_args

set "OUT_DIR=out\staging\win-x64"
dotnet publish . -c Release -r win-x64 -p:PublishSingleFile=true -o "%OUT_DIR%" --nologo -v q
if errorlevel 1 ( echo BUILD FAILED & exit /b 1 )

if "%SKIP_TESTS%"=="1" goto :after_tests
echo.
echo Running headless tests (isolated from user profile):
"%OUT_DIR%\YamatoCore.exe" --text
if errorlevel 1 ( echo TEST FAILED: --text & exit /b 1 )
"%OUT_DIR%\YamatoCore.exe" --test-config
if errorlevel 1 ( echo TEST FAILED: --test-config & exit /b 1 )
"%OUT_DIR%\YamatoCore.exe" --test-desk
if errorlevel 1 ( echo TEST FAILED: --test-desk & exit /b 1 )
"%OUT_DIR%\YamatoCore.exe" --test-shell
if errorlevel 1 ( echo TEST FAILED: --test-shell & exit /b 1 )
"%OUT_DIR%\YamatoCore.exe" --test-panel
if errorlevel 1 ( echo TEST FAILED: --test-panel & exit /b 1 )
"%OUT_DIR%\YamatoCore.exe" --test-rel
if errorlevel 1 ( echo TEST FAILED: --test-rel & exit /b 1 )
"%OUT_DIR%\YamatoCore.exe" --shot "%TEMP%\yamato-core-test" > "%TEMP%\yamato-core-test.txt"
if errorlevel 1 ( type "%TEMP%\yamato-core-test.txt" & echo TEST FAILED: --shot & exit /b 1 )
type "%TEMP%\yamato-core-test.txt" | findstr /c:"FAILED" /c:"OK"
:after_tests

if not "%DO_SETUP%"=="1" goto :after_setup
echo.
echo Building staging installer...
set "ISCC="
for %%p in ("%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" "%ProgramFiles%\Inno Setup 6\ISCC.exe" "%LocalAppData%\Programs\Inno Setup 6\ISCC.exe") do if exist "%%~p" set "ISCC=%%~p"
if not defined ISCC (
  echo Inno Setup 6 ^(ISCC.exe^) not found. Install Inno Setup 6 and re-run with setup.
  exit /b 1
)
"%ISCC%" /Qp "..\extras\Build-Installer.iss"
if errorlevel 1 ( echo INSTALLER BUILD FAILED & exit /b 1 )
echo Staging installer: %~dp0out\staging\YamatoDesktop-2.0-Setup.exe
powershell -NoProfile -Command "$a=Get-FileHash '%~dp0%OUT_DIR%\YamatoCore.exe' -Algorithm SHA256; $b=Get-FileHash '%~dp0out\staging\YamatoDesktop-2.0-Setup.exe' -Algorithm SHA256; @($a.Hash.ToLower()+'  YamatoCore.exe', $b.Hash.ToLower()+'  YamatoDesktop-2.0-Setup.exe') | Set-Content -Encoding ASCII '%~dp0out\staging\SHA256SUMS.txt'"
echo SHA-256 sums: %~dp0out\staging\SHA256SUMS.txt
:after_setup

echo.
echo Done: %~dp0%OUT_DIR%\YamatoCore.exe
exit /b 0
