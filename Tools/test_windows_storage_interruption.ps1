param(
    [long]$FileSizeBytes = 1073741824
)

$ErrorActionPreference = 'Stop'

if ($env:OS -ne 'Windows_NT') {
    throw 'This interruption test requires Windows.'
}
if ($FileSizeBytes -lt 268435456) {
    throw 'Use at least a 256 MiB source file so the test can interrupt during the atomic copy.'
}

$migratorSource = Join-Path (Split-Path -Parent $PSScriptRoot) 'Assets\Scripts\00_Core\LegacyWindowsStorageMigrator.cs'
if (-not (Test-Path -LiteralPath $migratorSource -PathType Leaf)) {
    throw "LegacyWindowsStorageMigrator source not found: $migratorSource"
}

$root = Join-Path $env:TEMP ('PvZStorageInterruption-' + [guid]::NewGuid().ToString('N'))
$legacyRoot = Join-Path $root 'legacy-install'
$persistentRoot = Join-Path $root 'persistent-data'
$sourceDirectory = Join-Path $legacyRoot 'saves\InterruptProbe'
$destinationDirectory = Join-Path $persistentRoot 'saves\InterruptProbe'
$sourceFile = Join-Path $sourceDirectory 'large.bin'
$destinationFile = Join-Path $destinationDirectory 'large.bin'
$childScript = Join-Path $root 'Run-MigrationChild.ps1'
$childOutput = Join-Path $root 'migration-child.stdout.log'
$childError = Join-Path $root 'migration-child.stderr.log'
$firstResult = Join-Path $root 'first-result.txt'
$retryResult = Join-Path $root 'retry-result.txt'
$child = $null
$retry = $null
$success = $false

$childSource = @'
param(
    [string]$MigratorSource,
    [string]$LegacyRoot,
    [string]$PersistentRoot,
    [string]$ResultPath
)

$ErrorActionPreference = 'Stop'
Add-Type -Path $MigratorSource
$result = [LegacyWindowsStorageMigrator]::Migrate($LegacyRoot, $PersistentRoot, $null, $null)
[System.IO.File]::WriteAllText(
    $ResultPath,
    'Success=' + $result.Success + ';Required=' + $result.Required + ';Error=' + $result.Error)
if (-not $result.Success) {
    exit 1
}
'@

function Start-MigrationChild {
    param([string]$ResultPath)

    $arguments = '-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "{0}" "{1}" "{2}" "{3}" "{4}"' -f `
        $childScript, $migratorSource, $legacyRoot, $persistentRoot, $ResultPath
    return Start-Process -FilePath (Join-Path $PSHOME 'powershell.exe') `
        -ArgumentList $arguments `
        -WorkingDirectory $root `
        -WindowStyle Hidden `
        -RedirectStandardOutput $childOutput `
        -RedirectStandardError $childError `
        -PassThru
}

try {
    New-Item -ItemType Directory -Path $sourceDirectory -Force | Out-Null
    [System.IO.File]::WriteAllText((Join-Path $root '.pavo-storage-interruption-test-owned'), 'owned by test_windows_storage_interruption.ps1')
    [System.IO.File]::WriteAllText($childScript, $childSource)

    $random = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    $buffer = New-Object byte[] (1024 * 1024)
    $stream = New-Object System.IO.FileStream(
        $sourceFile,
        [System.IO.FileMode]::CreateNew,
        [System.IO.FileAccess]::Write,
        [System.IO.FileShare]::None,
        $buffer.Length,
        [System.IO.FileOptions]::WriteThrough)
    try {
        [long]$remaining = $FileSizeBytes
        while ($remaining -gt 0) {
            $random.GetBytes($buffer)
            $count = $buffer.Length
            if ($remaining -lt $buffer.Length) {
                $count = [int]$remaining
            }
            $stream.Write($buffer, 0, $count)
            $remaining -= $count
        }
        $stream.Flush($true)
    }
    finally {
        $stream.Dispose()
        $random.Dispose()
    }
    if ((Get-Item -LiteralPath $sourceFile).Length -ne $FileSizeBytes) {
        throw 'Could not create the large source file used to interrupt the migration.'
    }

    $child = Start-MigrationChild -ResultPath $firstResult
    $deadline = (Get-Date).AddSeconds(90)
    $interruptedTemporary = $null
    while ((Get-Date) -lt $deadline) {
        $child.Refresh()
        if ($child.HasExited) {
            break
        }

        $temporary = Get-ChildItem -LiteralPath $destinationDirectory `
            -Filter 'large.bin.legacy-migration-*.tmp' -File -ErrorAction SilentlyContinue |
            Select-Object -First 1
        if ($temporary -and $temporary.Length -gt 1048576 -and -not (Test-Path -LiteralPath $destinationFile)) {
            $interruptedTemporary = $temporary.FullName
            Stop-Process -Id $child.Id -Force
            $child.WaitForExit()
            break
        }
        Start-Sleep -Milliseconds 5
    }

    if ([string]::IsNullOrEmpty($interruptedTemporary)) {
        if ($child -and -not $child.HasExited) {
            Stop-Process -Id $child.Id -Force
            $child.WaitForExit()
        }
        throw 'The child migration completed or exited before the test could interrupt an in-progress temporary copy.'
    }

    $completeMarker = Join-Path $persistentRoot 'legacy-migration-complete.txt'
    $incompleteMarker = Join-Path $persistentRoot 'legacy-migration-incomplete.txt'
    if (-not (Test-Path -LiteralPath $sourceFile) -or
        (Test-Path -LiteralPath $destinationFile) -or
        (Test-Path -LiteralPath $completeMarker) -or
        -not (Test-Path -LiteralPath $interruptedTemporary)) {
        throw 'The interrupted migration did not leave the expected source/temp/no-final state.'
    }
    Write-Output ('Interrupted temporary length: ' + (Get-Item -LiteralPath $interruptedTemporary).Length + ' / ' + $FileSizeBytes)

    $retry = Start-MigrationChild -ResultPath $retryResult
    if (-not $retry.WaitForExit(180000)) {
        Stop-Process -Id $retry.Id -Force
        $retry.WaitForExit()
        throw 'The retry process did not finish within 180 seconds.'
    }
    $retry.Refresh()
    $retryText = if (Test-Path -LiteralPath $retryResult) { [System.IO.File]::ReadAllText($retryResult) } else { '' }
    Write-Output ('Retry migration result: ' + $retryText)
    if ($retryText -notmatch 'Success=True' -or
        -not (Test-Path -LiteralPath $destinationFile) -or
        (Get-Item -LiteralPath $destinationFile).Length -ne $FileSizeBytes -or
        -not (Test-Path -LiteralPath $completeMarker) -or
        (Test-Path -LiteralPath $incompleteMarker) -or
        -not (Test-Path -LiteralPath $sourceFile) -or
        -not (Test-Path -LiteralPath $interruptedTemporary)) {
        throw "Retry did not recover atomically from the interrupted copy. result=$retryText"
    }

    $success = $true
    Write-Output 'PASS: migration process was killed after the temporary file write but before CopyFileAtomically final rename; the source and orphan temp survived; retry ignored the orphan, copied/verified the destination, and wrote the completion marker.'
}
finally {
    foreach ($process in @($child, $retry)) {
        if ($process -and -not $process.HasExited) {
            Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
            $process.WaitForExit()
        }
    }

    if ($success -and (Test-Path -LiteralPath (Join-Path $root '.pavo-storage-interruption-test-owned'))) {
        Remove-Item -LiteralPath $root -Recurse -Force
    }
    elseif (Test-Path -LiteralPath $root) {
        Write-Warning "Migration interruption artifacts retained for diagnosis: $root"
    }
}
