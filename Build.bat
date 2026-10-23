@echo off
setlocal
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo .NET Framework 4 not found.
  pause
  exit /b 1
)
taskkill /f /im YamatoDesktop.exe >nul 2>&1
"%CSC%" /nologo /target:winexe /optimize+ /out:YamatoDesktop.exe /r:System.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Management.dll /r:System.Security.dll YamatoHost.cs
if errorlevel 1 (
  echo.
  echo BUILD FAILED - send a screenshot of the error above.
  pause
  exit /b 1
)
echo.
echo OK - YamatoDesktop.exe is ready. Starting it now...
start "" "%~dp0YamatoDesktop.exe"
timeout /t 3 >nul
