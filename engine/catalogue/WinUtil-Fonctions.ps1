# Fonctions d'appui pour les scripts repris de ChrisTitusTech/winutil (MIT, Copyright (c) 2022 CT Tech Group LLC).
# Remplacent les fonctions internes de WinUtil que ses scripts appellent.

$Script:sync = @{ ThemeButton = @{ Content = '' }; configs = @{} }
function Invoke-WinUtilExplorerUpdate { param([string]$action = 'refresh') $Script:ExplorateurDemande = $true }
function Invoke-WinutilThemeChange { param($theme) }
function Write-WinUtilLog { param($Level = 'INFO', $Component, $Message) if ($Message) { Write-Journal ("  " + $Message) } }

# Repris tel quel de WinUtil (functions/private/Set-WinUtilClassicContextMenu.ps1)
function Set-WinUtilClassicContextMenu {
    param([switch]$Undo)

    $clsidPath = 'HKCU:\Software\Classes\CLSID'
    $legacyPath = "$clsidPath\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}"
    $workaroundPath = "$clsidPath\{51668040-5e31-4023-bbe3-149163bd80f1}"
    $serverPath = "$workaroundPath\InprocServer32"
    $markerName = 'WinUtilClassicContextMenu'

    $workaroundKey = $null
    try {
        $workaroundKey = Get-Item -LiteralPath $workaroundPath -ErrorAction Stop
    } catch [System.Management.Automation.ItemNotFoundException] {
        # The newer registration is optional.
    }
    $marker = if ($null -ne $workaroundKey) { $workaroundKey.GetValue($markerName) }
    $ownsWorkaround = $marker -is [int] -and $marker -eq 1

    if ($Undo) {
        # Older WinUtil builds applied the original override without an ownership marker.
        try {
            Remove-Item -LiteralPath $legacyPath -Recurse -Force -ErrorAction Stop
        } catch [System.Management.Automation.ItemNotFoundException] {
            # The original override is already absent.
        }

        if ($ownsWorkaround) {
            try {
                if ($workaroundKey.ValueCount -gt 1 -or
                    ($workaroundKey.GetSubKeyNames() | Where-Object { $_ -ne 'InprocServer32' })) {
                    throw "The classic context menu registry key '$workaroundPath' has additional entries and was left intact."
                }
                if ($workaroundKey.SubKeyCount -gt 0) {
                    $serverKey = Get-Item -LiteralPath $serverPath -ErrorAction Stop
                    if ($serverKey.SubKeyCount -gt 0 -or $serverKey.ValueCount -gt 1 -or
                        ($serverKey.ValueCount -eq 1 -and
                            ($serverKey.GetValueNames() -notcontains '' -or
                             $serverKey.GetValueKind('') -ne [Microsoft.Win32.RegistryValueKind]::String -or
                             $serverKey.GetValue('') -ne ''))) {
                        throw "The classic context menu registry key '$serverPath' has been changed and was left intact."
                    }
                }
                Remove-Item -LiteralPath $workaroundPath -Recurse -Force -ErrorAction Stop
            } catch [System.Management.Automation.ItemNotFoundException] {
                # The key disappeared before cleanup completed.
            }
        }
    } else {
        New-Item -Path $legacyPath -Name InprocServer32 -Value '' -Force -ErrorAction Stop | Out-Null

        if ($null -eq $workaroundKey) {
            # The first override ensures the CLSID parent exists, so -Force is unnecessary.
            $workaroundKey = New-Item -Path $workaroundPath -ErrorAction Stop
            try {
                New-ItemProperty -LiteralPath $workaroundPath -Name $markerName -Value 1 -PropertyType DWord -ErrorAction Stop | Out-Null
            } catch {
                if ($workaroundKey.ValueCount -eq 0 -and $workaroundKey.SubKeyCount -eq 0) {
                    Remove-Item -LiteralPath $workaroundPath -ErrorAction Stop
                }
                throw
            }
            $ownsWorkaround = $true
        }
        if ($ownsWorkaround -and -not (Test-Path -LiteralPath $serverPath -ErrorAction Stop)) {
            New-Item -Path $serverPath -Value '' -ErrorAction Stop | Out-Null
        } elseif ($ownsWorkaround) {
            $serverKey = Get-Item -LiteralPath $serverPath -ErrorAction Stop
            if ($serverKey.ValueCount -eq 0 -and $serverKey.SubKeyCount -eq 0) {
                # Key creation can succeed before assigning its default value fails.
                Set-Item -LiteralPath $serverPath -Value '' -Force -ErrorAction Stop
            }
        }
    }

    $sessionId = [System.Diagnostics.Process]::GetCurrentProcess().SessionId
    Get-Process -Name explorer -ErrorAction SilentlyContinue |
        Where-Object { $_.SessionId -eq $sessionId } |
        ForEach-Object { Stop-Process -Id $_.Id -ErrorAction SilentlyContinue }
}

# Repris tel quel de WinUtil (functions/private/Set-WinUtilStoreSearch.ps1, PR #5243 du 10/12/2026) : le Store range ses
# suggestions dans plusieurs fichiers store*.db ; on bloque chacun et la création de nouveaux fichiers dans son dossier.
# Les droits d'origine sont gardés dans HKCU:\Software\WinUtil\StoreSearch (même endroit que WinUtil) et remis par -Undo.
function Set-WinUtilStoreSearch {
    param([switch]$Undo)

    $storeData = "$env:LocalAppData\Packages\Microsoft.WindowsStore_8wekyb3d8bbwe\LocalState"
    if (-not (Test-Path -LiteralPath $storeData)) { return }

    $statePath = 'HKCU:\Software\WinUtil\StoreSearch'
    $stateKey = if (Test-Path -LiteralPath $statePath) { Get-Item -LiteralPath $statePath -ErrorAction Stop }
    $accessSection = [System.Security.AccessControl.AccessControlSections]::Access
    $everyone = [System.Security.Principal.SecurityIdentifier]::new('S-1-1-0')

    $updateTarget = {
        param($name)
        # State can only refer to this Store folder or its immediate catalog files.
        if ($name -ne '.' -and ($name -notlike 'store*.db' -or $name -match '[/\\:]')) {
            throw "Invalid Store search ACL state name '$name'."
        }
        $path = if ($name -eq '.') { $storeData } else { Join-Path $storeData $name }
        $saved = if ($null -ne $stateKey) { $stateKey.GetValue($name) }
        $state = if ($saved) { $saved | ConvertFrom-Json -ErrorAction Stop }
        if (-not (Test-Path -LiteralPath $path)) {
            if ($Undo) { Remove-ItemProperty -LiteralPath $statePath -Name $name -ErrorAction Stop }
            return
        }
        $created = (Get-Item -LiteralPath $path -ErrorAction Stop).CreationTimeUtc.Ticks
        $acl = Get-Acl -LiteralPath $path -ErrorAction Stop
        $current = $acl.GetSecurityDescriptorSddlForm($accessSection)

        if ($state) {
            if ($created -ne $state.Created) {
                if ($Undo) {
                    # The Store replaced the catalog; its old ACL must not be applied to a new file.
                    Remove-ItemProperty -LiteralPath $statePath -Name $name -ErrorAction Stop
                    return
                }
                throw "Store search target '$path' was replaced; undo its saved state before applying again."
            }
            # Windows may set SE_DACL_AUTO_INHERITED when persisting an otherwise
            # identical ACL. Ignore that bookkeeping flag, but retain protection and ACEs.
            $comparableCurrent = $current -replace '^D:(P?)AI', 'D:$1'
            $comparableOriginal = $state.Original -replace '^D:(P?)AI', 'D:$1'
            $comparableApplied = $state.Applied -replace '^D:(P?)AI', 'D:$1'
            if ($comparableCurrent -ne $comparableOriginal -and $comparableCurrent -ne $comparableApplied) {
                throw "Permissions on '$path' changed after the Store search tweak; leaving them intact."
            }
            $desired = if ($Undo) { $state.Original } else { $state.Applied }
            if ($current -ne $desired) {
                $acl.SetSecurityDescriptorSddlForm($desired, $accessSection)
                Set-WinUtilStoreSearchAcl -Path $path -AclObject $acl
            }
            if ($Undo) { Remove-ItemProperty -LiteralPath $statePath -Name $name -ErrorAction Stop }
            return
        }

        if ($Undo) { return }
        $rights = if ($name -eq '.') { [System.Security.AccessControl.FileSystemRights]::WriteData } else { [System.Security.AccessControl.FileSystemRights]::FullControl }
        $rules = $acl.GetAccessRules($true, $false, [System.Security.Principal.SecurityIdentifier])
        if ($rules | Where-Object {
            $_.AccessControlType -eq 'Deny' -and $_.IdentityReference -eq $everyone -and
            $_.PropagationFlags -notmatch 'InheritOnly' -and ($_.FileSystemRights -band $rights) -eq $rights
        }) { return }

        $acl.AddAccessRule([System.Security.AccessControl.FileSystemAccessRule]::new($everyone, $rights, 'Deny'))
        $state = [ordered]@{ Created = $created; Original = $current; Applied = $acl.GetSecurityDescriptorSddlForm($accessSection) }
        if ($null -eq $stateKey) {
            $stateKey = New-Item -Path $statePath -Force -ErrorAction Stop
        }
        # Persist both states before changing permissions, so a failed write can be retried or undone.
        New-ItemProperty -LiteralPath $statePath -Name $name -Value ($state | ConvertTo-Json -Compress) -PropertyType String -ErrorAction Stop | Out-Null
        Set-WinUtilStoreSearchAcl -Path $path -AclObject $acl
    }
    if ($Undo) {
        if ($null -eq $stateKey) { return }
        foreach ($name in @($stateKey.GetValueNames())) { . $updateTarget $name }
    } else {
        # Block catalog creation before taking the snapshot of existing catalog files.
        . $updateTarget '.'
        $catalogs = @(Get-ChildItem -LiteralPath $storeData -File -Force -ErrorAction Stop | Where-Object Name -like 'store*.db')
        foreach ($catalog in $catalogs) { . $updateTarget $catalog.Name }
    }
}

function Set-WinUtilStoreSearchAcl {
    param([string]$Path, [System.Security.AccessControl.FileSystemSecurity]$AclObject)

    # Persist only the modified access section; the provider can also rewrite SACL flags.
    $item = if ($AclObject -is [System.Security.AccessControl.DirectorySecurity]) {
        [System.IO.DirectoryInfo]::new($Path)
    } else {
        [System.IO.FileInfo]::new($Path)
    }
    try {
        if ($PSVersionTable.PSEdition -eq 'Core') {
            [System.IO.FileSystemAclExtensions]::SetAccessControl($item, $AclObject)
        } else {
            $item.SetAccessControl($AclObject)
        }
    } catch {
        # Preserve saved restore data when the underlying .NET write fails.
        throw
    }
}
