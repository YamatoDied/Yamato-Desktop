@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"
rem ===== ONE build file =====
rem   Build.bat         - builds YamatoDesktop.exe and starts it (this is also what the auto-update runs, no questions asked)
rem   Build.bat setup   - builds the exe AND the installer (Setup.exe)
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo .NET Framework 4 not found.
  pause
  exit /b 1
)
taskkill /f /t /im YamatoDesktop.exe >nul 2>&1
rem the logo of the exe file (Explorer, taskbar, shortcuts): extras\icon.ico; without that file the exe just gets the default icon
set "ICONARG="
if exist "%~dp0extras\icon.ico" set ICONARG=/win32icon:"%~dp0extras\icon.ico"

"%CSC%" /nologo /target:winexe /optimize+ %ICONARG% /out:YamatoDesktop.exe /r:System.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Management.dll /r:System.Security.dll YamatoHost.cs
if errorlevel 1 (
  echo.
  echo BUILD FAILED - send a screenshot of the error above.
  pause
  exit /b 1
)

if /i "%~1"=="setup" goto :setup

echo.
echo OK - YamatoDesktop.exe is ready. Starting it now...
start "" "%~dp0YamatoDesktop.exe"
timeout /t 3 >nul
exit /b 0

:setup
echo.
echo OK - YamatoDesktop.exe built. Now the installer...
call :findiscc
if not defined ISCC (
  echo Inno Setup 6 not found. Trying to install it with winget ...
  winget install -e --id JRSoftware.InnoSetup --silent --accept-package-agreements --accept-source-agreements
  call :findiscc
)
if not defined ISCC (
  echo Inno Setup 6 could not be installed automatically. Install it (free^), then run Build.bat setup again.
  start https://jrsoftware.org/isdl.php
  pause
  exit /b 1
)
echo Inno Setup: %ISCC%
"%ISCC%" /Qp "%~dp0extras\Build-Installer.iss"
if errorlevel 1 (
  echo.
  echo INSTALLER BUILD FAILED - send a screenshot of the error above.
  pause
  exit /b 1
)
echo.
for %%f in ("%~dp0extras\YamatoDesktop-*-Setup.exe") do echo DONE: %%~ff
start "" explorer "%~dp0extras"
pause
exit /b 0

:findiscc
set "ISCC="
for %%p in ("%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" "%ProgramFiles%\Inno Setup 6\ISCC.exe" "%LocalAppData%\Programs\Inno Setup 6\ISCC.exe") do if exist %%p set "ISCC=%%~p"
exit /b 0
