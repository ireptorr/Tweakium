@echo off
title Tweakium (SIMULATION : rien n est modifie)
rem Demande les droits administrateur si besoin, puis lance l'outil via Demarrer.ps1.
net session >nul 2>&1
if errorlevel 1 (
    powershell.exe -NoProfile -Command "Start-Process -FilePath '%~f0' -Verb RunAs"
    exit /b
)
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -STA -File "%~dp0Demarrer.ps1" -Simulation
if errorlevel 1 (
    echo.
    echo Une erreur est survenue. Detail dans : %~dp0dernier-lancement.txt
    pause
)
