# Windows 7 32-bit Dependencies Guide

This document lists all required dependencies for running the POS Application on Windows 7 32-bit systems.

## Required Dependencies (Install in Order)

### 1. Windows 7 Service Pack 1 (SP1)
**Status:** Usually pre-installed, but verify
- **Check:** Control Panel → System → Check Windows version
- **Download:** https://www.microsoft.com/en-us/download/details.aspx?id=5842
- **Why:** Required for .NET 6.0 and modern applications

### 2. Windows Updates (Critical)
**Status:** Must be installed
- **KB2533623** - Platform Update for Windows 7
- **KB2670838** - Platform Update (DirectX 11.1)
- **KB2999226** - Universal C Runtime (2015-2019)
- **Why:** Required for .NET 6.0 runtime

**To install:**
1. Open Windows Update
2. Install all critical updates
3. Or download from: https://support.microsoft.com/en-us/topic/update-for-visual-c-2013-and-visual-c-2015-2017-2019-and-2022-redistributable-57b5b2cd-e430-b930-7972-748318bf13aa

### 3. Visual C++ Redistributable 2015-2022 (x86) - **REQUIRED**
**Status:** MUST BE INSTALLED
- **Download:** https://aka.ms/vs/17/release/vc_redist.x86.exe
- **Direct Link:** https://aka.ms/vs/17/release/vc_redist.x86.exe
- **Version:** 2015-2022 (v14.40 or later)
- **Why:** Required for SQLite native libraries (e_sqlite3.dll) to work
- **Critical:** Without this, the application will NOT run

**Installation:**
1. Download `vc_redist.x86.exe`
2. Run as Administrator
3. Follow installation wizard
4. Restart computer if prompted

### 4. .NET 6.0 Desktop Runtime (x86) - **OPTIONAL if using self-contained build**
**Status:** Usually NOT needed (self-contained build includes it)
- **Download:** https://dotnet.microsoft.com/download/dotnet/6.0
- **Select:** ".NET Desktop Runtime 6.0.x (x86)"
- **Why:** Only needed if the build is NOT self-contained
- **Note:** Our installer uses self-contained build, so this is usually NOT required

## Installation Order (Recommended)

1. **Windows 7 SP1** (if not installed)
2. **Windows Updates** (all critical updates)
3. **Visual C++ Redistributable 2015-2022 (x86)** ← **MOST IMPORTANT**
4. Install POS Application

## Quick Installation Script

Save this as `install-dependencies.bat` and run as Administrator:

```batch
@echo off
echo Installing required dependencies for POS Application on Windows 7...
echo.

echo Step 1: Checking Windows 7 SP1...
systeminfo | findstr /C:"OS Version" | findstr /C:"Service Pack 1"
if %ERRORLEVEL% NEQ 0 (
    echo WARNING: Windows 7 SP1 may not be installed!
    echo Please install Service Pack 1 first.
    pause
)

echo.
echo Step 2: Downloading Visual C++ Redistributable...
echo This is REQUIRED for the application to work.
echo.
echo Download URL: https://aka.ms/vs/17/release/vc_redist.x86.exe
echo.
start https://aka.ms/vs/17/release/vc_redist.x86.exe
echo.
echo Please install the Visual C++ Redistributable, then press any key to continue...
pause

echo.
echo Step 3: Verifying Visual C++ Redistributable installation...
reg query "HKLM\SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes\x86" >nul 2>&1
if %ERRORLEVEL% EQU 0 (
    echo [OK] Visual C++ Redistributable is installed.
) else (
    reg query "HKLM\SOFTWARE\WOW6432Node\Microsoft\VisualStudio\14.0\VC\Runtimes\x86" >nul 2>&1
    if %ERRORLEVEL% EQU 0 (
        echo [OK] Visual C++ Redistributable is installed.
    ) else (
        echo [ERROR] Visual C++ Redistributable is NOT installed!
        echo The application will NOT work without it.
    )
)

echo.
echo Dependency check complete!
pause
```

## Troubleshooting

### Application won't start
1. **Check Visual C++ Redistributable:**
   - Open Control Panel → Programs → Programs and Features
   - Look for "Microsoft Visual C++ 2015-2022 Redistributable (x86)"
   - If not found, install it from the link above

2. **Check Windows Updates:**
   - Ensure all critical updates are installed
   - Especially KB2999226 (Universal C Runtime)

3. **Check .NET Runtime (if not self-contained):**
   - Download .NET 6.0 Desktop Runtime (x86)
   - Install if missing

### Error Messages

**"The application failed to initialize properly"**
- Install Visual C++ Redistributable 2015-2022 (x86)

**"Missing DLL: e_sqlite3.dll"**
- Install Visual C++ Redistributable 2015-2022 (x86)

**"This application requires .NET Framework"**
- If using self-contained build, this shouldn't happen
- If it does, install .NET 6.0 Desktop Runtime (x86)

## Minimum System Requirements

- **OS:** Windows 7 SP1 (32-bit or 64-bit)
- **RAM:** 2 GB minimum (4 GB recommended)
- **Disk Space:** 500 MB for application + dependencies
- **Required:** Visual C++ Redistributable 2015-2022 (x86)

## Summary

**The ONLY dependency you MUST install manually is:**
- **Visual C++ Redistributable 2015-2022 (x86)**
- Download: https://aka.ms/vs/17/release/vc_redist.x86.exe

Everything else (including .NET runtime) should be included in the self-contained build.

