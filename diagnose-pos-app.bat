@echo off
echo ========================================
echo POS Application Diagnostic Tool
echo ========================================
echo.

set LOG_FILE=diagnostic-log.txt
echo Diagnostic run: %DATE% %TIME% > "%LOG_FILE%"
echo. >> "%LOG_FILE%"

REM Check current directory
echo Current directory: %CD%
echo Current directory: %CD% >> "%LOG_FILE%"
echo. >> "%LOG_FILE%"

REM Check if PosApp.exe exists
echo Checking for PosApp.exe...
if exist "PosApp.exe" (
    echo [OK] PosApp.exe found in current directory
    echo [OK] PosApp.exe found >> "%LOG_FILE%"
    set APP_EXE=PosApp.exe
) else (
    echo [ERROR] PosApp.exe NOT found in current directory
    echo [ERROR] PosApp.exe NOT found >> "%LOG_FILE%"
    echo.
    echo Please run this script from the folder containing PosApp.exe
    pause
    exit /b 1
)

REM Check file size
for %%A in ("%APP_EXE%") do (
    echo File size: %%~zA bytes
    echo File size: %%~zA bytes >> "%LOG_FILE%"
)

REM Check for required DLLs
echo.
echo Checking for required files...
echo Checking for required files... >> "%LOG_FILE%"

if exist "PosApp.dll" (
    echo [OK] PosApp.dll found
    echo [OK] PosApp.dll found >> "%LOG_FILE%"
) else (
    echo [MISSING] PosApp.dll not found
    echo [MISSING] PosApp.dll not found >> "%LOG_FILE%"
)

if exist "Microsoft.Data.Sqlite.dll" (
    echo [OK] Microsoft.Data.Sqlite.dll found
    echo [OK] Microsoft.Data.Sqlite.dll found >> "%LOG_FILE%"
) else (
    echo [MISSING] Microsoft.Data.Sqlite.dll not found
    echo [MISSING] Microsoft.Data.Sqlite.dll not found >> "%LOG_FILE%"
)

if exist "runtimes\win-x86\native\e_sqlite3.dll" (
    echo [OK] SQLite native library found
    echo [OK] SQLite native library found >> "%LOG_FILE%"
) else (
    echo [MISSING] SQLite native library not found
    echo [MISSING] SQLite native library not found >> "%LOG_FILE%"
)

REM Check Visual C++ Redistributable
echo.
echo Checking Visual C++ Redistributable...
echo Checking Visual C++ Redistributable... >> "%LOG_FILE%"

reg query "HKLM\SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes\x86" >nul 2>&1
if %ERRORLEVEL% EQU 0 (
    echo [OK] Visual C++ Redistributable 2015-2022 (x86) is installed
    echo [OK] Visual C++ Redistributable found >> "%LOG_FILE%"
) else (
    reg query "HKLM\SOFTWARE\WOW6432Node\Microsoft\VisualStudio\14.0\VC\Runtimes\x86" >nul 2>&1
    if %ERRORLEVEL% EQU 0 (
        echo [OK] Visual C++ Redistributable 2015-2022 (x86) is installed
        echo [OK] Visual C++ Redistributable found >> "%LOG_FILE%"
    ) else (
        echo [MISSING] Visual C++ Redistributable 2015-2022 (x86) is NOT installed
        echo [MISSING] Visual C++ Redistributable NOT found >> "%LOG_FILE%"
        echo.
        echo CRITICAL: Visual C++ Redistributable is required!
        echo Download: https://aka.ms/vs/17/release/vc_redist.x86.exe
    )
)

REM Check Windows version
echo.
echo Checking Windows version...
echo Checking Windows version... >> "%LOG_FILE%"
ver >> "%LOG_FILE%"
systeminfo | findstr /C:"OS Name" | findstr /C:"Windows 7" >nul 2>&1
if %ERRORLEVEL% EQU 0 (
    echo [OK] Windows 7 detected
    echo [OK] Windows 7 detected >> "%LOG_FILE%"
) else (
    echo [INFO] Windows version:
    systeminfo | findstr /C:"OS Name"
)

REM Try to run the application and capture output
echo.
echo ========================================
echo Attempting to run PosApp.exe...
echo ========================================
echo.
echo Attempting to run application... >> "%LOG_FILE%"
echo. >> "%LOG_FILE%"

REM Try running from command line to see errors
echo Running: %APP_EXE%
echo Running: %APP_EXE% >> "%LOG_FILE%"
echo. >> "%LOG_FILE%"

"%APP_EXE%" 2>&1 | tee -a "%LOG_FILE%"

set APP_EXIT_CODE=%ERRORLEVEL%
echo. >> "%LOG_FILE%"
echo Application exit code: %APP_EXIT_CODE% >> "%LOG_FILE%"

if %APP_EXIT_CODE% NEQ 0 (
    echo.
    echo [ERROR] Application exited with code: %APP_EXIT_CODE%
    echo.
    echo Check the diagnostic-log.txt file for details.
) else (
    echo.
    echo Application appears to have run (exit code 0)
)

REM Check if log file was created
echo.
echo Checking for application log file...
if exist "pos-app.log" (
    echo [OK] pos-app.log file was created
    echo [OK] pos-app.log file was created >> "%LOG_FILE%"
    echo.
    echo Contents of pos-app.log:
    echo ========================================
    type "pos-app.log"
    echo ========================================
) else (
    echo [WARNING] pos-app.log file was NOT created
    echo [WARNING] pos-app.log file was NOT created >> "%LOG_FILE%"
    echo.
    echo This means the application may not have started at all,
    echo or crashed before logging could begin.
)

echo.
echo ========================================
echo Diagnostic complete!
echo ========================================
echo.
echo Check these files for details:
echo - diagnostic-log.txt (this file)
if exist "pos-app.log" (
    echo - pos-app.log (application log)
)
echo.
pause











