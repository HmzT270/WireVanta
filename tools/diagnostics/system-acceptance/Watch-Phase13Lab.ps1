[CmdletBinding()]
param(
    [Parameter(Mandatory)][guid] $RunId
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$start = Join-Path $PSScriptRoot 'Invoke-Phase13Lab.ps1'
$run = $RunId.ToString('N')
$directory = Join-Path $env:LOCALAPPDATA "WireVanta\Phase13\vpn-$run"
$status = Join-Path $directory 'Host-watch.txt'
$capacityLog = Join-Path $directory 'Host-disk.csv'
$capacityMarker = Join-Path $directory 'Host-disk-blocked.txt'
$heartbeatLog = Join-Path $directory 'Host-hypervisor.txt'
$vmLog = Join-Path $env:USERPROFILE 'VirtualBox VMs\WireVanta-Test\Logs\VBox.log'
$heartbeatOffset = 0L
$vmInterrupted = $false
$hostDrive = [IO.DriveInfo]::new([IO.Path]::GetPathRoot($directory))

function Record([string] $Event) {
    Add-Content -LiteralPath $status -Value "$([DateTime]::UtcNow.ToString('o')) $Event" -Encoding UTF8
}

function Update-HypervisorEvidence {
    $share = [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete
    $file = [IO.File]::Open($vmLog,[IO.FileMode]::Open,[IO.FileAccess]::Read,$share)
    try {
        if ($file.Length -lt $script:heartbeatOffset) { $script:heartbeatOffset = 0 }
        $file.Position = $script:heartbeatOffset
        $reader = [IO.StreamReader]::new($file)
        while ($null -ne ($line = $reader.ReadLine())) {
            if ($line -match 'Guest seems to be unresponsive|Guest is alive|Giving up catch-up|Changing the VM state') {
                Add-Content -LiteralPath $heartbeatLog -Value "$([DateTime]::UtcNow.ToString('o')) $line" -Encoding UTF8
            }
            if ($line -cmatch "Changing the VM state from '(?:RUNNING|SUSPENDED)' to '(?:RESETTING|POWERING_OFF)'") {
                $script:vmInterrupted = $true
            }
        }
        $script:heartbeatOffset = $file.Position
    }
    finally { $file.Dispose() }
}

function Wait-Marker([string] $Name, [int] $Seconds, [switch] $WatchCapacity) {
    $path = Join-Path $directory "$Name.txt"
    $timer = [Diagnostics.Stopwatch]::StartNew()
    $nextCapacityCheck = 0
    while (!(Test-Path -LiteralPath $path)) {
        if ($timer.Elapsed.TotalSeconds -ge $Seconds) { throw "Timed out waiting for $Name." }
        if ($WatchCapacity -and $timer.Elapsed.TotalSeconds -ge $nextCapacityCheck) {
            $bytes = $hostDrive.AvailableFreeSpace
            $resource = ',,,'
            try {
                $memory = Get-CimInstance Win32_PerfFormattedData_PerfOS_Memory -OperationTimeoutSec 5
                $resource = "$($memory.AvailableMBytes),$($memory.CommittedBytes),$($memory.CommitLimit),$($memory.PagesInputPersec)"
            } catch { Record "Host memory sample unavailable. $($_.Exception.Message)" }
            Add-Content -LiteralPath $capacityLog -Value "$([DateTime]::UtcNow.ToString('o')),$bytes,$resource" -Encoding Ascii
            try { Update-HypervisorEvidence }
            catch { Record "VirtualBox log sample unavailable. $($_.Exception.Message)" }
            if ($script:vmInterrupted) { return $false }
            if ($bytes -lt 2GB -and !(Test-Path -LiteralPath $capacityMarker)) {
                $reason = "Host capacity BLOCKED availableBytes=$bytes; reserveBytes=$(2GB)."
                [IO.File]::WriteAllText($capacityMarker,$reason)
                Record $reason
            }
            $nextCapacityCheck = $timer.Elapsed.TotalSeconds + 60
        }
        Start-Sleep -Seconds 3
    }
    return $true
}

function Invoke-AuthenticatedLabAction([string] $Action, [switch] $AfterVmInterruption) {
    $session = [guid]::NewGuid()
    & $start -Action RestoreCredential -Session $session
    try { & $start -Action $Action -Session $session -RunId $RunId -AfterVmInterruption:$AfterVmInterruption }
    finally { & $start -Action ClearCredential -Session $session }
}

try {
    if (Test-Path -LiteralPath $vmLog -PathType Leaf) {
        $heartbeatOffset = (Get-Item -LiteralPath $vmLog).Length
    }
    Set-Content -LiteralPath $heartbeatLog -Value "$([DateTime]::UtcNow.ToString('o')) Monitoring WireVanta-Test VBox.log from byte $heartbeatOffset." -Encoding UTF8
    Record 'Waiting for the guest UAC authorization.'
    $null = Wait-Marker 'WireVanta-Test-authorized' 14400
    Invoke-AuthenticatedLabAction 'FeedStandard'
    Record 'Standard account transferred to the verified guest runner.'
    Set-Content -LiteralPath $capacityLog -Value 'utc,availableBytes,physicalAvailableMiB,committedBytes,commitLimitBytes,pagesInputPerSecond' -Encoding Ascii
    if (!(Wait-Marker 'WireVanta-Test-exit' 92700 -WatchCapacity)) {
        Record 'VirtualBox reset or power-off interrupted the guest run. Recovering existing evidence.'
        for ($attempt = 1; $attempt -le 4; $attempt++) {
            try {
                Invoke-AuthenticatedLabAction 'CollectRun' -AfterVmInterruption
                Record 'Interrupted guest evidence collected.'
                exit 1
            } catch {
                Record "Interrupted evidence attempt $attempt failed. $($_.Exception.Message)"
                if ($attempt -lt 4) { Start-Sleep -Seconds 20 }
            }
        }
        throw 'Could not collect guest evidence after the VM interruption.'
    }
    try { Update-HypervisorEvidence }
    catch { Record "Final VirtualBox log sample unavailable. $($_.Exception.Message)" }
    Invoke-AuthenticatedLabAction 'CollectRun'
    Record 'Guest evidence collected.'
    exit [int](Get-Content -LiteralPath (Join-Path $directory 'WireVanta-Test-exit.txt') -Raw)
} catch {
    Record $_.Exception.Message
    exit 1
}
