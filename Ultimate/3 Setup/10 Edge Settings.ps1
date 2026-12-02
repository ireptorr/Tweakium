
# ===== Ajouté par Tweakium =====
# Les fichiers hébergés sur le GitHub de l'auteur d'Ultimate ne sont pas téléchargés :
# l'outil ouvre la page officielle à la place, puis arrête le script.
function Stop-TelechargementNonOfficiel([string]$Fichier, [string]$Nom, [string]$Url) {
    Write-Host ""
    Write-Host "Téléchargement bloqué par Tweakium : $Fichier" -ForegroundColor Yellow
    Write-Host "Ce fichier vient du GitHub de l'auteur d'Ultimate, pas du site officiel." -ForegroundColor Yellow
    if ($Url) {
        Write-Host "Ouverture de la page officielle : $Nom" -ForegroundColor Cyan
        Start-Process explorer.exe $Url
    } else {
        Write-Host "Aucune source officielle connue pour cet outil." -ForegroundColor Yellow
    }
    Write-Host "Le reste de ce script a besoin de ce fichier : il s'arrête ici. Rien d'autre n'a été modifié à cette étape." -ForegroundColor Yellow
    Pause
    exit
}
# ===================================
        # SCRIPT RUN AS ADMIN
        If (!([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]"Administrator"))
        {Start-Process PowerShell.exe -ArgumentList ("-NoProfile -ExecutionPolicy Bypass -File `"{0}`"" -f $PSCommandPath) -Verb RunAs
        Exit}
        $Host.UI.RawUI.WindowTitle = $myInvocation.MyCommand.Definition + " (Administrator)"
        $Host.UI.RawUI.BackgroundColor = "Black"
        $Host.PrivateData.ProgressBackgroundColor = "Black"
        $Host.PrivateData.ProgressForegroundColor = "White"
        Clear-Host

        # SCRIPT CHECK INTERNET
        if (!(Test-Connection -ComputerName "8.8.8.8" -Count 1 -Quiet -ErrorAction SilentlyContinue)) {
        Write-Host "Connexion Internet requise`n" -ForegroundColor Red
        Pause
        exit
        }

        # SCRIPT SILENT
        $progresspreference = 'silentlycontinue'

        Write-Host "1. Edge Settings : optimiser (recommandé par Ultimate)"
        Write-Host "2. Edge Settings : par défaut`n"
        while ($true) {
        $choice = Read-Host " "
        if ($choice -match '^[1-2]$') {
        switch ($choice) {
        1 {

Clear-Host

Write-Host "Edge Settings: Optimize..."

# install ublock origin
cmd /c "reg add `"HKLM\SOFTWARE\Policies\Microsoft\Edge\ExtensionInstallForcelist`" /v `"1`" /t REG_SZ /d `"odfafepnkmbhccpbejgmiehpchacaeak;https://edge.microsoft.com/extensionwebstorebase/v1/crx`" /f >nul 2>&1"

# add edge policies
cmd /c "reg add `"HKLM\SOFTWARE\Policies\Microsoft\Edge`" /v `"HardwareAccelerationModeEnabled`" /t REG_DWORD /d `"0`" /f >nul 2>&1"
cmd /c "reg add `"HKLM\SOFTWARE\Policies\Microsoft\Edge`" /v `"BackgroundModeEnabled`" /t REG_DWORD /d `"0`" /f >nul 2>&1"
cmd /c "reg add `"HKLM\SOFTWARE\Policies\Microsoft\Edge`" /v `"StartupBoostEnabled`" /t REG_DWORD /d `"0`" /f >nul 2>&1"

# remove logon edge
$basePath = "HKLM:\Software\Microsoft\Active Setup\Installed Components"
Get-ChildItem $basePath | ForEach-Object {
$val = (Get-ItemProperty $_.PsPath)."(default)"
if ($val -like "*Edge*") {
Remove-Item $_.PsPath -Force -ErrorAction SilentlyContinue
}
}

# remove runonce edge
$runOncePath = "HKLM:\Software\Microsoft\Windows\CurrentVersion\RunOnce"
Get-Item $runOncePath -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Property | Where-Object { $_ -like "*msedge*" } | ForEach-Object {
Remove-ItemProperty -Path $runOncePath -Name $_ -Force -ErrorAction SilentlyContinue
}

# remove edge services
$services = Get-Service | Where-Object { $_.Name -match 'Edge' }
foreach ($service in $services) {
cmd /c "sc stop `"$($service.Name)`" >nul 2>&1"
cmd /c "sc delete `"$($service.Name)`" >nul 2>&1"
}

# remove edge scheduled tasks
Get-ScheduledTask | Where-Object { $_.TaskName -like '*Edge*' } | Unregister-ScheduledTask -Confirm:$false -ErrorAction SilentlyContinue

# remove ietoedge bho
cmd /c "reg delete `"HKLM\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Explorer\Browser Helper Objects\{1FD49718-1D00-4B19-AF5F-070AF6D5D54C}`" /f >nul 2>&1"
cmd /c "reg delete `"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Browser Helper Objects\{1FD49718-1D00-4B19-AF5F-070AF6D5D54C}`" /f >nul 2>&1"

exit

          }
        2 {

Clear-Host

Write-Host "Edge Settings: Default..."

# remove ublock origin
# remove edge policies
cmd /c "reg delete `"HKLM\SOFTWARE\Policies\Microsoft\Edge`" /f >nul 2>&1"

# stop edge running
Stop-Process -Name "msedge" -Force -ErrorAction SilentlyContinue
Start-Sleep -Seconds 2

# reset edge settings
Start-Process "msedge.exe" -ArgumentList "--restore-last-session --disable-extensions"
Start-Sleep -Seconds 2

# stop edge running
Stop-Process -Name "msedge" -Force -ErrorAction SilentlyContinue

# download edge installer
Stop-TelechargementNonOfficiel 'edge.exe' 'Microsoft Edge' 'https://www.microsoft.com/edge/download'

# start edge installer
Start-Process "$env:SystemRoot\Temp\edge.exe"

exit

          }
        } } else { Write-Host "Choix invalide. Tape un numéro valide (1-2)." } }