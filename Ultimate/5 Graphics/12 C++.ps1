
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

Write-Host "Downloading: C++..."

# download c++
Stop-TelechargementNonOfficiel 'vcredist2005_x86.exe' 'Visual C++ (Microsoft)' 'https://learn.microsoft.com/fr-fr/cpp/windows/latest-supported-vc-redist'
Stop-TelechargementNonOfficiel 'vcredist2005_x64.exe' 'Visual C++ (Microsoft)' 'https://learn.microsoft.com/fr-fr/cpp/windows/latest-supported-vc-redist'
Stop-TelechargementNonOfficiel 'vcredist2008_x86.exe' 'Visual C++ (Microsoft)' 'https://learn.microsoft.com/fr-fr/cpp/windows/latest-supported-vc-redist'
Stop-TelechargementNonOfficiel 'vcredist2008_x64.exe' 'Visual C++ (Microsoft)' 'https://learn.microsoft.com/fr-fr/cpp/windows/latest-supported-vc-redist'
Stop-TelechargementNonOfficiel 'vcredist2010_x86.exe' 'Visual C++ (Microsoft)' 'https://learn.microsoft.com/fr-fr/cpp/windows/latest-supported-vc-redist'
Stop-TelechargementNonOfficiel 'vcredist2010_x64.exe' 'Visual C++ (Microsoft)' 'https://learn.microsoft.com/fr-fr/cpp/windows/latest-supported-vc-redist'
Stop-TelechargementNonOfficiel 'vcredist2012_x86.exe' 'Visual C++ (Microsoft)' 'https://learn.microsoft.com/fr-fr/cpp/windows/latest-supported-vc-redist'
Stop-TelechargementNonOfficiel 'vcredist2012_x64.exe' 'Visual C++ (Microsoft)' 'https://learn.microsoft.com/fr-fr/cpp/windows/latest-supported-vc-redist'
Stop-TelechargementNonOfficiel 'vcredist2013_x86.exe' 'Visual C++ (Microsoft)' 'https://learn.microsoft.com/fr-fr/cpp/windows/latest-supported-vc-redist'
Stop-TelechargementNonOfficiel 'vcredist2013_x64.exe' 'Visual C++ (Microsoft)' 'https://learn.microsoft.com/fr-fr/cpp/windows/latest-supported-vc-redist'
Stop-TelechargementNonOfficiel 'vcredist2015_2017_2019_2022_x86.exe' 'Visual C++ (Microsoft)' 'https://learn.microsoft.com/fr-fr/cpp/windows/latest-supported-vc-redist'
Stop-TelechargementNonOfficiel 'vcredist2015_2017_2019_2022_x64.exe' 'Visual C++ (Microsoft)' 'https://learn.microsoft.com/fr-fr/cpp/windows/latest-supported-vc-redist'

Clear-Host
Write-Host "Installing: C++..."

# install c++
Start-Process -Wait "$env:SystemRoot\Temp\vcredist2005_x86.exe" -ArgumentList "/Q /C:`"msiexec /i vcredist.msi /qn /norestart`"" -WindowStyle Hidden
Start-Process -Wait "$env:SystemRoot\Temp\vcredist2005_x64.exe" -ArgumentList "/Q /C:`"msiexec /i vcredist.msi /qn /norestart`"" -WindowStyle Hidden
Start-Process -Wait "$env:SystemRoot\Temp\vcredist2008_x86.exe" -ArgumentList "/q" -WindowStyle Hidden
Start-Process -Wait "$env:SystemRoot\Temp\vcredist2008_x64.exe" -ArgumentList "/q" -WindowStyle Hidden
Start-Process -Wait "$env:SystemRoot\Temp\vcredist2010_x86.exe" -ArgumentList "/quiet /norestart" -WindowStyle Hidden
Start-Process -Wait "$env:SystemRoot\Temp\vcredist2010_x64.exe" -ArgumentList "/quiet /norestart" -WindowStyle Hidden
Start-Process -Wait "$env:SystemRoot\Temp\vcredist2012_x86.exe" -ArgumentList "/quiet /norestart" -WindowStyle Hidden
Start-Process -Wait "$env:SystemRoot\Temp\vcredist2012_x64.exe" -ArgumentList "/quiet /norestart" -WindowStyle Hidden
Start-Process -Wait "$env:SystemRoot\Temp\vcredist2013_x86.exe" -ArgumentList "/quiet /norestart" -WindowStyle Hidden
Start-Process -Wait "$env:SystemRoot\Temp\vcredist2013_x64.exe" -ArgumentList "/quiet /norestart" -WindowStyle Hidden
Start-Process -Wait "$env:SystemRoot\Temp\vcredist2015_2017_2019_2022_x86.exe" -ArgumentList "/quiet /norestart" -WindowStyle Hidden
Start-Process -Wait "$env:SystemRoot\Temp\vcredist2015_2017_2019_2022_x64.exe" -ArgumentList "/quiet /norestart" -WindowStyle Hidden