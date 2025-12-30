@echo off
setlocal enabledelayedexpansion
echo ========================================
echo Building POS Application Installer
echo ========================================
echo.

REM Check if Inno Setup is installed
set "INNO_SETUP_PATH="
if exist "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" (
    set "INNO_SETUP_PATH=C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
    goto :found_inno
)
if exist "C:\Program Files\Inno Setup 6\ISCC.exe" (
    set "INNO_SETUP_PATH=C:\Program Files\Inno Setup 6\ISCC.exe"
    goto :found_inno
)
if exist "%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" (
    set "INNO_SETUP_PATH=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
    goto :found_inno
)
if exist "%ProgramFiles%\Inno Setup 6\ISCC.exe" (
    set "INNO_SETUP_PATH=%ProgramFiles%\Inno Setup 6\ISCC.exe"
    goto :found_inno
)
:found_inno

REM Clean previous builds
echo [1/4] Cleaning previous builds...
if exist "PosApp\bin\Release\net8.0-windows\publish" rmdir /s /q "PosApp\bin\Release\net8.0-windows\publish"
dotnet clean PosApp/PosApp.csproj --configuration Release >nul 2>&1

REM Restore packages
echo [2/4] Restoring packages...
dotnet restore PosApp/PosApp.csproj

if %ERRORLEVEL% NEQ 0 (
    echo.
    echo ERROR: Package restore failed!
    pause
    exit /b 1
)

REM Publish the application as self-contained for x64 (64-bit)
echo [3/4] Publishing application for x64 (64-bit) with .NET 8.0...
dotnet publish PosApp/PosApp.csproj ^
    --configuration Release ^
    --runtime win-x64 ^
    --self-contained true ^
    --output "PosApp\bin\Release\net8.0-windows\publish" ^
    /p:PublishSingleFile=false ^
    /p:IncludeNativeLibrariesForSelfExtract=true

if %ERRORLEVEL% NEQ 0 (
    echo.
    echo ERROR: Build failed!
    pause
    exit /b 1
)

REM Check if publish directory exists and has files
if not exist "PosApp\bin\Release\net8.0-windows\publish\PosApp.exe" (
    echo.
    echo ERROR: Published application not found!
    echo Expected: PosApp\bin\Release\net8.0-windows\publish\PosApp.exe
    pause
    exit /b 1
)

echo.
echo Application published successfully!
echo Published files are in: PosApp\bin\Release\net8.0-windows\publish
echo.

REM Create installer directory if it doesn't exist
if not exist "installer" mkdir installer

REM Compile Inno Setup installer
echo [4/4] Compiling installer...
if not "!INNO_SETUP_PATH!"=="" (
    echo Using Inno Setup at: !INNO_SETUP_PATH!
    "!INNO_SETUP_PATH!" "setup.iss"
    
    if !ERRORLEVEL! EQU 0 (
        echo.
        echo ========================================
        echo SUCCESS! Installer created successfully!
        echo ========================================
        echo.
        echo Installer location: installer\PosAppSetup-x64.exe
        echo.
        if exist "installer\PosAppSetup-x64.exe" (
            for %%A in ("installer\PosAppSetup-x64.exe") do (
                echo Installer size: %%~zA bytes
            )
        )
    ) else (
        echo.
        echo ERROR: Inno Setup compilation failed!
        echo Error code: !ERRORLEVEL!
        echo.
        echo Please check the Inno Setup script for errors.
        pause
        exit /b 1
    )
) else (
    echo.
    echo WARNING: Inno Setup not found!
    echo.
    echo To automatically compile the installer:
    echo 1. Install Inno Setup from: https://jrsoftware.org/isdl.php
    echo 2. Run this script again
    echo.
    echo OR manually compile the installer:
    echo 1. Open Inno Setup Compiler
    echo 2. Open setup.iss
    echo 3. Build -> Compile (or press F9)
    echo.
    echo The installer will be created in the 'installer' folder.
    echo.
    pause
    exit /b 0
)

echo.
endlocal
pause

