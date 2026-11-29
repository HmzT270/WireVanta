[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../setup/toolchain.ps1')
Invoke-WireVantaDotNet -Arguments @('build', 'WireVanta.sln', '-c', 'Release', '--no-restore')
