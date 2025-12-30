@echo off
echo ========================================
echo POS Application - Dependency Installer
echo For Windows 7 32-bit Systems
echo ========================================
echo.

REM Check if running as administrator
net session >nul 2>&1
if %ERRORLEVEL% NEQ 0 (
    echo ERROR: This script must be run as Administrator!
    echo.
    echo Right-click this file and select "Run as administrator"
    pause
    exit /b 1
)

echo Step 1: Checking Windows 7 SP1...
echo.
systeminfo | findstr /C:"OS Version" | findstr /C:"Service Pack 1" >nul 2>&1
if %ERRORLEVEL% EQU 0 (
    echo [OK] Windows 7 Service Pack 1 is installed.
) else (
    echo [WARNING] Windows 7 Service Pack 1 may not be installed!
    echo Please ensure Service Pack 1 is installed for the application to work.
    echo Download: https://www.microsoft.com/en-us/download/details.aspx?id=5842
)
echo.

echo Step 2: Checking Visual C++ Redistributable...
echo.
reg query "HKLM\SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes\x86" >nul 2>&1
if %ERRORLEVEL% EQU 0 (
    echo [OK] Visual C++ Redistributable 2015-2022 (x86) is installed.
    set VCREDIST_INSTALLED=1
) else (
    reg query "HKLM\SOFTWARE\WOW6432Node\Microsoft\VisualStudio\14.0\VC\Runtimes\x86" >nul 2>&1
    if %ERRORLEVEL% EQU 0 (
        echo [OK] Visual C++ Redistributable 2015-2022 (x86) is installed.
        set VCREDIST_INSTALLED=1
    ) else (
        echo [MISSING] Visual C++ Redistributable 2015-2022 (x86) is NOT installed!
        echo.
        echo This is REQUIRED for the application to work.
        echo.
        set VCREDIST_INSTALLED=0
    )
)
echo.

if %VCREDIST_INSTALLED%==0 (
    echo ========================================
    echo ACTION REQUIRED
    echo ========================================
    echo.
    echo Visual C++ Redistributable must be installed.
    echo.
    echo Download URL: https://aka.ms/vs/17/release/vc_redist.x86.exe
    echo.
    echo Would you like to open the download page now? (Y/N)
    set /p DOWNLOAD="> "
    if /i "%DOWNLOAD%"=="Y" (
        start https://aka.ms/vs/17/release/vc_redist.x86.exe
        echo.
        echo Download page opened in your browser.
        echo Please download and install vc_redist.x86.exe
        echo.
    )
    echo.
    echo After installing Visual C++ Redistributable, run this script again to verify.
    pause
    exit /b 1
)

echo Step 3: Checking Windows Updates...
echo.
echo Please ensure the following updates are installed:
echo - KB2533623 (Platform Update)
echo - KB2670838 (Platform Update)
echo - KB2999226 (Universal C Runtime)
echo.
echo You can check Windows Update in Control Panel.
echo.

echo ========================================
echo Dependency Check Complete
echo ========================================
echo.
echo All required dependencies appear to be installed.
echo You can now install and run the POS Application.
echo.
pause











