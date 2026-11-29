Set-StrictMode -Version Latest

$WireVantaRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'

function Resolve-WireVantaTool {
    param(
        [Parameter(Mandatory)][string] $Name,
        [Parameter(Mandatory)][string] $LocalPath
    )

    $candidate = Join-Path $WireVantaRoot $LocalPath
    if (Test-Path -LiteralPath $candidate -PathType Leaf) {
        return $candidate
    }

    return (Get-Command $Name -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
}

function Invoke-WireVantaDotNet {
    param([Parameter(Mandatory)][string[]] $Arguments)

    $dotnet = Resolve-WireVantaTool -Name 'dotnet.exe' -LocalPath '.tools/dotnet/dotnet.exe'
    Push-Location -LiteralPath $WireVantaRoot
    try {
        & $dotnet @Arguments
        if ($LASTEXITCODE -ne 0) {
            throw "dotnet exited with code $LASTEXITCODE."
        }
    }
    finally {
        Pop-Location
    }
}
