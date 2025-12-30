# Windows 7 32-bit Installer - Complete Guide

## Overview

This installer includes **ALL dependencies** needed to run the POS Application on Windows 7 32-bit:

✅ **POS Application** - Your application files  
✅ **.NET 6.0 Runtime** - Included (self-contained build)  
✅ **Visual C++ Redistributable** - Auto-installs if needed  

## Quick Start

### Step 1: Build the Application

Run:
```batch
CREATE-INSTALLER.bat
```

Or manually:
```batch
build-installer-x86.bat
```

### Step 2: Download Visual C++ Redistributable (Optional but Recommended)

**To make installation faster and offline-capable:**

1. Download: https://aka.ms/vs/17/release/vc_redist.x86.exe
2. Place `vc_redist.x86.exe` in the **same folder** as `setup-x86.iss`
3. The installer will include it automatically

**If you skip this step:**
- The installer will still work
- Users will need to install Visual C++ Redistributable manually
- The installer will show a download link

### Step 3: Create the Installer

1. **Install Inno Setup** (if not already installed)
   - Download: https://jrsoftware.org/isdl.php
   - Install Inno Setup 6 or later

2. **Open Inno Setup Compiler**

3. **Open the script:**
   - File → Open
   - Select `setup-x86.iss`

4. **Build the installer:**
   - Build → Compile (or press F9)
   - The installer will be created in the `installer` folder

### Step 4: Distribute

The installer file will be:
```
installer\PosAppSetup-x86.exe
```

**Just distribute this ONE file to Windows 7 users!**

---

## What's Included

### 1. Application Files
- All application DLLs
- Configuration files
- Everything needed to run the app

### 2. .NET 6.0 Runtime (Self-Contained)
- **No separate .NET installation needed!**
- All .NET runtime files included
- Works on Windows 7 without .NET pre-installed

### 3. Visual C++ Redistributable
- **Automatically installed** if not already present
- Required for SQLite native libraries
- Only installs if needed (checks registry first)

---

## Installation Process

When users run `PosAppSetup-x86.exe`:

1. **Welcome screen** - Standard installer wizard
2. **Installation location** - Defaults to user's AppData folder
3. **Installation** - Copies all files
4. **Visual C++ Redistributable** - Auto-installs if needed (silent install)
5. **Desktop shortcut** - Optional (user can choose)
6. **Launch application** - Optional (user can choose)

**Total time:** ~2-5 minutes (depending on system speed)

---

## Requirements

### For Building the Installer:
- Windows 10/11 (development machine)
- .NET 6.0 SDK
- Inno Setup 6 or later

### For Running on Windows 7:
- Windows 7 Service Pack 1 (32-bit or 64-bit)
- **That's it!** Everything else is included in the installer

---

## Troubleshooting

### Installer won't build

**Error: "File not found"**
- Make sure you ran `build-installer-x86.bat` first
- Check that `PosApp\bin\Release\net6.0-windows\publish` exists

**Error: "VCRedist not found"**
- This is OK! The installer will work without it
- Users will need to install VCRedist manually
- To include it: Download `vc_redist.x86.exe` and place it next to `setup-x86.iss`

### Application won't run after installation

**Check Visual C++ Redistributable:**
1. Control Panel → Programs → Programs and Features
2. Look for "Microsoft Visual C++ 2015-2022 Redistributable (x86)"
3. If not found, download and install: https://aka.ms/vs/17/release/vc_redist.x86.exe

**Check Windows 7 SP1:**
- Control Panel → System
- Should show "Service Pack 1"

---

## File Sizes

- **Installer:** ~50-80 MB (includes .NET runtime)
- **Installed size:** ~100-150 MB (after installation)

---

## Distribution Options

### Option 1: Direct Distribution
- Send `PosAppSetup-x86.exe` to users
- They run it and everything installs

### Option 2: Network Share
- Place installer on network share
- Users run from network location

### Option 3: USB Drive
- Copy installer to USB drive
- Users run from USB (or copy to their PC first)

---

## Customization

Edit `setup-x86.iss` to customize:

- **App Name:** Change `MyAppName`
- **Version:** Change `MyAppVersion`
- **Publisher:** Change `MyAppPublisher`
- **Install Location:** Change `DefaultDirName`
- **Icon:** Add `SetupIconFile` path

---

## Summary

✅ **One installer file** - `PosAppSetup-x86.exe`  
✅ **All dependencies included** - .NET runtime + VCRedist  
✅ **Works on Windows 7** - 32-bit and 64-bit  
✅ **No manual steps** - Everything installs automatically  
✅ **Ready to deploy** - Just distribute the installer!










