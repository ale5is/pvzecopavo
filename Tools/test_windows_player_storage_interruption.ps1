# Run from an elevated Windows PowerShell session with a disposable Player build
# whose CompanyName/ProductName are unique. The script verifies that identity,
# uses a unique Program Files install, and only cleans its marked test paths on PASS.
param(
    [Parameter(Mandatory = $true)]
    [string]$PlayerPath,
    [Parameter(Mandatory = $true)]
    [string]$CompanyName,
    [Parameter(Mandatory = $true)]
    [string]$ProductName,
    [long]$FileSizeBytes = 1073741824,
    [int]$InterruptTimeoutSeconds = 120,
    [int]$RecoveryTimeoutSeconds = 180
)

$ErrorActionPreference = 'Stop'

if ($FileSizeBytes -lt 268435456) {
    throw 'FileSizeBytes must be at least 256 MiB to expose the atomic-copy interruption window.'
}

$resolvedPlayer = (Resolve-Path -LiteralPath $PlayerPath).Path
$buildRoot = Split-Path -Parent $resolvedPlayer
$dataFolder = [IO.Path]::GetFileNameWithoutExtension($resolvedPlayer) + '_Data'
$globalManagers = Join-Path (Join-Path $buildRoot $dataFolder) 'globalgamemanagers'
if (-not (Test-Path -LiteralPath $globalManagers -PathType Leaf)) {
    throw "Player data file not found: $globalManagers"
}

$globalText = [Text.Encoding]::UTF8.GetString([IO.File]::ReadAllBytes($globalManagers))
if (-not $globalText.Contains($CompanyName) -or -not $globalText.Contains($ProductName)) {
    throw 'The supplied Player build does not contain the requested isolated CompanyName/ProductName identity.'
}

$token = [guid]::NewGuid().ToString('N')
$installRoot = Join-Path $env:ProgramFiles ('PvZStorageInterrupt-' + $token)
$persistentRoot = Join-Path $env:USERPROFILE (Join-Path 'AppData\LocalLow' (Join-Path $CompanyName $ProductName))
$ownedMarker = '.pavo-player-storage-interruption-owned'
$legacySaves = Join-Path $installRoot 'saves'
$legacyCustom = Join-Path $installRoot 'custom\ProgramFilesInterruptProbe'
$sourceFile = Join-Path $legacyCustom 'large.bin'
$sourceSaveSentinel = Join-Path $legacySaves 'ProgramFilesInterruptProbe.txt'
$sourceCustomSentinel = Join-Path $legacyCustom 'README-probe.txt'
$destinationDirectory = Join-Path $persistentRoot 'custom\ProgramFilesInterruptProbe'
$destinationFile = Join-Path $destinationDirectory 'large.bin'
$destinationSaveSentinel = Join-Path $persistentRoot 'saves\ProgramFilesInterruptProbe.txt'
$destinationCustomSentinel = Join-Path $destinationDirectory 'README-probe.txt'
$completeMarker = Join-Path $persistentRoot 'legacy-migration-complete.txt'
$incompleteMarker = Join-Path $persistentRoot 'legacy-migration-incomplete.txt'
$playerLog = Join-Path $persistentRoot 'Player.log'
$playerExe = Join-Path $installRoot ([IO.Path]::GetFileName($resolvedPlayer))
$logRoot = Join-Path (Split-Path -Parent $PSScriptRoot) 'Logs'
$firstLog = Join-Path $logRoot ('programfiles-player-interruption-' + $token + '-first.log')
$secondLog = Join-Path $logRoot ('programfiles-player-interruption-' + $token + '-second.log')
$firstProcess = $null
$secondProcess = $null
$success = $false
$interruptedTemporary = $null

if (Test-Path -LiteralPath $installRoot) {
    throw "Refusing to overwrite existing Program Files test directory: $installRoot"
}
if (Test-Path -LiteralPath $persistentRoot) {
    throw "Refusing to overwrite existing LocalLow data: $persistentRoot"
}
if (Get-Process -Name ([IO.Path]::GetFileNameWithoutExtension($resolvedPlayer)) -ErrorAction SilentlyContinue) {
    throw 'A Player process with this executable name is already running.'
}

try {
    Copy-Item -LiteralPath $buildRoot -Destination $installRoot -Recurse -Force
    [IO.File]::WriteAllText((Join-Path $installRoot $ownedMarker), 'Owned by test_windows_player_storage_interruption.ps1')
    New-Item -ItemType Directory -Path $legacySaves, $legacyCustom -Force | Out-Null
    [IO.File]::WriteAllText($sourceSaveSentinel, 'legacy saves sentinel')
    [IO.File]::WriteAllText($sourceCustomSentinel, 'legacy custom sentinel')

    $random = [Security.Cryptography.RandomNumberGenerator]::Create()
    $buffer = New-Object byte[] (1024 * 1024)
    $stream = New-Object IO.FileStream(
        $sourceFile,
        [IO.FileMode]::CreateNew,
        [IO.FileAccess]::Write,
        [IO.FileShare]::None,
        $buffer.Length,
        [IO.FileOptions]::WriteThrough
    )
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
        throw 'Legacy source file size mismatch.'
    }

    Write-Output 'Starting first isolated Player launch from Program Files.'
    $firstProcess = Start-Process -FilePath $playerExe -WorkingDirectory $installRoot -WindowStyle Minimized -PassThru
    $interruptDeadline = (Get-Date).AddSeconds($InterruptTimeoutSeconds)
    while ((Get-Date) -lt $interruptDeadline) {
        $firstProcess.Refresh()
        if ($firstProcess.HasExited) {
            throw 'Player exited before the migration temporary file was observed.'
        }

        if (Test-Path -LiteralPath $destinationDirectory) {
            $temporary = Get-ChildItem -LiteralPath $destinationDirectory -Filter 'large.bin.legacy-migration-*.tmp' -File -ErrorAction SilentlyContinue | Select-Object -First 1
            if ($temporary -and $temporary.Length -gt 1048576 -and -not (Test-Path -LiteralPath $destinationFile) -and -not (Test-Path -LiteralPath $completeMarker)) {
                $interruptedTemporary = $temporary.FullName
                Stop-Process -Id $firstProcess.Id -Force
                $firstProcess.WaitForExit()
                break
            }
        }
        Start-Sleep -Milliseconds 5
    }

    if (-not $interruptedTemporary) {
        throw 'Could not terminate the actual Player before its first migration atomic rename.'
    }
    if (-not (Test-Path -LiteralPath $sourceFile) -or
        -not (Test-Path -LiteralPath $interruptedTemporary) -or
        (Test-Path -LiteralPath $destinationFile) -or
        (Test-Path -LiteralPath $completeMarker)) {
        throw 'First Player interruption left an unexpected source/temp/final/marker state.'
    }

    New-Item -ItemType Directory -Path $persistentRoot -Force | Out-Null
    [IO.File]::WriteAllText((Join-Path $persistentRoot $ownedMarker), 'Owned by test_windows_player_storage_interruption.ps1')
    if (Test-Path -LiteralPath $playerLog) {
        Copy-Item -LiteralPath $playerLog -Destination $firstLog -Force
    }
    Write-Output ('First Player process killed before final rename; temporary length=' + (Get-Item -LiteralPath $interruptedTemporary).Length)

    Write-Output 'Restarting isolated Player to verify migration recovery.'
    $secondProcess = Start-Process -FilePath $playerExe -WorkingDirectory $installRoot -WindowStyle Minimized -PassThru
    $recoveryDeadline = (Get-Date).AddSeconds($RecoveryTimeoutSeconds)
    while ((Get-Date) -lt $recoveryDeadline) {
        $secondProcess.Refresh()
        if (Test-Path -LiteralPath $completeMarker) {
            break
        }
        if ($secondProcess.HasExited) {
            throw 'Player exited before writing the migration completion marker on restart.'
        }
        Start-Sleep -Milliseconds 250
    }

    if (-not (Test-Path -LiteralPath $completeMarker)) {
        throw 'Restarted Player did not write the migration completion marker.'
    }
    if (-not $secondProcess.HasExited) {
        Stop-Process -Id $secondProcess.Id -Force
        $secondProcess.WaitForExit()
    }
    if (Test-Path -LiteralPath $playerLog) {
        Copy-Item -LiteralPath $playerLog -Destination $secondLog -Force
    }

    if (-not (Test-Path -LiteralPath $destinationFile) -or
        (Get-Item -LiteralPath $destinationFile).Length -ne $FileSizeBytes -or
        -not (Test-Path -LiteralPath $sourceFile) -or
        -not (Test-Path -LiteralPath $interruptedTemporary) -or
        (Test-Path -LiteralPath $incompleteMarker)) {
        throw 'Recovered Player migration failed final file/marker/source/orphan assertions.'
    }

    $sourceHash = (Get-FileHash -LiteralPath $sourceFile -Algorithm SHA256).Hash
    $destinationHash = (Get-FileHash -LiteralPath $destinationFile -Algorithm SHA256).Hash
    if ($sourceHash -ne $destinationHash) {
        throw 'Recovered Player destination hash differs from the legacy source.'
    }
    if ((Get-Content -LiteralPath $destinationSaveSentinel -Raw) -ne 'legacy saves sentinel' -or
        (Get-Content -LiteralPath $destinationCustomSentinel -Raw) -ne 'legacy custom sentinel') {
        throw 'Recovered Player migration did not preserve the saves/custom sentinels.'
    }

    $success = $true
    Write-Output ('Source SHA-256: ' + $sourceHash)
    Write-Output ('Destination SHA-256: ' + $destinationHash)
    Write-Output 'PASS: actual Windows Player was killed before atomic rename; restart recovered, destination hash matched source, completion marker exists, and source plus orphan temporary file survived.'
    Write-Output ('Player logs: ' + $firstLog + ' ; ' + $secondLog)
}
finally {
    foreach ($process in @($firstProcess, $secondProcess)) {
        if ($process -and -not $process.HasExited) {
            Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
            $process.WaitForExit()
        }
    }

    if ($success -and (Test-Path -LiteralPath (Join-Path $installRoot $ownedMarker))) {
        Remove-Item -LiteralPath $installRoot -Recurse -Force
    }
    if ($success -and (Test-Path -LiteralPath (Join-Path $persistentRoot $ownedMarker))) {
        Remove-Item -LiteralPath $persistentRoot -Recurse -Force
    }
    if (-not $success) {
        Write-Warning ('Player interruption artifacts retained for diagnosis. Install=' + $installRoot + ' LocalLow=' + $persistentRoot)
    }
}
