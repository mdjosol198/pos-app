@echo off
echo Running POS Application with error logging...
echo.

REM Get the directory where this script is located
set SCRIPT_DIR=%~dp0
cd /d "%SCRIPT_DIR%"

REM Try to find PosApp.exe
if exist "PosApp.exe" (
    set APP_PATH=PosApp.exe
) else if exist "PosApp\bin\Release\net6.0-windows\portable\PosApp.exe" (
    set APP_PATH=PosApp\bin\Release\net6.0-windows\portable\PosApp.exe
    cd /d "%SCRIPT_DIR%PosApp\bin\Release\net6.0-windows\portable"
) else (
    echo ERROR: PosApp.exe not found!
    echo.
    echo Please run this script from the folder containing PosApp.exe
    echo or from the project root directory.
    pause
    exit /b 1
)

echo Found application: %APP_PATH%
echo Current directory: %CD%
echo.

REM Create a log file to track execution
set LOG_FILE=%~dp0app-run-log.txt
echo [%DATE% %TIME%] Attempting to run PosApp.exe > "%LOG_FILE%"
echo Application path: %APP_PATH% >> "%LOG_FILE%"
echo Working directory: %CD% >> "%LOG_FILE%"
echo. >> "%LOG_FILE%"

REM Check for Visual C++ Redistributable
echo Checking for Visual C++ Redistributable...
reg query "HKLM\SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes\x86" >nul 2>&1
if %ERRORLEVEL% EQU 0 (
    echo [OK] Visual C++ Redistributable found >> "%LOG_FILE%"
    echo [OK] Visual C++ Redistributable appears to be installed
) else (
    reg query "HKLM\SOFTWARE\WOW6432Node\Microsoft\VisualStudio\14.0\VC\Runtimes\x86" >nul 2>&1
    if %ERRORLEVEL% EQU 0 (
        echo [OK] Visual C++ Redistributable found >> "%LOG_FILE%"
        echo [OK] Visual C++ Redistributable appears to be installed
    ) else (
        echo [WARNING] Visual C++ Redistributable not found >> "%LOG_FILE%"
        echo [WARNING] Visual C++ Redistributable may not be installed
        echo.
        echo WARNING: Visual C++ Redistributable 2015-2022 (x86) may not be installed!
        echo The application may not run without it.
        echo Download: https://aka.ms/vs/17/release/vc_redist.x86.exe
        echo.
    )
)

echo.
echo Running application...
echo If the application doesn't start, check the following files:
echo - pos-app.log (in the application folder)
echo - app-run-log.txt (in this folder)
echo.

REM Run the application and capture any output
"%APP_PATH%" 2>&1 | tee -a "%LOG_FILE%"

REM Check if application exited
if %ERRORLEVEL% NEQ 0 (
    echo. >> "%LOG_FILE%"
    echo [ERROR] Application exited with error code: %ERRORLEVEL% >> "%LOG_FILE%"
    echo.
    echo Application exited with error code: %ERRORLEVEL%
    echo Check pos-app.log and app-run-log.txt for details
) else (
    echo. >> "%LOG_FILE%"
    echo [INFO] Application exited normally >> "%LOG_FILE%"
)

echo.
echo Log files created:
echo - app-run-log.txt (in script directory)
if exist "pos-app.log" (
    echo - pos-app.log (in application directory)
) else (
    echo - pos-app.log (NOT FOUND - application may not have started)
)
echo.
pause











