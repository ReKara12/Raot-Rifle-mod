# RaotRifle - installer
# Usage: double-click Install.bat (or: install.ps1 [-GamePath <folder>] [-Unattended])
param(
    [string]$GamePath,
    [switch]$Unattended
)
$ErrorActionPreference = 'Stop'
$Version = '1.1.0'
$PkgRoot = Split-Path -Parent $PSScriptRoot
$Payload = Join-Path $PkgRoot 'files'
$ModFiles = @('Mods\RaotRifle.dll', 'Mods\RaotRifle\rifle_color.png', 'Mods\RaotRifle\rifle_portrait.png', 'Mods\RaotRifle\raotrifle_r7', 'Mods\RaotRifle\rifle_kill.png', 'Mods\RaotRifle\rifle_parry.png', 'Mods\RaotRifle\rifle_glint.png', 'Mods\RaotRifle\rifle_shot.wav', 'Mods\RaotRifle\rifle_bolt.wav', 'RaotRifle\Uninstall.bat', 'RaotRifle\uninstall.ps1')
$ProxyNames = @('version.dll', 'winhttp.dll', 'winmm.dll')

function Say([string]$msg, [string]$color = 'Gray') { Write-Host $msg -ForegroundColor $color }
function Finish([int]$code) {
    if (-not $Unattended) { Write-Host ''; [void](Read-Host 'Press Enter to close') }
    exit $code
}
function Ask([string]$question, [bool]$default) {
    if ($Unattended) { return $default }
    $suffix = '[y/N]'
    if ($default) { $suffix = '[Y/n]' }
    while ($true) {
        $a = Read-Host "$question $suffix"
        if ([string]::IsNullOrWhiteSpace($a)) { return $default }
        $a = $a.Trim().ToLower()
        if ($a -eq 'y' -or $a -eq 'yes') { return $true }
        if ($a -eq 'n' -or $a -eq 'no') { return $false }
    }
}
function Test-GameDir([string]$p) {
    if ([string]::IsNullOrWhiteSpace($p)) { return $false }
    return (Test-Path -LiteralPath (Join-Path $p 'raot.exe')) -and
           (Test-Path -LiteralPath (Join-Path $p 'GameAssembly.dll')) -and
           (Test-Path -LiteralPath (Join-Path $p 'UnityPlayer.dll'))
}
function Get-Product([string]$file) {
    try { return (Get-Item -LiteralPath $file).VersionInfo.ProductName } catch { return $null }
}

Say ''
Say "RaotRifle v$Version - installer" 'Cyan'
Say '----------------------------------------' 'Cyan'

# --- package check (running from inside a zip leaves the payload behind) ---
$missing = @()
foreach ($f in @('version.dll', 'MelonLoader\MelonLoader.dll') + $ModFiles) {
    if (-not (Test-Path -LiteralPath (Join-Path $Payload $f))) { $missing += $f }
}
if ($missing.Count -gt 0) {
    Say 'Some package files are missing. Extract the whole zip to a folder first, then run Install.bat from there.' 'Red'
    Say ('Missing: ' + ($missing -join ', ')) 'DarkGray'
    Finish 1
}

# --- find the game folder ---
$Game = $null
$candidates = @()
if ($GamePath) { $candidates += $GamePath.Trim('"', ' ') }
$candidates += $PkgRoot
$candidates += (Split-Path -Parent $PkgRoot)
foreach ($c in $candidates) {
    if (Test-GameDir $c) { $Game = (Resolve-Path -LiteralPath $c).Path; break }
}
# common places: Desktop, Downloads, Documents, <drive>:\raot, <drive>:\Games
if (-not $Game -and -not $Unattended) {
    $roots = @([Environment]::GetFolderPath('Desktop'), [Environment]::GetFolderPath('MyDocuments'), (Join-Path $env:USERPROFILE 'Downloads'))
    foreach ($d in [IO.DriveInfo]::GetDrives()) {
        if ($d.DriveType -eq 'Fixed' -and $d.IsReady) { $roots += (Join-Path $d.Name 'raot'), (Join-Path $d.Name 'Games') }
    }
    $found = @()
    foreach ($r in ($roots | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -Unique)) {
        $found += @(Get-ChildItem -LiteralPath $r -Filter raot.exe -File -Recurse -Depth 3 -ErrorAction SilentlyContinue | ForEach-Object { $_.DirectoryName })
    }
    $found = @($found | Select-Object -Unique | Where-Object { Test-GameDir $_ })
    if ($found.Count -eq 1 -and (Ask "Found RAOT in $($found[0]). Install there?" $true)) { $Game = $found[0] }
}
if (-not $Game -and -not $Unattended) {
    Say 'Select your RAOT game folder (the folder that contains raot.exe).'
    $sel = $null
    try {
        Add-Type -AssemblyName System.Windows.Forms
        $owner = New-Object System.Windows.Forms.Form -Property @{ TopMost = $true }
        $dlg = New-Object System.Windows.Forms.FolderBrowserDialog
        $dlg.Description = 'Select the RAOT folder (it contains raot.exe)'
        $dlg.ShowNewFolderButton = $false
        if ($dlg.ShowDialog($owner) -eq [System.Windows.Forms.DialogResult]::OK) { $sel = $dlg.SelectedPath }
        $owner.Dispose()
    } catch { }
    if (-not $sel) { $sel = Read-Host 'Or paste the full path of the RAOT folder' }
    if ($sel) { $sel = $sel.Trim('"', ' ') }
    if (Test-GameDir $sel) { $Game = (Resolve-Path -LiteralPath $sel).Path }
}
if (-not $Game) {
    Say 'raot.exe, GameAssembly.dll and UnityPlayer.dll were not found in that folder.' 'Red'
    Say 'Run the installer again and pick the folder that contains raot.exe.'
    Finish 1
}
Say "Game folder: $Game" 'White'

# --- MelonLoader 0.5.7 can't start from a path with non-English letters (e.g. Masaüstü):
#     it stops with "String conversion error: Illegal byte sequence" ---
$bad = ($Game.ToCharArray() | Where-Object { [int]$_ -gt 127 } | Select-Object -Unique) -join ' '
if ($bad) {
    Say "The game folder path has letters MelonLoader can't handle: $bad" 'Red'
    Say 'Move the raot folder to a path with only English letters, outside OneDrive (for example C:\Games\raot),'
    Say 'then run Install.bat again.'
    Finish 1
}
if ($Game -match '\\OneDrive') {
    Say 'Warning: the game is in a OneDrive folder. OneDrive can lock or remove mod files while it syncs.' 'Yellow'
    Say 'If the game has problems, move the raot folder outside OneDrive (for example C:\Games\raot).' 'Yellow'
}
Set-Location -LiteralPath $Game

# --- game version (built and tested for RAOT on Unity 2019.4) ---
$unity = (Get-Item -LiteralPath (Join-Path $Game 'UnityPlayer.dll')).VersionInfo.FileVersion
if ($unity -and -not $unity.StartsWith('2019.4')) {
    Say "Warning: this game build uses Unity $unity. The mod was made for RAOT on Unity 2019.4 (game v2.086)." 'Yellow'
    if (-not (Ask 'Install anyway?' $false)) { Finish 1 }
}

# --- the game must be closed ---
function Get-GameProcess {
    @(Get-Process raot -ErrorAction SilentlyContinue | Where-Object {
        try { $_.Path -and ((Split-Path -Parent $_.Path) -ieq $Game) } catch { $false }
    })
}
while ((Get-GameProcess).Count -gt 0) {
    if ($Unattended) { Say 'RAOT is running from this folder. Close it and run the installer again.' 'Red'; Finish 1 }
    Say 'RAOT is running from this folder. Close the game, then press Enter (or type Q to cancel).' 'Yellow'
    $a = Read-Host
    if ($a -and $a.Trim().ToLower() -eq 'q') { Finish 1 }
}

# --- write access (games under Program Files need admin rights) ---
try {
    $probe = Join-Path $Game '.raotrifle_write_test'
    [IO.File]::WriteAllText($probe, 'x'); Remove-Item -LiteralPath $probe -Force
} catch {
    Say 'Windows did not allow writing to the game folder.' 'Red'
    Say 'Right-click Install.bat and choose "Run as administrator".'
    Finish 1
}

# --- previous install of this mod (update) ---
$StateDir = Join-Path $Game 'RaotRifle'
$ManifestPath = Join-Path $StateDir 'manifest.json'
$m = $null
if (Test-Path -LiteralPath $ManifestPath) {
    try { $m = Get-Content -LiteralPath $ManifestPath -Raw | ConvertFrom-Json } catch { $m = $null }
}
if ($m) {
    Say "Updating the existing install (v$($m.version))." 'White'
    $manifest = [ordered]@{
        version = $Version; installedAt = (Get-Date).ToString('s'); proxyName = $m.proxyName
        mlInstalled = [bool]$m.mlInstalled; mlFolderBackup = $m.mlFolderBackup; backupDir = $m.backupDir
        added = @($m.added); replaced = @($m.replaced); dirsBefore = @($m.dirsBefore)
        prefsExisted = [bool]$m.prefsExisted; shortcut = $m.shortcut; bootJobsAdded = [bool]$m.bootJobsAdded
    }
} else {
    $before = @()
    foreach ($d in @('Mods', 'Plugins', 'UserLibs', 'UserData')) { if (Test-Path -LiteralPath (Join-Path $Game $d)) { $before += $d } }
    $manifest = [ordered]@{
        version = $Version; installedAt = (Get-Date).ToString('s'); proxyName = $null
        mlInstalled = $false; mlFolderBackup = $null; backupDir = ('RaotRifle\backup\' + (Get-Date).ToString('yyyyMMdd-HHmmss'))
        added = @(); replaced = @(); dirsBefore = $before
        prefsExisted = (Test-Path -LiteralPath (Join-Path $Game 'UserData\MelonPreferences.cfg')); shortcut = $null; bootJobsAdded = $false
    }
}
$BackupDir = Join-Path $Game $manifest.backupDir
function Save-Manifest {
    New-Item -ItemType Directory -Force -Path $StateDir | Out-Null
    ($manifest | ConvertTo-Json -Depth 4) | Set-Content -LiteralPath $ManifestPath -Encoding UTF8
}
function Backup-Path([string]$rel) {
    $src = Join-Path $Game $rel
    $dst = Join-Path $BackupDir $rel
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $dst) | Out-Null
    Copy-Item -LiteralPath $src -Destination $dst -Force
}
function Install-File([string]$srcRel, [string]$dstRel) {
    $src = Join-Path $Payload $srcRel
    $dst = Join-Path $Game $dstRel
    $known = ($manifest.added -contains $dstRel) -or ($manifest.replaced -contains $dstRel)
    if (-not $known) {
        if (Test-Path -LiteralPath $dst) { Backup-Path $dstRel; $manifest.replaced = @($manifest.replaced) + $dstRel }
        else { $manifest.added = @($manifest.added) + $dstRel }
    }
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $dst) | Out-Null
    Copy-Item -LiteralPath $src -Destination $dst -Force
    Unblock-File -LiteralPath $dst -ErrorAction SilentlyContinue
}

# --- MelonLoader 0.5.7 ---
$proxy = $null
foreach ($n in $ProxyNames) {
    if ((Get-Product (Join-Path $Game $n)) -eq 'MelonLoader') { $proxy = $n; break }
}
$mlDll = Join-Path $Game 'MelonLoader\MelonLoader.dll'
$mlVer = $null
if (Test-Path -LiteralPath $mlDll) { $mlVer = (Get-Item -LiteralPath $mlDll).VersionInfo.FileVersion }

$installML = $true
if ($proxy -and $mlVer -eq '0.5.7') {
    $installML = $false
    $manifest.proxyName = $proxy
    Say 'MelonLoader 0.5.7 is already installed; keeping it.' 'Green'
    # Put back any missing MelonLoader file.
    $mlSrc = Join-Path $Payload 'MelonLoader'
    $fixed = 0
    foreach ($fi in (Get-ChildItem -LiteralPath $mlSrc -Recurse -File)) {
        $dst = Join-Path (Join-Path $Game 'MelonLoader') $fi.FullName.Substring($mlSrc.Length + 1)
        if (-not (Test-Path -LiteralPath $dst)) {
            New-Item -ItemType Directory -Force -Path (Split-Path -Parent $dst) | Out-Null
            Copy-Item -LiteralPath $fi.FullName -Destination $dst
            Unblock-File -LiteralPath $dst -ErrorAction SilentlyContinue
            $fixed++
        }
    }
    if ($fixed -gt 0) { Say "Repaired MelonLoader: restored $fixed missing file(s)." 'Yellow' }
} else {
    if ($proxy -and $mlVer) {
        Say "MelonLoader $mlVer is installed. This mod needs MelonLoader 0.5.7." 'Yellow'
        Say 'Replacing it backs up your current MelonLoader; mods made for other versions may stop loading.' 'Yellow'
        if (-not (Ask 'Replace it with the bundled MelonLoader 0.5.7?' $false)) { Say 'Nothing was changed.'; Finish 1 }
    }
    if (-not $proxy) {
        foreach ($n in $ProxyNames) {
            if (-not (Test-Path -LiteralPath (Join-Path $Game $n))) { $proxy = $n; break }
        }
    }
    if (-not $proxy) {
        Say 'version.dll, winhttp.dll and winmm.dll are all taken by other tools, so MelonLoader cannot be added.' 'Red'
        Finish 1
    }
}

$perfManifestPath = Join-Path $Game 'RaotPerf\manifest.json'
if (Test-Path -LiteralPath $perfManifestPath) {
    $pm = Get-Content -LiteralPath $perfManifestPath -Raw | ConvertFrom-Json
    $owned = @(@($pm.added) | Where-Object { $ModFiles -contains $_ })
    if ($owned.Count -gt 0) {
        $pm.added = @(@($pm.added) | Where-Object { $ModFiles -notcontains $_ })
        ($pm | ConvertTo-Json -Depth 4) | Set-Content -LiteralPath $perfManifestPath -Encoding UTF8
        $manifest.added = @(@($manifest.added) + $owned | Select-Object -Unique)
    }
}

Save-Manifest
try {
    if ($installML) {
        Say 'Installing MelonLoader 0.5.7...'
        $mlDir = Join-Path $Game 'MelonLoader'
        if (Test-Path -LiteralPath $mlDir) {
            if (-not $manifest.mlInstalled -and -not $manifest.mlFolderBackup) {
                New-Item -ItemType Directory -Force -Path $BackupDir | Out-Null
                Move-Item -LiteralPath $mlDir -Destination (Join-Path $BackupDir 'MelonLoader')
                $manifest.mlFolderBackup = (Join-Path $manifest.backupDir 'MelonLoader')
            } else {
                Remove-Item -LiteralPath $mlDir -Recurse -Force
            }
        }
        Copy-Item -LiteralPath (Join-Path $Payload 'MelonLoader') -Destination $mlDir -Recurse -Force
        Get-ChildItem -LiteralPath $mlDir -Recurse -File | Unblock-File -ErrorAction SilentlyContinue
        Install-File 'version.dll' $proxy
        $manifest.proxyName = $proxy
        $manifest.mlInstalled = $true
        Save-Manifest
    }

    Say 'Installing the mod...'
    foreach ($f in $ModFiles) { Install-File $f $f }
    Save-Manifest
} catch {
    Save-Manifest
    Say ('Install failed: ' + $_.Exception.Message) 'Red'
    Say 'Run RaotRifle\Uninstall.bat in the game folder to undo the partial install (if it exists), then try again.'
    Finish 1
}

# --- notes about other tools ---
$others = @(Get-ChildItem -LiteralPath (Join-Path $Game 'Mods') -Filter *.dll -File -ErrorAction SilentlyContinue | Where-Object { $_.Name -ne 'RaotRifle.dll' })
if ($others.Count -gt 0) {
    Say ''
    Say ('Note: MelonLoader also loads the other DLLs in the Mods folder: ' + (($others | ForEach-Object { $_.Name }) -join ', ')) 'Yellow'
}

Say ''
# left over from older versions, all part of raotrifle_r7 now
foreach ($name in 'rifle_sling.txt', 'enbloc.txt', 'rifle.rrifle') {
    $old = Join-Path $Game "Mods\RaotRifle\$name"
    if (Test-Path -LiteralPath $old) { Remove-Item -LiteralPath $old -Force }
}

Say "Done. RaotRifle v$Version is installed." 'Green'
Say ''
Say 'Host a server (offline, LAN or online) and pick the 4th weapon card. Everyone in the match needs the mod.'
Say 'F ready, hold left click = fire bar, hold right click = zoom.'
Say 'First launch: MelonLoader prepares the game once. It needs an internet connection and can take'
Say 'a few minutes; a console window shows the progress. Later launches start normally.'
Say 'To remove the mod, run RaotRifle\Uninstall.bat in the game folder.'
Finish 0
