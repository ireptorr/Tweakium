        # SCRIPT RUN AS ADMIN
        If (!([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]"Administrator"))
        {Start-Process PowerShell.exe -ArgumentList ("-NoProfile -ExecutionPolicy Bypass -File `"{0}`"" -f $PSCommandPath) -Verb RunAs
        Exit}
        $Host.UI.RawUI.WindowTitle = $myInvocation.MyCommand.Definition + " (Administrator)"
        $Host.UI.RawUI.BackgroundColor = "Black"
        $Host.PrivateData.ProgressBackgroundColor = "Black"
        $Host.PrivateData.ProgressForegroundColor = "White"
        Clear-Host

        Write-Host "1. Memory Compression : désactivé (recommandé par Ultimate)"
        Write-Host "2. Memory Compression : activer"
        Write-Host "3. Vérifier`n"
        while ($true) {
        $choice = Read-Host " "
        if ($choice -match '^[1-3]$') {
        switch ($choice) {
        1 {

Clear-Host

Write-Host "Memory Compression: Off"

Pause

# disable memory compression
Disable-MMAgent -MemoryCompression -ErrorAction SilentlyContinue | Out-Null

exit

          }
        2 {

Clear-Host

Write-Host "Memory Compression: Enable"

Pause

# enable memory compression
Enable-MMAgent -MemoryCompression -ErrorAction SilentlyContinue | Out-Null

exit

          }
        3 {

Clear-Host

Write-Host "SETTINGS MAY TAKE A WHILE TO INITIALIZE AFTER REBOOT"
Write-Host "WAIT A SHORT PERIOD BEFORE CHECKING`n"
Write-Host "Check"

# show mmagent
get-mmagent

Pause

exit

          }
        } } else { Write-Host "Choix invalide. Tape un numéro valide (1-3)." } }