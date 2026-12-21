param(
    [Parameter(Mandatory = $true)]
    [string]$OutputDirectory,
    [switch]$Force
)

$ErrorActionPreference = 'Stop'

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

if ($PSVersionTable.PSVersion.Major -ge 7) {
    $rsa = [System.Security.Cryptography.RSA]::Create(3072)
}
else {
    # Windows PowerShell 5.1 runs on .NET Framework, which has CertificateRequest
    # and CNG but not the newer Export*Pem helpers used by PowerShell 7.
    $rsa = New-Object System.Security.Cryptography.RSACng(3072)
}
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
    if ($PSVersionTable.PSVersion.Major -ge 7) {
        $certificatePem = $certificate.ExportCertificatePem()
        $privateKeyPem = $rsa.ExportPkcs8PrivateKeyPem()
    }
    else {
        $certificateDer = $certificate.Export([System.Security.Cryptography.X509Certificates.X509ContentType]::Cert)
        $privateKeyDer = $rsa.Key.Export([System.Security.Cryptography.CngKeyBlobFormat]::Pkcs8PrivateBlob)
        $certificateBody = [Convert]::ToBase64String($certificateDer, [System.Base64FormattingOptions]::InsertLineBreaks)
        $privateKeyBody = [Convert]::ToBase64String($privateKeyDer, [System.Base64FormattingOptions]::InsertLineBreaks)
        $certificatePem = "-----BEGIN CERTIFICATE-----`n$certificateBody`n-----END CERTIFICATE-----`n"
        $privateKeyPem = "-----BEGIN PRIVATE KEY-----`n$privateKeyBody`n-----END PRIVATE KEY-----`n"
    }
    [System.IO.File]::WriteAllText($certificatePath, $certificatePem, $encoding)
    [System.IO.File]::WriteAllText($privateKeyPath, $privateKeyPem, $encoding)

    $sha256 = [System.Security.Cryptography.SHA256]::Create()
    try {
        $fingerprint = [BitConverter]::ToString($sha256.ComputeHash($certificate.RawData)).Replace('-', '')
    }
    finally {
        $sha256.Dispose()
    }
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
