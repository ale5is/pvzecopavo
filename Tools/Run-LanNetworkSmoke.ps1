param(
    [Parameter(Mandatory = $true)]
    [string]$PlayerPath,
    [ValidateRange(1, 65535)]
    [int]$Port = 7777,
    [ValidateRange(35, 300)]
    [int]$TimeoutSeconds = 60,
    [string]$OpenSslPath = '',
    [switch]$KeepArtifacts
)

$ErrorActionPreference = 'Stop'

$resolvedPlayer = (Resolve-Path -LiteralPath $PlayerPath).Path
if (-not (Test-Path -LiteralPath $resolvedPlayer -PathType Leaf) -or
    [System.IO.Path]::GetExtension($resolvedPlayer) -ne '.exe') {
    throw "PlayerPath must point to a Windows Player executable: $PlayerPath"
}

$generator = Join-Path $PSScriptRoot 'New-LanCertificate.ps1'
if (-not (Test-Path -LiteralPath $generator -PathType Leaf)) {
    throw "LAN certificate generator is missing: $generator"
}

function Quote-ProcessArgument([string]$Value) {
    '"' + $Value + '"'
}

function Assert-UdpPortAvailable([int]$LocalPort) {
    if (Get-Command Get-NetUDPEndpoint -ErrorAction SilentlyContinue) {
        $listeners = @(Get-NetUDPEndpoint -LocalPort $LocalPort -ErrorAction SilentlyContinue)
        if ($listeners.Count -gt 0) {
            $owners = ($listeners | ForEach-Object { "PID=$($_.OwningProcess) $($_.LocalAddress):$($_.LocalPort)" }) -join '; '
            throw "UDP port $LocalPort is already bound: $owners"
        }
        return
    }

    $listeners = @(netstat.exe -ano -p udp | Select-String -Pattern (":$LocalPort\s+\*:\*"))
    if ($listeners.Count -gt 0) {
        throw "UDP port $LocalPort appears in netstat and cannot be safely reused."
    }
}

function Wait-ForLogMarker(
    [System.Diagnostics.Process]$Process,
    [string]$LogPath,
    [string]$Marker,
    [int]$WaitSeconds) {
    $deadline = [DateTime]::UtcNow.AddSeconds($WaitSeconds)
    while ([DateTime]::UtcNow -lt $deadline) {
        $Process.Refresh()
        if ($Process.HasExited) {
            throw "Player exited before marker '$Marker' (exit=$($Process.ExitCode)); log: $LogPath"
        }
        if (Test-Path -LiteralPath $LogPath -PathType Leaf) {
            if (Select-String -LiteralPath $LogPath -SimpleMatch -Pattern $Marker -Quiet) {
                return
            }
            if (Select-String -LiteralPath $LogPath -SimpleMatch -Pattern '[PAVO_LAN_SMOKE] FAIL' -Quiet) {
                throw "Player reported a smoke failure before '$Marker'; log: $LogPath"
            }
        }
        Start-Sleep -Milliseconds 250
    }
    throw "Timed out waiting for '$Marker'; log: $LogPath"
}

function Wait-ForProcessExit(
    [System.Diagnostics.Process]$First,
    [System.Diagnostics.Process]$Second,
    [int]$WaitSeconds) {
    $deadline = [DateTime]::UtcNow.AddSeconds($WaitSeconds)
    while ([DateTime]::UtcNow -lt $deadline) {
        $First.Refresh()
        $Second.Refresh()
        if ($First.HasExited -and $Second.HasExited) {
            return $true
        }
        Start-Sleep -Milliseconds 250
    }
    return $false
}

Assert-UdpPortAvailable -LocalPort $Port

$tempRoot = [System.IO.Path]::GetFullPath((Join-Path ([System.IO.Path]::GetTempPath()) (
    'Pavo-LanSmoke-' + [guid]::NewGuid().ToString('N'))))
$markerPath = Join-Path $tempRoot '.pavo-lan-smoke-owned'
$hostSave = Join-Path $tempRoot 'host-save'
$clientSave = Join-Path $tempRoot 'client-save'
$hostSecurity = Join-Path $tempRoot 'host-security'
$clientSecurity = Join-Path $tempRoot 'client-security'
$hostLog = Join-Path $tempRoot 'host-player.log'
$clientLog = Join-Path $tempRoot 'client-player.log'
$nonce = [guid]::NewGuid().ToString('N').Substring(0, 12)
$hostProcess = $null
$clientProcess = $null
$success = $false

try {
    New-Item -ItemType Directory -Path $tempRoot | Out-Null
    [System.IO.File]::WriteAllText($markerPath, $nonce)
    New-Item -ItemType Directory -Path $hostSave, $clientSave, $hostSecurity, $clientSecurity | Out-Null

if ($PSVersionTable.PSVersion.Major -ge 7 -or [string]::IsNullOrWhiteSpace($OpenSslPath)) {
        & $generator -OutputDirectory $hostSecurity
    }
    else {
        if ([string]::IsNullOrWhiteSpace($OpenSslPath) -or
            -not (Test-Path -LiteralPath $OpenSslPath -PathType Leaf)) {
            throw 'PowerShell 5.1 requires -OpenSslPath (OpenSSL 1.1.1+); PowerShell 7+ uses New-LanCertificate.ps1.'
        }

        $certificatePath = Join-Path $hostSecurity 'lan-server-cert.pem'
        $privateKeyPath = Join-Path $hostSecurity 'lan-server-key.pem'
        & $OpenSslPath req -x509 -newkey rsa:2048 -keyout $privateKeyPath -out $certificatePath `
            -sha256 -days 3650 -nodes -subj '/CN=pavo-lan-host' `
            -addext 'subjectAltName=DNS:pavo-lan-host' `
            -addext 'basicConstraints=critical,CA:TRUE' `
            -addext 'keyUsage=critical,digitalSignature,keyEncipherment,keyCertSign' `
            -addext 'extendedKeyUsage=serverAuth'
        if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $certificatePath) -or
            -not (Test-Path -LiteralPath $privateKeyPath)) {
            throw 'OpenSSL failed to generate the temporary LAN certificate and private key.'
        }

        $identity = [System.Security.Principal.WindowsIdentity]::GetCurrent().Name
        & icacls.exe $hostSecurity /inheritance:r /grant:r "$identity`:(OI)(CI)F" | Out-Null
        if ($LASTEXITCODE -ne 0) {
            throw 'Could not restrict the generated host DTLS key directory to the current Windows identity.'
        }
    }
    Copy-Item -LiteralPath (Join-Path $hostSecurity 'lan-server-cert.pem') `
        -Destination (Join-Path $clientSecurity 'lan-server-cert.pem')
    if (Test-Path -LiteralPath (Join-Path $clientSecurity 'lan-server-key.pem')) {
        throw 'The client security directory must never receive the host private key.'
    }
    if ((Get-FileHash -LiteralPath (Join-Path $hostSecurity 'lan-server-cert.pem')).Hash -ne
        (Get-FileHash -LiteralPath (Join-Path $clientSecurity 'lan-server-cert.pem')).Hash) {
        throw 'The client public certificate copy does not match the generated host certificate.'
    }

    $hostArguments = @(
        '-logFile', (Quote-ProcessArgument $hostLog),
        '--pavo-lan-smoke', '--role', 'host',
        '--port', $Port.ToString(),
        '--timeout-seconds', $TimeoutSeconds.ToString(),
        '--save-dir', (Quote-ProcessArgument $hostSave),
        '--security-dir', (Quote-ProcessArgument $hostSecurity),
        '--session-nonce', $nonce
    ) -join ' '

    $clientArguments = @(
        '-logFile', (Quote-ProcessArgument $clientLog),
        '--pavo-lan-smoke', '--role', 'client',
        '--port', $Port.ToString(),
        '--timeout-seconds', $TimeoutSeconds.ToString(),
        '--save-dir', (Quote-ProcessArgument $clientSave),
        '--security-dir', (Quote-ProcessArgument $clientSecurity),
        '--session-nonce', $nonce,
        '--host-address', '127.0.0.1'
    ) -join ' '

    $playerWorkingDirectory = Split-Path -Parent $resolvedPlayer
    $hostProcess = Start-Process -FilePath $resolvedPlayer -ArgumentList $hostArguments `
        -WorkingDirectory $playerWorkingDirectory -PassThru
    Wait-ForLogMarker -Process $hostProcess -LogPath $hostLog `
        -Marker '[PAVO_LAN_SMOKE] BUILD_ID=pvzecopavo-lan-additive-sync-20261221.7' -WaitSeconds 30
    Wait-ForLogMarker -Process $hostProcess -LogPath $hostLog `
        -Marker ("[PAVO_LAN_SMOKE] HOST_STARTED port=$Port") -WaitSeconds ($TimeoutSeconds + 10)

    $clientProcess = Start-Process -FilePath $resolvedPlayer -ArgumentList $clientArguments `
        -WorkingDirectory $playerWorkingDirectory -PassThru
    Wait-ForLogMarker -Process $clientProcess -LogPath $clientLog `
        -Marker '[PAVO_LAN_SMOKE] BUILD_ID=pvzecopavo-lan-additive-sync-20261221.7' -WaitSeconds 30

    if (-not (Wait-ForProcessExit -First $hostProcess -Second $clientProcess -WaitSeconds ($TimeoutSeconds + 20))) {
        throw "Timed out waiting for both Player processes. HostPID=$($hostProcess.Id) ClientPID=$($clientProcess.Id)"
    }

    $hostProcess.Refresh()
    $clientProcess.Refresh()
    if ($hostProcess.ExitCode -ne 0 -or $clientProcess.ExitCode -ne 0) {
        throw "Player exit codes were host=$($hostProcess.ExitCode), client=$($clientProcess.ExitCode)."
    }

    $hostPass = "[PAVO_LAN_SMOKE] PASS role=host nonce=$nonce"
    $clientPass = "[PAVO_LAN_SMOKE] PASS role=client nonce=$nonce"
    if (-not (Test-Path -LiteralPath $hostLog -PathType Leaf) -or
        -not (Select-String -LiteralPath $hostLog -SimpleMatch -Pattern $hostPass -Quiet)) {
        throw "Host PASS marker is missing: $hostLog"
    }
    if (-not (Test-Path -LiteralPath $clientLog -PathType Leaf) -or
        -not (Select-String -LiteralPath $clientLog -SimpleMatch -Pattern $clientPass -Quiet)) {
        throw "Client PASS marker is missing: $clientLog"
    }
    if (-not (Select-String -LiteralPath $hostLog -SimpleMatch -Pattern '[PAVO_LAN_SMOKE] SERVER_SCENE_SYNC_MODE=Additive' -Quiet)) {
        throw 'Host did not confirm additive initial client scene synchronization.'
    }
    if (-not (Select-String -LiteralPath $hostLog -Pattern '\[PAVO_LAN_SMOKE\] TRANSPORT_SECURITY role=host-poststart .* encryption=True' -Quiet)) {
        throw 'Host did not prove that the configured UTP transport retained DTLS after StartHost.'
    }
    if (-not (Select-String -LiteralPath $clientLog -Pattern '\[PAVO_LAN_SMOKE\] TRANSPORT_SECURITY role=client-poststart .* encryption=True' -Quiet)) {
        throw 'Client did not prove that the configured UTP transport retained DTLS after StartClient.'
    }
    if (-not (Select-String -LiteralPath $clientLog -SimpleMatch -Pattern '[PAVO_LAN_SMOKE] SCENE_SYNC_REUSE_PASS' -Quiet)) {
        throw 'Client did not confirm reuse of the preloaded scene set without duplicate runtime owners.'
    }
    if ((Select-String -LiteralPath $hostLog -SimpleMatch -Pattern '[PAVO_LAN_SMOKE] FAIL' -Quiet) -or
        (Select-String -LiteralPath $clientLog -SimpleMatch -Pattern '[PAVO_LAN_SMOKE] FAIL' -Quiet)) {
        throw 'A Player log contains a failure marker despite its exit code.'
    }

    foreach ($saveDirectory in @($hostSave, $clientSave)) {
        if (@(Get-ChildItem -LiteralPath $saveDirectory -File -Recurse -Force).Count -ne 0) {
            throw "Smoke created persistent profile/save files in isolated root: $saveDirectory"
        }
    }

    $success = $true
    Write-Output 'Two-process Windows Player LAN/DTLS smoke: PASS'
    Write-Output "Port: $Port  Session: $nonce  HostPID: $($hostProcess.Id)  ClientPID: $($clientProcess.Id)"
    Write-Output 'Handshake: host observed 2 connected clients + client player name; client observed ConnectionEstablished + isOnline.'
    Write-Output 'Scene sync: NGO additive synchronization reused the 10 preloaded scenes and preserved one runtime owner per service.'
    Write-Output 'Persistence: both isolated save roots remained file-free; client received only the public certificate.'
}
finally {
    $allProcessesStopped = $true
    foreach ($process in @($clientProcess, $hostProcess)) {
        if ($process -ne $null) {
            try {
                $process.Refresh()
                if (-not $process.HasExited) {
                    Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
                    if (-not $process.WaitForExit(5000)) {
                        $allProcessesStopped = $false
                    }
                }
                $process.Refresh()
                if (-not $process.HasExited) { $allProcessesStopped = $false }
            }
            catch {
                $allProcessesStopped = $false
                Write-Warning "Could not confirm exit for spawned Player PID $($process.Id): $($_.Exception.Message)"
            }
        }
    }

    if ($allProcessesStopped -and $hostSecurity -and
        (Test-Path -LiteralPath (Join-Path $hostSecurity 'lan-server-key.pem') -PathType Leaf)) {
        Remove-Item -LiteralPath (Join-Path $hostSecurity 'lan-server-key.pem') -Force -ErrorAction SilentlyContinue
    }

    if (-not $KeepArtifacts -and $success -and $allProcessesStopped -and (Test-Path -LiteralPath $markerPath -PathType Leaf) -and
        [System.IO.File]::ReadAllText($markerPath) -eq $nonce -and
        $tempRoot.StartsWith([System.IO.Path]::GetFullPath([System.IO.Path]::GetTempPath()), [StringComparison]::OrdinalIgnoreCase)) {
        Remove-Item -LiteralPath $tempRoot -Recurse -Force
    }
    elseif (Test-Path -LiteralPath $tempRoot) {
        Write-Output "LAN smoke artifacts retained at: $tempRoot"
    }
}
