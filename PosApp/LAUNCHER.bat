@echo off
REM Launcher for single-file build
REM This sets the extraction directory before running the app

REM Set extraction directory to current directory
REM This tells .NET where to extract native libraries BEFORE the process starts
set DOTNET_BUNDLE_EXTRACT_BASE_DIR=%~dp0.net

REM Run the application
"%~dp0PosApp.exe"

REM If the app exits, pause so user can see any error messages
if %ERRORLEVEL% NEQ 0 (
    echo.
    echo Application exited with error code: %ERRORLEVEL%
    pause
)

