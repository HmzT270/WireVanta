[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$provider = Get-WinEvent -ListProvider 'Microsoft-Windows-Kernel-Network'
if ($provider.Id -ne [Guid]'7dd42a49-5329-4832-8dfd-43d979153a88') { throw 'Unexpected Kernel-Network provider GUID.' }
$build = Get-ItemProperty -LiteralPath 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion' -Name CurrentBuildNumber, UBR
"ETW registered manifest Windows build=$($build.CurrentBuildNumber).$($build.UBR); PowerShell=$($PSVersionTable.PSVersion)"
$required = @(10,12,13,26,28,29)
$events = @($provider.Events | Where-Object Id -In @(10,11,12,13,14,15,16,26,27,28,29,30,31,32,42,43,58,59) |
    Sort-Object Id,Version | Select-Object -First 40)
$confirmed = @()
$prefixes = @{
    v4='PID:win:UInt32,size:win:UInt32,daddr:win:UInt32,saddr:win:UInt32,dport:win:UInt16,sport:win:UInt16'
    v6='PID:win:UInt32,size:win:UInt32,daddr:win:Binary[16],saddr:win:Binary[16],dport:win:UInt16,sport:win:UInt16'
}
foreach ($event in $events) {
    $fields = @()
    if ($event.Template) {
        $template = [xml]$event.Template
        $fields = @($template.SelectNodes('/*[local-name()="template"]/*[local-name()="data"]') |
            Select-Object -First 32 | ForEach-Object {
                $length = $_.GetAttribute('length')
                $width = if ($length.Length -gt 0) { "[$length]" } else { '' }
                '{0}:{1}{2}' -f $_.GetAttribute('name'), $_.GetAttribute('inType'), $width
            })
    }
    $keywordMask = [long]0
    foreach ($keyword in $event.Keywords) { $keywordMask = $keywordMask -bor [long]$keyword.Value }
    "ETW registered manifest provider=$($provider.Id); id=$($event.Id); version=$($event.Version); opcode=$($event.Opcode.Value); level=$($event.Level.Value); keywords=0x$($keywordMask.ToString('X16')); fields=$($fields -join ',')"
    if ($event.Id -in $required -and $event.Version -eq 0) {
        $expectedOpcode = if ($event.Id -ge 26) { $event.Id - 16 } else { $event.Id }
        $family = if ($event.Id -ge 26) { 'v6' } else { 'v4' }
        $familyKeyword = if ($event.Id -ge 26) { 0x20 } else { 0x10 }
        if ($fields.Count -ge 6 -and $event.Opcode.Value -eq $expectedOpcode -and $event.Level.Value -eq 4 -and
            ($keywordMask -band $familyKeyword) -eq $familyKeyword -and ($fields[0..5] -join ',') -eq $prefixes[$family]) {
            $confirmed += $event.Id
        }
    }
}
$missing = @($required | Where-Object { $_ -notin $confirmed })
if ($missing.Count -ne 0) { throw "Required TCP v0 manifest descriptors or fields did not match (IDs $($missing -join ','))." }
'ETW registered TCP manifest PASS'
