@echo off
rem Builds Tweakium.exe as a single file (the whole tool is embedded in it).
rem Uses the C# compiler that ships with Windows. Nothing is downloaded.
rem The .exe is created in the repository root (parent folder).
setlocal
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Build-Exe.ps1"
if errorlevel 1 (
    echo.
    echo The build failed.
)
echo.
pause
