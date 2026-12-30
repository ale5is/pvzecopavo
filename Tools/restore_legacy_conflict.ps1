param(
    [Parameter(Mandatory = $true)]
    [string]$ConflictFile
)

$ErrorActionPreference = 'Stop'

$source = [System.IO.Path]::GetFullPath($ConflictFile)
if (-not (Test-Path -LiteralPath $source -PathType Leaf)) {
    throw "Conflict file does not exist: $source"
}

$sourceAttributes = [System.IO.File]::GetAttributes($source)
if (($sourceAttributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
    throw "Refusing to restore from a reparse point: $source"
}

$suffixMatch = [regex]::Match($source, '\.legacy-conflict(?:-\d+)?$', [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)
if (-not $suffixMatch.Success) {
    throw 'The source filename must end in .legacy-conflict or .legacy-conflict-N.'
}

$destination = $source.Substring(0, $suffixMatch.Index)
$directory = [System.IO.Path]::GetDirectoryName($destination)
if (-not (Test-Path -LiteralPath $directory -PathType Container)) {
    throw "Destination directory does not exist: $directory"
}

$directoryAttributes = [System.IO.File]::GetAttributes($directory)
if (($directoryAttributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
    throw "Refusing to restore into a reparse-point directory: $directory"
}

$sourceHash = (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash
if (Test-Path -LiteralPath $destination -PathType Leaf) {
    $destinationHash = (Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash
    if ($destinationHash -eq $sourceHash) {
        Write-Output "Already restored; hashes match: $destination"
        exit 0
    }
    throw "Destination already exists with different contents; nothing was overwritten: $destination"
}

$temporary = $destination + '.restore-' + [guid]::NewGuid().ToString('N') + '.tmp'
try {
    $input = [System.IO.File]::OpenRead($source)
    try {
        $output = [System.IO.File]::Open(
            $temporary,
            [System.IO.FileMode]::CreateNew,
            [System.IO.FileAccess]::Write,
            [System.IO.FileShare]::None)
        try {
            $input.CopyTo($output)
            $output.Flush($true)
        }
        finally {
            $output.Dispose()
        }
    }
    finally {
        $input.Dispose()
    }

    $temporaryHash = (Get-FileHash -LiteralPath $temporary -Algorithm SHA256).Hash
    if ($temporaryHash -ne $sourceHash) {
        throw 'Temporary restore copy failed SHA-256 verification.'
    }

    # File.Move on Windows does not replace an existing destination.
    [System.IO.File]::Move($temporary, $destination)
    $restoredHash = (Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash
    if ($restoredHash -ne $sourceHash) {
        throw 'Restored file failed final SHA-256 verification; the conflict source remains intact.'
    }

    Write-Output "Restored without overwriting: $destination"
    Write-Output "SHA256: $restoredHash"
}
finally {
    if (Test-Path -LiteralPath $temporary -PathType Leaf) {
        Remove-Item -LiteralPath $temporary -Force
    }
}
