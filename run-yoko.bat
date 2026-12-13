@echo off
setlocal
set "ROOT=%~dp0"
set "EXE=%ROOT%win\.build\DeskLoaf.exe"
if not exist "%EXE%" (
    powershell -ExecutionPolicy Bypass -File "%ROOT%win\build.ps1"
    if errorlevel 1 (
        pause
        exit /b 1
    )
)
start "" "%EXE%"
