@echo off
setlocal
echo ========================================================
echo       Yamato Spinner - Android APK Builder
echo ========================================================
echo.

set "JAVA_HOME=C:\Program Files\Unity\Hub\Editor\6000.4.3f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK"
set "ANDROID_BUILD_TOOLS=C:\Program Files\Unity\Hub\Editor\6000.4.3f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\build-tools\36.0.0"
set "ANDROID_JAR=C:\Program Files\Unity\Hub\Editor\6000.4.3f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platforms\android-34\android.jar"
set "JDK_BIN=%JAVA_HOME%\bin"

set "PROJECT_DIR=C:\Users\yamat\Desktop\YamatoSpinner-Android"
set "SOURCE_APP=C:\Users\yamat\Desktop\YamatoDesktop Windows Edition 4.05\app"
set "OUT_DESKTOP=C:\Users\yamat\Desktop\YamatoSpinner.apk"
set "OUT_LOCAL=%~dp0YamatoSpinner.apk"

echo [1/6] Syncing web assets from app/...
copy /y "%SOURCE_APP%\style.css" "%PROJECT_DIR%\app\src\main\assets\" >nul
copy /y "%SOURCE_APP%\scenes.js" "%PROJECT_DIR%\app\src\main\assets\" >nul
copy /y "%SOURCE_APP%\spinner-shared.js" "%PROJECT_DIR%\app\src\main\assets\" >nul
copy /y "%SOURCE_APP%\challenge.js" "%PROJECT_DIR%\app\src\main\assets\" >nul
copy /y "%SOURCE_APP%\stage2.js" "%PROJECT_DIR%\app\src\main\assets\" >nul
copy /y "%SOURCE_APP%\leaderboard-config.js" "%PROJECT_DIR%\app\src\main\assets\" >nul
copy /y "%SOURCE_APP%\leaderboard.js" "%PROJECT_DIR%\app\src\main\assets\" >nul

echo [2/6] Compiling resources (aapt2)...
if not exist "%PROJECT_DIR%\build\gen" mkdir "%PROJECT_DIR%\build\gen"
if not exist "%PROJECT_DIR%\build\obj" mkdir "%PROJECT_DIR%\build\obj"
if not exist "%PROJECT_DIR%\build\dex" mkdir "%PROJECT_DIR%\build\dex"

"%ANDROID_BUILD_TOOLS%\aapt2.exe" compile --dir "%PROJECT_DIR%\app\src\main\res" -o "%PROJECT_DIR%\build\resources.zip"
if errorlevel 1 goto :fail

"%ANDROID_BUILD_TOOLS%\aapt2.exe" link -I "%ANDROID_JAR%" --manifest "%PROJECT_DIR%\app\src\main\AndroidManifest.xml" --java "%PROJECT_DIR%\build\gen" -o "%PROJECT_DIR%\build\app.unaligned.apk" "%PROJECT_DIR%\build\resources.zip" -A "%PROJECT_DIR%\app\src\main\assets" --auto-add-overlay
if errorlevel 1 goto :fail

echo [3/6] Compiling Java code...
"%JDK_BIN%\javac.exe" -d "%PROJECT_DIR%\build\obj" -cp "%ANDROID_JAR%" -source 8 -target 8 "%PROJECT_DIR%\app\src\main\java\com\yamato\spinner\MainActivity.java" "%PROJECT_DIR%\app\src\main\java\com\yamato\spinner\SpinnerWidgetProvider.java" "%PROJECT_DIR%\build\gen\com\yamato\spinner\R.java"
if errorlevel 1 goto :fail

echo [4/6] Converting bytecode to DEX (d8)...
"%JDK_BIN%\jar.exe" cf "%PROJECT_DIR%\build\classes.jar" -C "%PROJECT_DIR%\build\obj" .
if errorlevel 1 goto :fail

call "%ANDROID_BUILD_TOOLS%\d8.bat" --lib "%ANDROID_JAR%" --output "%PROJECT_DIR%\build\dex" "%PROJECT_DIR%\build\classes.jar"
if errorlevel 1 goto :fail

echo [5/6] Packaging classes.dex and aligning APK...
"%JDK_BIN%\jar.exe" -uf "%PROJECT_DIR%\build\app.unaligned.apk" -C "%PROJECT_DIR%\build\dex" classes.dex
if errorlevel 1 goto :fail

"%ANDROID_BUILD_TOOLS%\zipalign.exe" -f -p 4 "%PROJECT_DIR%\build\app.unaligned.apk" "%PROJECT_DIR%\build\YamatoSpinner.aligned.apk"
if errorlevel 1 goto :fail

echo [6/6] Signing APK...
call "%ANDROID_BUILD_TOOLS%\apksigner.bat" sign --ks "%PROJECT_DIR%\build\release.keystore" --ks-pass pass:yamato123 --key-pass pass:yamato123 --out "%OUT_DESKTOP%" "%PROJECT_DIR%\build\YamatoSpinner.aligned.apk"
if errorlevel 1 goto :fail

copy /y "%OUT_DESKTOP%" "%OUT_LOCAL%" >nul

echo.
echo ========================================================
echo   SUCCESS: APK created!
echo   Location: %OUT_DESKTOP%
echo   Local:    %OUT_LOCAL%
echo ========================================================
exit /b 0

:fail
echo.
echo [ERROR] Build failed! Check the output messages above.
exit /b 1
