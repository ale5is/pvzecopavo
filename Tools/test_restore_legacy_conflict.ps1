$ErrorActionPreference = 'Stop'

$restoreScript = Join-Path $PSScriptRoot 'restore_legacy_conflict.ps1'
$testRoot = Join-Path ([System.IO.Path]::GetTempPath()) ('pvz-legacy-restore-test-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $testRoot | Out-Null

try {
    $conflict = Join-Path $testRoot 'Player.config.legacy-conflict'
    $destination = Join-Path $testRoot 'Player.config'
    [System.IO.File]::WriteAllText($conflict, 'original-profile-payload')

    & $restoreScript -ConflictFile $conflict
    if (-not (Test-Path -LiteralPath $destination -PathType Leaf)) {
        throw 'Expected destination file was not created.'
    }

    $sourceHash = (Get-FileHash -LiteralPath $conflict -Algorithm SHA256).Hash
    $destinationHash = (Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash
    if ($sourceHash -ne $destinationHash) {
        throw 'Restored file does not match the conflict source.'
    }

    # Idempotent retry must preserve identical content.
    & $restoreScript -ConflictFile $conflict

    [System.IO.File]::WriteAllText($destination, 'newer-destination-payload')
    $beforeHash = (Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash
    $overwriteBlocked = $false
    try {
        & $restoreScript -ConflictFile $conflict
    }
    catch {
        $overwriteBlocked = $true
    }
    if (-not $overwriteBlocked) {
        throw 'Restore did not reject a different existing destination.'
    }
    $afterHash = (Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash
    if ($beforeHash -ne $afterHash) {
        throw 'Restore overwrote the different destination.'
    }

    Write-Output 'Legacy conflict restore tests: PASS (restore, idempotent retry, overwrite refusal).'
}
finally {
    Remove-Item -LiteralPath $testRoot -Recurse -Force
}
