@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"
echo ==== Yamato Desktop installer ====
echo.

rem 1) rebuild YamatoDesktop.exe from YamatoHost.cs (so the installer never contains an old exe)
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" ( echo .NET Framework 4 not found. & pause & exit /b 1 )
taskkill /f /t /im YamatoDesktop.exe >nul 2>&1
echo [1/3] Building YamatoDesktop.exe ...
"%CSC%" /nologo /target:winexe /optimize+ /out:YamatoDesktop.exe /r:System.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Management.dll /r:System.Security.dll YamatoHost.cs
if errorlevel 1 ( echo. & echo EXE BUILD FAILED - send a screenshot of the error above. & pause & exit /b 1 )

rem 2) find Inno Setup 6 (install it with winget if it is missing)
call :findiscc
if not defined ISCC (
  echo [2/3] Inno Setup 6 not found. Trying to install it with winget ...
  winget install -e --id JRSoftware.InnoSetup --silent --accept-package-agreements --accept-source-agreements
  call :findiscc
)
if not defined ISCC (
  echo Inno Setup 6 could not be installed automatically. Install it (free^), then run this file again.
  start https://jrsoftware.org/isdl.php
  pause & exit /b 1
)
echo [2/3] Inno Setup: %ISCC%

rem 3) compile the installer
echo [3/3] Building the installer ...
"%ISCC%" /Qp "%~dp0extras\Build-Installer.iss"
if errorlevel 1 ( echo. & echo INSTALLER BUILD FAILED - send a screenshot of the error above. & pause & exit /b 1 )
echo.
for %%f in ("%~dp0extras\YamatoDesktop-*-Setup.exe") do echo DONE: %%~ff
start "" explorer "%~dp0extras"
pause
exit /b 0

:findiscc
set "ISCC="
for %%p in ("%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" "%ProgramFiles%\Inno Setup 6\ISCC.exe" "%LocalAppData%\Programs\Inno Setup 6\ISCC.exe") do if exist %%p set "ISCC=%%~p"
exit /b 0
