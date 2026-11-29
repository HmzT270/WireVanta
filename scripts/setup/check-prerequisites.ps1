[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'toolchain.ps1')

$dotnet = Resolve-WireVantaTool -Name 'dotnet.exe' -LocalPath '.tools/dotnet/dotnet.exe'
$node = Resolve-WireVantaTool -Name 'node.exe' -LocalPath '.tools/node/node.exe'
$npm = Resolve-WireVantaTool -Name 'npm.cmd' -LocalPath '.tools/node/npm.cmd'

Push-Location -LiteralPath $WireVantaRoot
try {
    $actualDotnet = & $dotnet --version
    $dotnetExitCode = $LASTEXITCODE
    $actualNode = & $node --version
    $npmCli = Join-Path (Split-Path -Parent $npm) 'node_modules/npm/bin/npm-cli.js'
    $actualNpm = & $node $npmCli --version
    $targetDotnet = (Get-Content -Raw -LiteralPath 'global.json' | ConvertFrom-Json).sdk.version
    $targetNode = (Get-Content -Raw -LiteralPath '.nvmrc').Trim()
    $targetNpm = '11.19.1'

    [pscustomobject]@{ Tool = '.NET SDK'; Actual = $actualDotnet; Target = $targetDotnet; Path = $dotnet }
    [pscustomobject]@{ Tool = 'Node.js'; Actual = $actualNode; Target = "v$targetNode"; Path = $node }
    [pscustomobject]@{ Tool = 'npm'; Actual = $actualNpm; Target = $targetNpm; Path = $npm }
    if ($dotnetExitCode -ne 0 -or $actualDotnet -ne $targetDotnet -or
        $actualNode -ne "v$targetNode" -or $actualNpm -ne $targetNpm) {
        throw 'Use the pinned toolchain documented in docs/development/prerequisites.md.'
    }
}
finally {
    Pop-Location
}
