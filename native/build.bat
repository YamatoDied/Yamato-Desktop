@echo off
rem Yamato Core for Windows: one self-contained exe in native\out\win-x64 (the user installs nothing).
rem Unlike Build.bat in the root it does NOT stop or start any running program.
rem Needs the .NET 10 SDK on the building PC only. Offline when the packages are already in %USERPROFILE%\.nuget\packages.
setlocal
cd /d "%~dp0"
dotnet publish . -c Release -r win-x64 -p:PublishSingleFile=true -o out\win-x64 --nologo -v q
if errorlevel 1 ( echo BUILD FAILED & exit /b 1 )
echo.
echo Tests without a window on the screen:
out\win-x64\YamatoCore.exe --text
out\win-x64\YamatoCore.exe --shot "%TEMP%\yamato-core-test" > "%TEMP%\yamato-core-test.txt"
type "%TEMP%\yamato-core-test.txt" | findstr /c:"FAILED" /c:"OK"
echo.
echo Done: %~dp0out\win-x64\YamatoCore.exe
