@echo off
echo Checking POS Application Installation...
echo.

REM Check installation directory
set INSTALL_DIR=%LOCALAPPDATA%\POS Application
echo Installation directory: %INSTALL_DIR%

if not exist "%INSTALL_DIR%" (
    echo ERROR: Installation directory does not exist!
    echo Expected: %INSTALL_DIR%
    pause
    exit /b 1
)

echo Installation directory exists.
echo.

REM Check for executable
set EXE_PATH=%INSTALL_DIR%\PosApp.exe
echo Executable path: %EXE_PATH%

if not exist "%EXE_PATH%" (
    echo ERROR: PosApp.exe not found!
    echo.
    echo Files in installation directory:
    dir "%INSTALL_DIR%" /b
    pause
    exit /b 1
)

echo Executable found.
echo.

REM Check for required DLLs
echo Checking for required files...
if exist "%INSTALL_DIR%\PosApp.dll" (
    echo [OK] PosApp.dll found
) else (
    echo [MISSING] PosApp.dll not found
)

if exist "%INSTALL_DIR%\Microsoft.Data.Sqlite.dll" (
    echo [OK] Microsoft.Data.Sqlite.dll found
) else (
    echo [MISSING] Microsoft.Data.Sqlite.dll not found
)

if exist "%INSTALL_DIR%\SQLitePCLRaw.core.dll" (
    echo [OK] SQLitePCLRaw.core.dll found
) else (
    echo [MISSING] SQLitePCLRaw.core.dll not found
)

echo.
echo Attempting to run the application...
echo If it fails, check the error message below.
echo.
cd /d "%INSTALL_DIR%"
"%EXE_PATH%"

if %ERRORLEVEL% NEQ 0 (
    echo.
    echo Application exited with error code: %ERRORLEVEL%
    echo.
    echo Common issues:
    echo 1. Missing .NET runtime (should be included in self-contained build)
    echo 2. Missing Visual C++ Redistributable
    echo 3. Corrupted installation
    echo.
    echo Try running from command prompt to see detailed error:
    echo cd "%INSTALL_DIR%"
    echo PosApp.exe
)

pause

