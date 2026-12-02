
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

Write-Host "Downloading: OCCT..."

# download occt
Stop-TelechargementNonOfficiel 'occt.exe' 'OCCT' 'https://www.ocbase.com/download'

# start occt
Start-Process "$env:SystemRoot\Temp\occt.exe"

Clear-Host
Write-Host "STORAGE RAM CPU TEST"
Write-Host "--------------------"
Write-Host "Run a STORAGE, RAM & CPU stress test"
Write-Host "Check temps, test errors, WHEA errors & storage errors"
Write-Host "Errors should not be ignored as they can lead to"
Write-Host "- Stutters and hitches"
Write-Host "- Corrupted Windows"
Write-Host "- Poor performance"
Write-Host "- Corrupted files"
Write-Host "- Black screens"
Write-Host "- Boot failure"
Write-Host "- Blue screens"
Write-Host "- Input lag"
Write-Host "- Shutdowns`n"
Write-Host "TROUBLESHOOTING"
Write-Host "---------------"
Write-Host "Basic troubleshooting for errors, crashes, issues or boot failure"
Write-Host "- RAM overheating? Typically over 55deg. (fix case flow/ram fan)"
Write-Host "- Unlucky CPU memory controller? (lower RAM speed)"
Write-Host "- CPU overheating? (repaste/retighten/RMA cooler)"
Write-Host "- Overclock? (turn it off/dial it down)"
Write-Host "- CPU cooler over tightened? (loosen)"
Write-Host "- RAM in wrong slots? (check manual)"
Write-Host "- BIOS bugged out? (clear CMOS)"
Write-Host "- Incompatible RAM? (check QVL)"
Write-Host "- BIOS out of date? (update)"
Write-Host "- Mismatched RAM? (replace)"
Write-Host "- Faulty motherboard? (RMA)"
Write-Host "- Faulty RAM stick? (RMA)"
Write-Host "- Bent CPU pin? (RMA)"
Write-Host "- Faulty CPU? (RMA)`n"
Write-Host "STORAGE RAM CPU BENCH"
Write-Host "---------------------"
Write-Host "Run a STORAGE, RAM & CPU benchmark"
Write-Host "- Compare results"
Write-Host "- Confirm hardware is performing optimally`n"

Pause