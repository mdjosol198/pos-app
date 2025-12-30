# POS Application Deployment Guide

This guide explains how to create an installer for the POS Application, including support for Windows 7 and 32-bit systems.

## Prerequisites

1. **.NET 8 SDK** - For modern Windows builds (Windows 10+)
2. **.NET 6 SDK** - For Windows 7 / 32-bit builds (download from https://dotnet.microsoft.com/download/dotnet/6.0)
3. **Inno Setup** - Download and install from: https://jrsoftware.org/isdl.php

## Building for Different Platforms

### For Windows 10+ (64-bit) - .NET 8.0

Run the standard build script:
```batch
build-installer.bat
```

This will:
- Clean previous builds
- Publish the application as self-contained (includes .NET 8.0 runtime)
- Output files to `PosApp\bin\Release\net8.0-windows\publish`
- Create installer: `PosAppSetup-x64.exe`

**Requirements:**
- Windows 10 or later
- 64-bit system

### For Windows 7 / 32-bit - .NET 6.0

Run the Windows 7 / 32-bit build script:
```batch
build-installer-x86.bat
```

This will:
- Clean previous builds
- Publish the application as self-contained (includes .NET 6.0 runtime)
- Uses `PosApp.Win7.csproj` project file (targets .NET 6.0)
- Output files to `PosApp\bin\Release\net6.0-windows\publish`
- Create installer: `PosAppSetup-x86.exe`

**Requirements:**
- Windows 7 SP1 or later
- 32-bit or 64-bit system (installs 32-bit version)
- **.NET 6.0 SDK must be installed** (download from https://dotnet.microsoft.com/download/dotnet/6.0)

**Note:** This build uses a separate project file (`PosApp.Win7.csproj`) that targets .NET 6.0 for Windows 7 compatibility.

## Creating the Installer

### For Windows 10+ (64-bit)

1. Run `build-installer.bat`
2. Open **Inno Setup Compiler**
3. Open the file `setup.iss` from the project root
4. Click **Build** → **Compile** (or press F9)
5. The installer will be created in the `installer` folder as `PosAppSetup-x64.exe`

### For Windows 7 / 32-bit

1. Run `build-installer-x86.bat`
2. Open **Inno Setup Compiler**
3. Open the file `setup-x86.iss` from the project root
4. Click **Build** → **Compile** (or press F9)
5. The installer will be created in the `installer` folder as `PosAppSetup-x86.exe`

## Distribution

### Modern Systems (Windows 10+)
- Distribute `PosAppSetup-x64.exe` for 64-bit Windows 10+ systems
- No .NET installation required (self-contained)

### Legacy Systems (Windows 7)
- Distribute `PosAppSetup-x86.exe` for Windows 7 or 32-bit systems
- Works on both 32-bit and 64-bit Windows 7+
- No .NET installation required (self-contained)

## Method 2: Manual Publishing (Alternative)

### For Windows 10+ (64-bit):
```batch
dotnet publish PosApp/PosApp.csproj --configuration Release --runtime win-x64 --self-contained true --output "publish"
```

### For Windows 7 / 32-bit:
```batch
dotnet publish PosApp/PosApp.Win7.csproj --configuration Release --runtime win-x86 --self-contained true --output "publish"
```

**Note:** Use `PosApp.Win7.csproj` for Windows 7 builds as it targets .NET 6.0.

Then distribute the entire `publish` folder. Users can run `PosApp.exe` directly.

## Customizing the Installer

Edit the appropriate `.iss` file to customize:
- **AppName**: Change application name
- **AppVersion**: Update version number
- **AppPublisher**: Your company name
- **DefaultDirName**: Installation directory
- **SetupIconFile**: Add an icon file path

## System Requirements

### Modern Version (.NET 8.0)
- **Windows 10 or later** (64-bit)
- **No .NET installation required** (self-contained deployment includes runtime)

### Legacy Version (.NET 6.0)
- **Windows 7 SP1 or later** (32-bit or 64-bit)
- **No .NET installation required** (self-contained deployment includes runtime)

## Notes

- The database file (`pos.db`) will be created automatically on first run in the application directory
- User data is stored in the local database file
- The installer includes all SQLite dependencies
- For Windows 7 support, use the x86 build script and installer
- The x86 installer will work on both 32-bit and 64-bit Windows 7+ systems

