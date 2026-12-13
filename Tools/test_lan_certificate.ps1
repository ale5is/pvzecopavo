$ErrorActionPreference = 'Stop'

if ($PSVersionTable.PSVersion.Major -lt 7) {
    throw 'This certificate test requires PowerShell 7+.'
}

$generator = Join-Path $PSScriptRoot 'New-LanCertificate.ps1'
$testRoot = Join-Path ([System.IO.Path]::GetTempPath()) ('pavo-lan-cert-test-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $testRoot | Out-Null

try {
    & $generator -OutputDirectory $testRoot

    $certificatePath = Join-Path $testRoot 'lan-server-cert.pem'
    $privateKeyPath = Join-Path $testRoot 'lan-server-key.pem'
    if (-not (Test-Path -LiteralPath $certificatePath -PathType Leaf) -or
        -not (Test-Path -LiteralPath $privateKeyPath -PathType Leaf)) {
        throw 'Certificate generator did not create both PEM files.'
    }

    $certificatePem = [System.IO.File]::ReadAllText($certificatePath)
    $privateKeyPem = [System.IO.File]::ReadAllText($privateKeyPath)
    if ($certificatePem.Contains('PRIVATE KEY') -or $privateKeyPem.Contains('BEGIN CERTIFICATE')) {
        throw 'Public certificate and private key material were mixed.'
    }

    $certificate = [System.Security.Cryptography.X509Certificates.X509Certificate2]::CreateFromPemFile(
        $certificatePath,
        $privateKeyPath)
    if (-not $certificate.HasPrivateKey) {
        throw 'PEM certificate/private-key pair did not import as a key pair.'
    }
    if ($certificate.Subject -notmatch 'CN=pavo-lan-host') {
        throw "Unexpected server certificate subject: $($certificate.Subject)"
    }
    if ($certificate.GetNameInfo([System.Security.Cryptography.X509Certificates.X509NameType]::DnsName, $false) -ne 'pavo-lan-host') {
        throw 'Server certificate SAN/CN does not match the configured server common name.'
    }
    if ($certificate.NotAfter -le [DateTime]::UtcNow) {
        throw 'Server certificate is already expired.'
    }

    $publicRsa = $certificate.GetRSAPublicKey()
    $privateRsa = [System.Security.Cryptography.RSA]::Create()
    $privateRsa.ImportFromPem($privateKeyPem)
    $publicParameters = $publicRsa.ExportParameters($false)
    $privateParameters = $privateRsa.ExportParameters($false)
    if ([Convert]::ToBase64String($publicParameters.Modulus) -ne
        [Convert]::ToBase64String($privateParameters.Modulus)) {
        throw 'Public certificate and private key do not match.'
    }

    $identity = [System.Security.Principal.WindowsIdentity]::GetCurrent().Name
    $aclOutput = & icacls.exe $testRoot
    if ($LASTEXITCODE -ne 0 -or ($aclOutput -join "`n") -notmatch [regex]::Escape($identity)) {
        throw 'LAN security directory ACL does not include the current host identity.'
    }

    $overwriteBlocked = $false
    try {
        & $generator -OutputDirectory $testRoot
    }
    catch {
        $overwriteBlocked = $true
    }
    if (-not $overwriteBlocked) {
        throw 'Generator did not refuse to overwrite an existing host identity.'
    }

    Write-Output 'LAN certificate tests: PASS (PEM separation, CN/SAN, key match, ACL and overwrite protection).'
}
finally {
    if ($certificate -ne $null) { $certificate.Dispose() }
    if ($publicRsa -ne $null) { $publicRsa.Dispose() }
    if ($privateRsa -ne $null) { $privateRsa.Dispose() }
    Remove-Item -LiteralPath $testRoot -Recurse -Force
}
