[CmdletBinding()]
param([switch] $Locked)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'toolchain.ps1')
$restoreArguments = @('restore', 'WireVanta.sln')
if ($Locked) {
    $restoreArguments += '--locked-mode'
}
Invoke-WireVantaDotNet -Arguments $restoreArguments
