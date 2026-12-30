$ErrorActionPreference = 'Stop'

$project = Join-Path $PSScriptRoot 'ReconnectCredentialStoreBehaviorTests.csproj'
if (-not (Test-Path -LiteralPath $project -PathType Leaf)) {
    throw "Required reconnect credential behavior-test project is missing: $project"
}

$msbuild = (Get-Command MSBuild.exe -ErrorAction SilentlyContinue).Source
if (-not $msbuild) {
    $candidate = 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe'
    if (Test-Path -LiteralPath $candidate -PathType Leaf) {
        $msbuild = $candidate
    }
}
if (-not $msbuild) {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (Test-Path -LiteralPath $vswhere -PathType Leaf) {
        $installation = & $vswhere -latest -products '*' -requires Microsoft.Component.MSBuild -property installationPath
        if ($installation) {
            $candidate = Join-Path $installation 'MSBuild\Current\Bin\MSBuild.exe'
            if (Test-Path -LiteralPath $candidate -PathType Leaf) {
                $msbuild = $candidate
            }
        }
    }
}
if (-not $msbuild) {
    throw 'MSBuild was not found. Install Visual Studio Build Tools with the .NET desktop build workload.'
}

& $msbuild $project /t:Build /p:Configuration=Release /verbosity:minimal /nologo
if ($LASTEXITCODE -ne 0) {
    throw "Reconnect credential behavior-test build failed with exit code $LASTEXITCODE."
}

$executable = Join-Path $PSScriptRoot '..\Temp\ReconnectCredentialStoreBehaviorTests\bin\Release\ReconnectCredentialStoreBehaviorTests.exe'
if (-not (Test-Path -LiteralPath $executable -PathType Leaf)) {
    throw "Reconnect credential behavior-test executable was not produced: $executable"
}
& $executable
if ($LASTEXITCODE -ne 0) {
    throw "Reconnect credential behavior tests failed with exit code $LASTEXITCODE."
}
