param(
    [Parameter(Mandatory = $true)]
    [string]$OutputDirectory,
    [switch]$Force
)

$ErrorActionPreference = 'Stop'

if ($PSVersionTable.PSVersion.Major -lt 7) {
    throw 'Use PowerShell 7+ to generate the LAN DTLS certificate.'
}

$directory = [System.IO.Path]::GetFullPath($OutputDirectory)
$certificatePath = Join-Path $directory 'lan-server-cert.pem'
$privateKeyPath = Join-Path $directory 'lan-server-key.pem'
if (-not $Force -and ((Test-Path -LiteralPath $certificatePath) -or (Test-Path -LiteralPath $privateKeyPath))) {
    throw "LAN certificate files already exist in '$directory'. Use -Force only when intentionally rotating the host identity."
}

New-Item -ItemType Directory -Path $directory -Force | Out-Null
$identity = [System.Security.Principal.WindowsIdentity]::GetCurrent().Name
& icacls.exe $directory /inheritance:r /grant:r "${identity}:(OI)(CI)F" | Out-Null
if ($LASTEXITCODE -ne 0) {
    throw 'Could not restrict LAN security directory permissions with icacls; no private key was written.'
}

$rsa = [System.Security.Cryptography.RSA]::Create(3072)
$certificate = $null
try {
    $subject = 'CN=pavo-lan-host'
    $request = [System.Security.Cryptography.X509Certificates.CertificateRequest]::new(
        $subject,
        $rsa,
        [System.Security.Cryptography.HashAlgorithmName]::SHA256,
        [System.Security.Cryptography.RSASignaturePadding]::Pkcs1)

    $request.CertificateExtensions.Add(
        [System.Security.Cryptography.X509Certificates.X509BasicConstraintsExtension]::new($true, $false, 0, $true))
    $keyUsage = [System.Security.Cryptography.X509Certificates.X509KeyUsageFlags]::DigitalSignature -bor
        [System.Security.Cryptography.X509Certificates.X509KeyUsageFlags]::KeyEncipherment -bor
        [System.Security.Cryptography.X509Certificates.X509KeyUsageFlags]::KeyCertSign
    $request.CertificateExtensions.Add(
        [System.Security.Cryptography.X509Certificates.X509KeyUsageExtension]::new($keyUsage, $true))

    $san = [System.Security.Cryptography.X509Certificates.SubjectAlternativeNameBuilder]::new()
    $san.AddDnsName('pavo-lan-host')
    $request.CertificateExtensions.Add($san.Build($true))

    $ekuOids = [System.Security.Cryptography.OidCollection]::new()
    [void]$ekuOids.Add([System.Security.Cryptography.Oid]::new('1.3.6.1.5.5.7.3.1'))
    $request.CertificateExtensions.Add(
        [System.Security.Cryptography.X509Certificates.X509EnhancedKeyUsageExtension]::new($ekuOids, $true))
    $request.CertificateExtensions.Add(
        [System.Security.Cryptography.X509Certificates.X509SubjectKeyIdentifierExtension]::new($request.PublicKey, $false))

    $notBefore = [DateTimeOffset]::UtcNow.AddMinutes(-5)
    $notAfter = [DateTimeOffset]::UtcNow.AddYears(5)
    $certificate = $request.CreateSelfSigned($notBefore, $notAfter)

    $encoding = [System.Text.UTF8Encoding]::new($false)
    [System.IO.File]::WriteAllText($certificatePath, $certificate.ExportCertificatePem(), $encoding)
    [System.IO.File]::WriteAllText($privateKeyPath, $rsa.ExportPkcs8PrivateKeyPem(), $encoding)

    $fingerprint = [Convert]::ToHexString(
        [System.Security.Cryptography.SHA256]::HashData($certificate.RawData))
    Write-Output "Created LAN host certificate: $certificatePath"
    Write-Output "Created protected private key: $privateKeyPath"
    Write-Output "Server common name: pavo-lan-host"
    Write-Output "SHA256 fingerprint: $fingerprint"
    Write-Output 'Copy lan-server-cert.pem to each client over a trusted channel. Never copy lan-server-key.pem off the host.'
}
finally {
    if ($certificate -ne $null) { $certificate.Dispose() }
    if ($rsa -ne $null) { $rsa.Dispose() }
}
