@echo off
echo Quick Publish - Creating deployment package...
echo.

REM Publish as self-contained
dotnet publish PosApp/PosApp.csproj ^
    --configuration Release ^
    --runtime win-x64 ^
    --self-contained true ^
    --output "publish" ^
    /p:PublishSingleFile=false

if %ERRORLEVEL% EQU 0 (
    echo.
    echo ========================================
    echo Publish completed successfully!
    echo ========================================
    echo.
    echo Files are in the 'publish' folder.
    echo You can distribute this entire folder to users.
    echo.
    echo To create an installer, use build-installer.bat
    echo and then compile setup.iss with Inno Setup.
    echo.
) else (
    echo.
    echo Publish failed!
    echo.
)

pause

