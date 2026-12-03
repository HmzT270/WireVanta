[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $R8PayloadRoot,
    [Parameter(Mandatory)][string] $BindAddress,
    [Parameter(Mandatory)][string] $WireVantaTestAddress,
    [ValidateRange(1024,65535)][int] $Port = 47170
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$first = [Net.IPAddress]::Parse($BindAddress)
$second = [Net.IPAddress]::Parse($WireVantaTestAddress)
if ($first.AddressFamily -ne $second.AddressFamily -or [Net.IPAddress]::IsLoopback($first) -or
    [Net.IPAddress]::IsLoopback($second) -or $first.Equals($second)) { throw 'Choose addresses of two distinct approved lab systems.' }
$payload = (Resolve-Path -LiteralPath $R8PayloadRoot).ProviderPath
$manifest = Join-Path $payload 'PAYLOAD-SHA256.txt'
if ((Get-FileHash -LiteralPath $manifest).Hash -ne '6A7E904577F8269D03362D928955233E81C0B9AB06547A9E0C82C16E04860531') {
    throw 'The mounted payload is not the accepted r8 package.'
}
$lines = @(Get-Content -LiteralPath $manifest | Where-Object { $_ -match '  Probe\\' })
if ($lines.Count -eq 0) { throw 'The probe checksum manifest is missing.' }
foreach ($line in $lines) {
    if ($line -notmatch '^([A-Fa-f0-9]{64})  (Probe\\[^:]+)$') { throw 'Invalid probe checksum entry.' }
    if ((Get-FileHash -LiteralPath (Join-Path $payload $Matches[2])).Hash -ne $Matches[1]) { throw 'Peer runtime checksum mismatch.' }
}
$hashFile = Join-Path $PSScriptRoot 'FOLLOWUP-SHA256.txt'
$expected = @(Get-Content -LiteralPath $hashFile | Where-Object { $_ -match '^[A-Fa-f0-9]{64}  WireVanta\.Acceptance\.dll$' })
$overlay = Join-Path $PSScriptRoot 'WireVanta.Acceptance.dll'
if ($expected.Count -ne 1 -or (Get-FileHash -LiteralPath $overlay).Hash -ne $expected[0].Substring(0,64)) {
    throw 'Peer follow-up checksum mismatch.'
}
$root = (Resolve-Path -LiteralPath ([IO.Path]::GetTempPath())).ProviderPath
$directory = (New-Item -ItemType Directory -Path (Join-Path $root ('WireVanta-Phase13Peer-' + [Guid]::NewGuid().ToString('N')))).FullName
try {
    Copy-Item -LiteralPath (Join-Path $payload 'Probe') -Destination $directory -Recurse
    Copy-Item -LiteralPath $overlay -Destination (Join-Path $directory 'Probe\WireVanta.Acceptance.dll') -Force
    & (Join-Path $directory 'Probe\WireVanta.Acceptance.exe') --peer-server $first.ToString() $second.ToString() ([string]$Port)
    $code = $LASTEXITCODE
}
finally {
    $owned = Get-Item -LiteralPath $directory
    if ($owned.Parent.FullName -ne $root.TrimEnd('\') -or $owned.Name -notmatch '^WireVanta-Phase13Peer-[0-9a-f]{32}$' -or
        ($owned.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Unsafe peer cleanup path.' }
    Remove-Item -LiteralPath $owned.FullName -Recurse -Force
}
exit $code
