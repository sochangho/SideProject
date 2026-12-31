@echo off
setlocal
set "EXE_PATH=%~dp0..\DataGeneratorGUI\Build\DataGeneratorGUI.exe"

if not exist "%EXE_PATH%" (
    echo [ERROR] DataGeneratorGUI.exe was not found:
    echo "%EXE_PATH%"
    pause
    exit /b 1
)

start "" "%EXE_PATH%" %*
exit /b 0
