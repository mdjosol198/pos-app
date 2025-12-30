# Windows 7 Single-File Build Fix

## The Problem

On Windows 7, single-file .NET builds have a critical issue: the .NET runtime's native libraries (needed for `System.Threading.TimerQueue`, `DateTime`, etc.) are not extracted before they're needed. This causes errors like:

```
The type initializer for 'System.Threading.TimerQueue' threw an exception.
```

This happens because:
1. SQLite uses timers internally
2. `TimerQueue` requires .NET runtime native libraries
3. These libraries aren't extracted in time on Windows 7

## The Solution

The most reliable solution is to set the `DOTNET_BUNDLE_EXTRACT_BASE_DIR` environment variable **BEFORE** the process starts. This ensures extraction happens immediately.

### Option 1: Use the Launcher (Recommended)

A `LAUNCHER.bat` file has been created that sets the environment variable and runs the app:

1. Copy both `PosApp.exe` and `LAUNCHER.bat` to your Windows 7 system
2. Run `LAUNCHER.bat` instead of `PosApp.exe` directly

### Option 2: Manual Environment Variable

Set the environment variable manually before running:

```batch
set DOTNET_BUNDLE_EXTRACT_BASE_DIR=C:\path\to\app\.net
PosApp.exe
```

### Option 3: Code-Based Extraction (Current Implementation)

The application now includes:
- **ModuleInitializer**: Runs before any other code to force extraction
- **ExtractionHelper**: Forces extraction of all native libraries
- **Extended waits**: Gives extraction time to complete on Windows 7

However, this may still not be fast enough for `TimerQueue` initialization.

## Why This Happens

Single-file builds embed all files (including native libraries) in one executable. On first run, these files are extracted to a temporary directory. On Windows 7, this extraction process is slower and may not complete before native libraries are needed.

The `DOTNET_BUNDLE_EXTRACT_BASE_DIR` environment variable tells .NET where to extract files, and setting it before the process starts ensures extraction begins immediately.

## Testing

After rebuilding, test with:
1. The launcher batch file (most reliable)
2. Or set the environment variable manually
3. Check the log file (`pos-app.log`) for extraction status

## Alternative: Folder-Based Build

If single-file continues to have issues, consider using a folder-based portable build instead:
- Set `PublishSingleFile=false` in the build script
- This avoids extraction issues but requires multiple files











