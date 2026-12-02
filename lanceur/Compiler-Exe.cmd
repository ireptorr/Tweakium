@echo off
rem Fabrique Tweakium.exe en un seul fichier (tout l'outil est integre dedans).
rem Utilise le compilateur C# fourni avec Windows. Rien n'est telecharge.
rem Le .exe est cree dans le dossier de Tweakium (dossier parent).
setlocal
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Construire-Exe.ps1"
if errorlevel 1 (
    echo.
    echo La fabrication a echoue.
)
echo.
pause
