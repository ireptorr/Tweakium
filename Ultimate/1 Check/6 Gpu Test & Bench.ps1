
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

Write-Host "Downloading: FurMark..."

# download furmark
Stop-TelechargementNonOfficiel 'furmark.zip' 'FurMark' 'https://www.geeks3d.com/furmark/downloads/'

# extract files
Expand-Archive "$env:SystemRoot\Temp\furmark.zip" -DestinationPath "$env:SystemRoot\Temp\furmark" -ErrorAction SilentlyContinue

# start furmark
Start-Process "$env:SystemRoot\Temp\furmark\FurMark_win64\FurMark_GUI.exe"

Clear-Host
Write-Host "GPU TEST"
Write-Host "--------"
Write-Host "Run GPU stress test`n"
Write-Host "TROUBLESHOOTING"
Write-Host "---------------"
Write-Host "Basic troubleshooting items to monitor"
Write-Host "- Temps"
Write-Host "- Framerate"
Write-Host "- Artifacts"
Write-Host "- Freezing"
Write-Host "- Driver crashes"
Write-Host "- Shutdowns"
Write-Host "- Blue screens`n"
Write-Host "GPU BENCH"
Write-Host "---------"
Write-Host "Run a GPU benchmark"
Write-Host "- Compare results"
Write-Host "- Confirm GPU is performing optimally`n"

Pause