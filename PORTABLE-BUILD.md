# Portable Executable Build Guide

This guide explains how to create a portable (single-file) executable for Windows 7 32-bit systems.

## What is a Portable Executable?

A portable executable is a single `.exe` file that:
- Contains all application files and dependencies
- Includes .NET runtime (self-contained)
- Can be copied to any Windows 7 32-bit system and run directly
- **No installation required!**
- Just double-click to run

## Building the Portable Executable

### Step 1: Run the Build Script

```batch
build-portable-x86.bat
```

This will:
- Clean previous builds
- Restore NuGet packages
- Create a single-file portable executable
- Output to: `PosApp\bin\Release\net6.0-windows\portable\PosApp.exe`

### Step 2: Find Your Portable Executable

After building, the portable executable will be at:
```
PosApp\bin\Release\net6.0-windows\portable\PosApp.exe
```

**File size:** Approximately 80-120 MB (includes .NET runtime)

## Using the Portable Executable

### On Windows 7 32-bit:

1. **Copy** `PosApp.exe` to any folder on the target system
2. **Ensure** Visual C++ Redistributable 2015-2022 (x86) is installed
   - Download: https://aka.ms/vs/17/release/vc_redist.x86.exe
3. **Double-click** `PosApp.exe` to run
4. **No installation needed!**

### First Run:

- The application will create a database file (`pos.db`) in the same folder as `PosApp.exe`
- All data is stored locally in the same directory
- You can move the entire folder to another location and it will still work

## Requirements

### System Requirements:
- **Windows 7 SP1** (32-bit or 64-bit)
- **Visual C++ Redistributable 2015-2022 (x86)** - **REQUIRED**
  - Download: https://aka.ms/vs/17/release/vc_redist.x86.exe
- **Disk Space:** ~150 MB for the executable

### What's Included:
- ✅ .NET 6.0 runtime (self-contained)
- ✅ All application DLLs
- ✅ SQLite native libraries
- ✅ WPF runtime components

### What's NOT Included:
- ❌ Visual C++ Redistributable (must be installed separately)
- ❌ Windows Updates (should be installed on the system)

## Advantages of Portable Version

1. **No Installation:** Just copy and run
2. **Portable:** Move to any folder or USB drive
3. **Self-Contained:** Includes .NET runtime
4. **Easy Distribution:** Single file to distribute
5. **No Registry Changes:** Doesn't modify Windows registry
6. **Easy Uninstall:** Just delete the file

## Disadvantages

1. **Larger File Size:** ~80-120 MB (includes .NET runtime)
2. **Slower Startup:** First launch may be slightly slower
3. **Still Needs VC++ Redistributable:** Must be installed separately

## Distribution

### For End Users:

1. Build the portable executable using `build-portable-x86.bat`
2. Copy `PosApp.exe` to a USB drive or network share
3. Provide instructions to install Visual C++ Redistributable
4. Users can copy `PosApp.exe` anywhere and run it

### Recommended Distribution Package:

Create a ZIP file containing:
- `PosApp.exe` (portable executable)
- `README.txt` (instructions)
- Link to Visual C++ Redistributable download

## Troubleshooting

### Application won't start:

1. **Check Visual C++ Redistributable:**
   - Must have Visual C++ 2015-2022 Redistributable (x86) installed
   - Download: https://aka.ms/vs/17/release/vc_redist.x86.exe

2. **Check Windows 7 SP1:**
   - Ensure Service Pack 1 is installed

3. **Check Windows Updates:**
   - Install all critical updates, especially KB2999226

4. **Run from Command Prompt:**
   - Open Command Prompt in the folder with `PosApp.exe`
   - Run: `PosApp.exe`
   - Check for error messages

### Error: "Application failed to initialize"

- Install Visual C++ Redistributable 2015-2022 (x86)

### Error: "Missing DLL"

- Install Visual C++ Redistributable 2015-2022 (x86)
- Ensure Windows Updates are installed

## Comparison: Installer vs Portable

| Feature | Installer | Portable |
|---------|-----------|----------|
| Installation Required | Yes | No |
| File Size | ~80-120 MB | ~80-120 MB |
| Registry Changes | Yes | No |
| Start Menu Shortcuts | Yes | No |
| Easy to Move | No | Yes |
| Distribution | Single installer | Single exe |
| Uninstall | Via Control Panel | Delete file |

## Notes

- The portable executable is larger because it includes the .NET runtime
- First launch may take a few seconds to extract embedded files
- Database file (`pos.db`) is created in the same folder as the executable
- You can create shortcuts manually if needed
- Works on both 32-bit and 64-bit Windows 7+ systems

