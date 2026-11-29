[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../setup/toolchain.ps1')
Invoke-WireVantaDotNet -Arguments @(
    'test', 'WireVanta.sln', '-c', 'Release', '--no-build',
    '--logger', 'trx;LogFileName=backend.trx',
    '--collect', 'XPlat Code Coverage', '--results-directory', 'artifacts/test-results'
)
