@echo off
echo Opening POS Application log file...
echo.

set LOG_FILE=pos-app.log

REM Check if log file exists in current directory
if exist "%LOG_FILE%" (
    echo Found log file: %CD%\%LOG_FILE%
    echo.
    echo ========================================
    echo LOG FILE CONTENTS:
    echo ========================================
    echo.
    type "%LOG_FILE%"
    echo.
    echo ========================================
    echo.
    echo Opening log file in Notepad...
    notepad "%LOG_FILE%"
) else (
    REM Check in portable folder
    if exist "PosApp\bin\Release\net6.0-windows\portable\%LOG_FILE%" (
        echo Found log file in portable folder
        echo.
        type "PosApp\bin\Release\net6.0-windows\portable\%LOG_FILE%"
        echo.
        notepad "PosApp\bin\Release\net6.0-windows\portable\%LOG_FILE%"
    ) else (
        echo Log file not found!
        echo.
        echo The log file should be named: %LOG_FILE%
        echo It should be in the same folder as PosApp.exe
        echo.
        echo If the application hasn't run yet, there won't be a log file.
        echo Try running PosApp.exe first, then check for the log file.
    )
)

pause











