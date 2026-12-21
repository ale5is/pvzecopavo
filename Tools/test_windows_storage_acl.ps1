$ErrorActionPreference = 'Stop'

$rootPath = Split-Path -Parent $PSScriptRoot
$migratorPath = Join-Path $rootPath 'Assets/Scripts/00_Core/LegacyWindowsStorageMigrator.cs'
$migratorSource = Get-Content -LiteralPath $migratorPath -Raw
Add-Type -TypeDefinition $migratorSource -Language CSharp

$identity = [System.Security.Principal.WindowsIdentity]::GetCurrent().Name
$icacls = Join-Path $env:SystemRoot 'System32/icacls.exe'

function Set-DenyRule([string]$Path, [string]$Rights) {
    $rule = "${identity}:(OI)(CI)($Rights)"
    & $icacls $Path /deny $rule /C | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "Could not apply the temporary ACL denial to '$Path'."
    }
}

function Remove-DenyRule([string]$Path) {
    & $icacls $Path /remove:d $identity /C | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "Could not restore the temporary ACL on '$Path'."
    }
}

$root = Join-Path $env:TEMP ('PvZLegacyStorageAcl-' + [guid]::NewGuid().ToString('N'))
$legacy = Join-Path $root 'legacy'
$legacySaves = Join-Path $legacy 'saves'
$persistentReadDenied = Join-Path $root 'persistent-read-denied'
$persistentWriteDenied = Join-Path $root 'persistent-write-denied'
$readDeniedApplied = $false
$writeDeniedApplied = $false
$programFilesRoot = Join-Path $env:ProgramFiles ('PvZLegacyStorageProgramFiles-' + [guid]::NewGuid().ToString('N'))
$programFilesRootCreated = $false

try {
    New-Item -ItemType Directory -Path $legacySaves, $persistentReadDenied, $persistentWriteDenied -Force | Out-Null

    $readDeniedSource = Join-Path $legacySaves 'read-denied-profile.dat'
    Set-Content -LiteralPath $readDeniedSource -Value 'legacy source must survive an ACL failure' -NoNewline
    Set-DenyRule $legacySaves 'RX'
    $readDeniedApplied = $true

    $readResult = [LegacyWindowsStorageMigrator]::Migrate($legacy, $persistentReadDenied, $null, $null)

    Remove-DenyRule $legacySaves
    $readDeniedApplied = $false

    $readSourcePreserved = [System.IO.File]::Exists($readDeniedSource) -and
        [System.IO.File]::ReadAllText($readDeniedSource) -eq 'legacy source must survive an ACL failure'
    $readIncompleteMarker = [System.IO.File]::Exists((Join-Path $persistentReadDenied 'legacy-migration-incomplete.txt'))
    $readCompleteMarker = [System.IO.File]::Exists((Join-Path $persistentReadDenied 'legacy-migration-complete.txt'))

    if ($readResult.Success -or -not $readResult.Required -or
        -not $readSourcePreserved -or -not $readIncompleteMarker -or $readCompleteMarker) {
        throw 'Read-denied legacy source did not fail closed or preserve its original data.'
    }

    Write-Output 'PASS: denied legacy source read blocks migration, writes incomplete marker and preserves source.'

    $writeDeniedSource = Join-Path $legacySaves 'write-denied-profile.dat'
    Set-Content -LiteralPath $writeDeniedSource -Value 'legacy source must survive a destination ACL failure' -NoNewline
    Set-DenyRule $persistentWriteDenied 'W'
    $writeDeniedApplied = $true

    $writeResult = [LegacyWindowsStorageMigrator]::Migrate($legacy, $persistentWriteDenied, $null, $null)

    Remove-DenyRule $persistentWriteDenied
    $writeDeniedApplied = $false

    $writeSourcePreserved = [System.IO.File]::Exists($writeDeniedSource) -and
        [System.IO.File]::ReadAllText($writeDeniedSource) -eq 'legacy source must survive a destination ACL failure'
    $destinationCopy = [System.IO.File]::Exists((Join-Path $persistentWriteDenied 'saves/write-denied-profile.dat'))

    if ($writeResult.Success -or -not $writeResult.Required -or
        -not $writeSourcePreserved -or $destinationCopy) {
        throw 'Write-denied persistent destination did not fail closed or preserve its source.'
    }

    Write-Output 'PASS: denied persistent destination blocks migration without losing the original source.'

    try {
        $programFilesSaves = Join-Path $programFilesRoot 'saves\ProfileA'
        $programFilesCustom = Join-Path $programFilesRoot 'custom\maps'
        New-Item -ItemType Directory -Path $programFilesSaves, $programFilesCustom -Force -ErrorAction Stop | Out-Null
        $programFilesRootCreated = $true
        $programFilesSource = Join-Path $programFilesSaves 'Player.config'
        $programFilesMap = Join-Path $programFilesCustom 'map.json'
        Set-Content -LiteralPath $programFilesSource -Value 'Program Files legacy profile' -NoNewline
        Set-Content -LiteralPath $programFilesMap -Value '{"map":"ProgramFilesProbe"}' -NoNewline
        $programFilesPersistent = Join-Path $root 'persistent-from-program-files'
        $programFilesResult = [LegacyWindowsStorageMigrator]::Migrate($programFilesRoot, $programFilesPersistent, $null, $null)
        $programFilesProfileCopy = Join-Path $programFilesPersistent 'saves\ProfileA\Player.config'
        $programFilesMapCopy = Join-Path $programFilesPersistent 'custom\maps\map.json'
        if (-not $programFilesResult.Success -or
            -not [System.IO.File]::Exists($programFilesSource) -or
            -not [System.IO.File]::Exists($programFilesMap) -or
            -not [System.IO.File]::Exists($programFilesProfileCopy) -or
            -not [System.IO.File]::Exists($programFilesMapCopy) -or
            [System.IO.File]::ReadAllText($programFilesProfileCopy) -ne 'Program Files legacy profile' -or
            -not [System.IO.File]::Exists((Join-Path $programFilesPersistent 'legacy-migration-complete.txt'))) {
            throw 'Program Files install-root migration did not copy and verify the legacy data.'
        }
        Write-Output 'PASS: Program Files legacy install data migrates to the writable persistent root without deleting the source.'
    }
    catch [System.UnauthorizedAccessException] {
        Write-Output 'SKIP: Program Files migration probe requires permission to create its isolated test directory.'
    }
    catch [System.Security.SecurityException] {
        Write-Output 'SKIP: Program Files migration probe was blocked by the current Windows security policy.'
    }
}
finally {
    if ($readDeniedApplied) {
        Remove-DenyRule $legacySaves
    }
    if ($writeDeniedApplied) {
        Remove-DenyRule $persistentWriteDenied
    }
    if ($programFilesRootCreated -and (Test-Path -LiteralPath $programFilesRoot)) {
        Remove-Item -LiteralPath $programFilesRoot -Recurse -Force
    }
    if (Test-Path -LiteralPath $root) {
        Remove-Item -LiteralPath $root -Recurse -Force
    }
}
