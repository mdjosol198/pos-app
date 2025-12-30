@echo off
echo Installing Visual C++ Redistributable (x86)...
echo.
echo This is required for SQLite native libraries to work.
echo.

REM Check if already installed
reg query "HKLM\SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes\x86" >nul 2>&1
if %ERRORLEVEL% EQU 0 (
    echo Visual C++ Redistributable appears to be already installed.
    pause
    exit /b 0
)

reg query "HKLM\SOFTWARE\WOW6432Node\Microsoft\VisualStudio\14.0\VC\Runtimes\x86" >nul 2>&1
if %ERRORLEVEL% EQU 0 (
    echo Visual C++ Redistributable appears to be already installed.
    pause
    exit /b 0
)

echo Visual C++ Redistributable not found.
echo.
echo Please download and install from:
echo https://aka.ms/vs/17/release/vc_redist.x86.exe
echo.
echo Or for .NET 6.0 compatibility:
echo https://aka.ms/vs/17/release/vc_redist.x86.exe
echo.
start https://aka.ms/vs/17/release/vc_redist.x86.exe
pause

