[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$scriptPath = Join-Path $PSScriptRoot 'Run-Phase13Remaining.ps1'
$ast = [Management.Automation.Language.Parser]::ParseFile($scriptPath,[ref]$null,[ref]$null)
foreach ($name in 'Assert-ReferenceContinuity','Assert-ReferenceProbe','Get-ReferenceSlotDelay','Read-ReferenceProcessCounters') {
    $functionAst = $ast.Find({ param($node)
        $node -is [Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -eq $name
    },$false)
    . ([scriptblock]::Create($functionAst.Extent.Text))
}

function Read-SharedLines([string] $Path) { Get-Content -LiteralPath $Path }
function Assert-Throws([scriptblock] $Action,[string] $Pattern) {
    try { & $Action }
    catch {
        if ($_.Exception.Message -match $Pattern) { return }
        throw
    }
    throw "Expected an exception matching $Pattern."
}

Assert-ReferenceContinuity 'Normal' 1000 11500 0 10500
Assert-Throws { Assert-ReferenceContinuity 'Normal' 1000 1083000 0 10500 } 'wall gap ms=1082000'
Assert-Throws { Assert-ReferenceContinuity 'Normal' 1000 11500 0 1082000 } 'monotonic gap ms=1082000'
Assert-Throws { Assert-ReferenceContinuity 'Normal' 1000 999 0 10500 } 'wall gap ms=-1'
Assert-ReferenceContinuity 'Normal' 1000 16000 0 15000
Assert-Throws { Assert-ReferenceContinuity 'Normal' 1000 15083 0 15561 } 'monotonic gap ms=15561'

if ((Get-ReferenceSlotDelay 10000 5600) -ne 4400 -or (Get-ReferenceSlotDelay 10000 12000) -ne 0) {
    throw 'A delayed acquisition moved the fixed reference deadline.'
}
Assert-Throws { Get-ReferenceSlotDelay 10000 20000 } 'missed its scheduled slot'

$snapshot = @{
    'ID Process'=@{}; 'Creating Process ID'=@{}; 'Working Set - Private'=@{}; 'Handle Count'=@{}
}
foreach ($row in @(
    @{Name='WireVanta.Service'; Id=1; Parent=0; Bytes=50; Handles=5},
    @{Name='WireVanta.Desktop'; Id=2; Parent=0; Bytes=20; Handles=2},
    @{Name='msedgewebview2'; Id=3; Parent=2; Bytes=30; Handles=3},
    @{Name='msedgewebview2#1'; Id=4; Parent=3; Bytes=40; Handles=4},
    @{Name='msedgewebview2#2'; Id=5; Parent=9; Bytes=500; Handles=50}
)) {
    $snapshot['ID Process'][$row.Name] = [pscustomobject]@{ InstanceName=$row.Name; RawValue=$row.Id }
    $snapshot['Creating Process ID'][$row.Name] = [pscustomobject]@{ RawValue=$row.Parent }
    $snapshot['Working Set - Private'][$row.Name] = [pscustomobject]@{ RawValue=$row.Bytes }
    $snapshot['Handle Count'][$row.Name] = [pscustomobject]@{ RawValue=$row.Handles }
}
$category = [pscustomobject]@{ Snapshot=$snapshot }
$category | Add-Member ScriptMethod ReadCategory { $this.Snapshot }
$counters = Read-ReferenceProcessCounters $category 1 2
if ($counters.ServiceBytes -ne 50 -or $counters.DesktopBytes -ne 90 -or $counters.DesktopProcesses -ne 3 -or
    $counters.ServiceHandles -ne 5 -or $counters.DesktopHandles -ne 9) { throw 'Incorrect process tree or counter aggregation.' }
Assert-Throws { Read-ReferenceProcessCounters $category 99 2 } 'missing or ambiguous'

$log = [IO.Path]::GetTempFileName()
try {
    Set-Content -LiteralPath $log -Value 'SAMPLE-ERROR 1000,Unavailable','FAIL RPC operation=observe.telemetry; status=Unavailable' -Encoding Ascii
    Assert-ReferenceProbe @{ HasExited=$true; ExitCode=0; Id=1 } 'Named Pipe observer' $log -MustEnd
    Assert-Throws { Assert-ReferenceProbe @{ HasExited=$false; Id=2 } 'Named Pipe observer' $log -MustEnd } 'did not finish.*pid=2'
    Assert-Throws { Assert-ReferenceProbe @{ HasExited=$true; ExitCode=1; Id=3 } 'Named Pipe observer' $log } 'pid=3; exit=1.*status=Unavailable'
}
finally { Remove-Item -LiteralPath $log }
'Reference harness regression PASS (13 checks)'
