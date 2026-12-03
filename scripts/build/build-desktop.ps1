[CmdletBinding()]
param([switch] $FrontendOnly)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../setup/toolchain.ps1')
$node = Resolve-WireVantaTool -Name 'node.exe' -LocalPath '.tools/node/node.exe'
$npm = Resolve-WireVantaTool -Name 'npm.cmd' -LocalPath '.tools/node/npm.cmd'
$priorPath = $env:Path
Push-Location -LiteralPath (Join-Path $WireVantaRoot 'frontend')
try {
    $env:Path = (Split-Path -Parent $node) + [IO.Path]::PathSeparator + $env:Path
    & $npm run build
    if ($LASTEXITCODE -ne 0) {
        throw "Frontend build exited with $LASTEXITCODE."
    }
}
finally {
    $env:Path = $priorPath
    Pop-Location
}

if (!$FrontendOnly) {
    Invoke-WireVantaDotNet -Arguments @(
        'build', 'desktop/src/WireVanta.Desktop/WireVanta.Desktop.csproj', '-c', 'Release', '--no-restore'
    )
}
