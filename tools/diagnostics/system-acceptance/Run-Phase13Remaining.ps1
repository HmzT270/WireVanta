function Start-EvidenceProbe([string] $Arguments) {
    $process = Start-StandardProcess $probe $Arguments
    $additionalProcesses.Add($process)
    return $process
}

function Read-TelemetrySamples([string] $File) {
    Get-Content -LiteralPath $File -ErrorAction SilentlyContinue |
        Where-Object { $_.StartsWith('SAMPLE ') } |
        ForEach-Object { $_.Substring(7) } |
        ConvertFrom-Csv -Header Captured,Frame,Adapters,ETW,Ready,Total,EtwLost,QueueLost
}

function Test-GpoEvidence {
    if ($Gpo -eq 'None') { Evidence 'GPO BLOCKED no active policy case selected.'; return $false }
    $policy = New-Object -ComObject HNetCfg.FwPolicy2
    try { $stateValue = [int]$policy.LocalPolicyModifyState }
    finally { [void][Runtime.InteropServices.Marshal]::ReleaseComObject($policy) }
    $expected = if ($Gpo -eq 'Restricted') { 1 } else { 0 }
    Evidence "GPO current Windows LocalPolicyModifyState=$stateValue; expected=$expected"
    Get-NetFirewallProfile -PolicyStore ActiveStore | ForEach-Object {
        Evidence "GPO profile=$($_.Name); enabled=$($_.Enabled); allowLocalFirewallRules=$($_.AllowLocalFirewallRules)"
    }
    if ($stateValue -ne $expected) { Evidence "GPO $Gpo BLOCKED active Windows policy does not match."; return $false }
    Run-Probe --policy "GPO-$Gpo" -FromStandard -Details @([string]$expected)
    if ((Get-NetFirewallRule -Group 'WireVanta.Managed' -PolicyStore PersistentStore -ErrorAction SilentlyContinue) -or
        (Get-NetFirewallRule -Group 'WireVanta.Managed' -PolicyStore ActiveStore -ErrorAction SilentlyContinue)) {
        throw 'Unexpected managed firewall rule after the policy check.'
    }
    Evidence 'GPO Windows readback found no newly written WireVanta rule.'
    return $true
}

function Test-SleepEvidence {
    if (-not $CheckSleep) { Evidence 'Windows sleep/resume NOT RUN. Use -CheckSleep on a guest with real Windows sleep.'; return $false }
    & powercfg.exe /a | ForEach-Object { Evidence "  $_" }
    $sampleFile = Join-Path $clientLogs 'SleepSamples.txt'
    $observer = Start-EvidenceProbe "--observe ""$sampleFile"" 600 250"
    Start-Sleep -Seconds 3
    $from = Get-Date
    $null = Read-Host 'Use Windows Start > Power > Sleep inside the guest, wait at least 5 seconds, wake it, then press Enter'
    Start-Sleep -Seconds 4
    if (-not $observer.HasExited) { $observer.Kill(); [void]$observer.WaitForExit(5000) }
    $events = @(Get-WinEvent -FilterHashtable @{
        LogName='System'; ProviderName='Microsoft-Windows-Kernel-Power'; Id=42,107,506,507; StartTime=$from
    } -ErrorAction SilentlyContinue | Sort-Object TimeCreated)
    $entry = $null
    $resume = $null
    foreach ($event in $events) {
        if ($event.Id -eq 42) {
            $xml = [xml]$event.ToXml()
            $target = $xml.SelectSingleNode('//*[local-name()="Data" and @Name="TargetState"]')
            if ($null -ne $target -and $target.InnerText -in @('2','3','4')) { $entry = $event }
        }
        elseif ($event.Id -eq 506) { $entry = $event }
        elseif ($null -ne $entry -and (($entry.Id -eq 42 -and $event.Id -eq 107) -or ($entry.Id -eq 506 -and $event.Id -eq 507))) {
            $resume = $event
            break
        }
    }
    if ($null -eq $resume) { Evidence 'Windows sleep/resume BLOCKED no matching Windows sleep and resume events.'; return $false }
    $resumeMs = ([DateTimeOffset]$resume.TimeCreated).ToUnixTimeMilliseconds()
    $beforeMs = ([DateTimeOffset]$entry.TimeCreated).ToUnixTimeMilliseconds()
    $rows = @(Read-TelemetrySamples $sampleFile)
    $before = @($rows | Where-Object { [long]$_.Frame -lt $beforeMs -and [int]$_.Ready -gt 0 } | Select-Object -Last 1)
    $after = @($rows | Where-Object { [long]$_.Frame -ge $resumeMs } | Select-Object -First 1)
    $restored = @($rows | Where-Object { [long]$_.Frame -gt $resumeMs -and [int]$_.Ready -gt 0 -and $_.Adapters -eq 'ready' })
    Evidence "Windows sleep transition id=$($entry.Id); resumeId=$($resume.Id); durationMs=$($resumeMs-$beforeMs); baselineSamples=$($after.Count); resumedRateSamples=$($restored.Count)"
    if ($before.Count -ne 1 -or $after.Count -ne 1 -or $restored.Count -eq 0 -or $resumeMs - $beforeMs -lt 5000) {
        Evidence 'Windows sleep/resume BLOCKED insufficient before/after baseline observations.'
        return $false
    }
    if ([int]$after[0].Ready -ne 0 -or [int]$after[0].Total -le 0 -or
        [long]$restored[-1].EtwLost -ne [long]$before[0].EtwLost -or [long]$restored[-1].QueueLost -ne [long]$before[0].QueueLost) {
        Evidence 'Windows sleep/resume FAIL the captured baseline or loss check failed.'
        return $false
    }
    Evidence 'Windows sleep/resume PASS Windows transitions, new rate baseline, resumed samples and loss counters.'
    return $true
}

function Invoke-PeerEvidence([switch] $AllowSingleFamily) {
    if ($Peer4 -eq '-' -and $Peer6 -eq '-') { Evidence 'Non-loopback IPv4/IPv6 BLOCKED no separate approved lab peer supplied.'; return $false }
    Run-Probe --external-traffic ExternalTraffic -FromStandard -Details @($Peer4,$Peer6,[string]$PeerPort)
    return ($AllowSingleFamily -or ($Peer4 -ne '-' -and $Peer6 -ne '-'))
}

function Test-VpnEvidence {
    if ($LabVpnDirectory) { return (Invoke-LabVpnAcceptance $LabVpnDirectory) }
    if ($VpnInterfaceIndex -le 0) { Evidence 'VPN NOT RUN. Supply the interface index of a configured lab tunnel.'; return $false }
    $peerAddresses = @(@($Peer4,$Peer6) | Where-Object { $_ -ne '-' })
    if ($peerAddresses.Count -eq 0) { Evidence 'VPN BLOCKED no independent peer is available through the tunnel.'; return $false }
    $isUp = {
        @(Get-NetIPInterface -InterfaceIndex $VpnInterfaceIndex -ErrorAction SilentlyContinue | Where-Object ConnectionState -EQ Connected).Count -gt 0
    }
    if (& $isUp) { Evidence 'VPN BLOCKED begin with the designated tunnel disconnected.'; return $false }
    Run-Probe --health BeforeVpn -FromStandard
    $null = Read-Host 'Connect the approved lab VPN in Windows, then press Enter'
    if (-not (& $isUp)) { Evidence 'VPN FAIL the configured interface did not connect.'; return $false }
    $trafficPassed = $false
    try {
        foreach ($address in $peerAddresses) {
            $route = @(Find-NetRoute -RemoteIPAddress $address -ErrorAction SilentlyContinue | Where-Object {
                $_.PSObject.Properties['DestinationPrefix']
            })
            if ($route.Count -ne 1 -or $route[0].InterfaceIndex -ne $VpnInterfaceIndex) {
                Evidence 'VPN BLOCKED the approved peer does not route through the designated tunnel.'
                return $false
            }
        }
        Evidence "VPN effective route uses designated interface index=$VpnInterfaceIndex"
        Run-Probe --health DuringVpn -FromStandard
        $trafficPassed = Invoke-PeerEvidence -AllowSingleFamily
    }
    finally {
        $null = Read-Host 'Disconnect the lab VPN, then press Enter'
        if (& $isUp) { throw 'The designated VPN interface remains connected.' }
        Run-Probe --health AfterVpn -FromStandard
    }
    if (-not $trafficPassed) { return $false }
    Evidence 'VPN PASS verified route, peer transfer, and Named Pipe health before, during and after.'
    return $true
}

function Test-DashboardLatency($desktopWindow) {
    $timer = [Diagnostics.Stopwatch]::StartNew()
    do {
        $lines = @(Read-SharedLines $trayEvidence)
        $failure = @($lines | Where-Object { $_ -match ' DashboardFailure ' })
        if ($failure.Count) { Evidence "Dashboard p95 FAIL $($failure[-1])"; return $false }
        if ($desktopWindow.HasExited) { throw 'Desktop exited during Dashboard measurement.' }
        $trials = @($lines | Where-Object { $_ -match ' DashboardTrial ' })
        if ($trials.Count -ge 20) { break }
        Start-Sleep -Milliseconds 500
    } while ($timer.Elapsed.TotalSeconds -lt 125)
    if ($trials.Count -ne 20) { Evidence "Dashboard p95 FAIL expected 20 WebView2 trials; found $($trials.Count)."; return $false }
    $times = for ($index = 1; $index -le 20; $index++) {
        if ($trials[$index - 1] -cnotmatch " DashboardTrial n=$index; ms=([0-9]+\.[0-9]+)$") {
            throw "Invalid Dashboard evidence for trial $index."
        }
        $value = [double]::Parse($Matches[1],[Globalization.CultureInfo]::InvariantCulture)
        if ($value -le 0 -or $value -ge 5000) { throw "Invalid Dashboard duration for trial $index." }
        Evidence ('Dashboard trial={0}; navigation-to-connected-adapter-ms={1:F1}' -f $index,$value)
        $value
    }
    $ordered = @($times | Sort-Object)
    $p95 = $ordered[[int][Math]::Ceiling(0.95 * $ordered.Count) - 1]
    $passed = $p95 -le 1500
    Evidence ('Dashboard navigation p95={0:F1} ms; count={1}; result={2}' -f $p95,$ordered.Count,$(if ($passed) {'PASS'} else {'FAIL'}))
    return $passed
}

function Assert-ReferenceContinuity([string] $Name, [long] $PreviousUtcMs, [long] $UtcMs, [long] $PreviousElapsedMs, [long] $ElapsedMs) {
    $wallGap = $UtcMs - $PreviousUtcMs
    $monotonicGap = $ElapsedMs - $PreviousElapsedMs
    if ($wallGap -lt 0 -or $wallGap -gt 15000 -or $monotonicGap -lt 0 -or $monotonicGap -gt 15000) {
        throw "$Name sampling interrupted (wall gap ms=$wallGap; monotonic gap ms=$monotonicGap)."
    }
}

function Assert-ReferenceProbe($Process, [string] $Name, [string] $Log, [switch] $MustEnd) {
    if (!$Process.HasExited) {
        if ($MustEnd) { throw "$Name process did not finish (pid=$($Process.Id))." }
        return
    }
    $code = $Process.ExitCode
    if ($null -eq $code -or $code -ne 0) {
        $detail = @(Read-SharedLines $Log | Where-Object { $_ -match '^(FAIL|SAMPLE-ERROR|ATTRIBUTION FAIL)' } | Select-Object -Last 2)
        throw "$Name failed (pid=$($Process.Id); exit=$code). $($detail -join ' ')"
    }
}

function Get-ReferenceSlotDelay([long] $ScheduledMs, [long] $ElapsedMs) {
    if ($ElapsedMs -ge $ScheduledMs + 10000) {
        throw "Reference sampler missed its scheduled slot (scheduled ms=$ScheduledMs; elapsed ms=$ElapsedMs)."
    }
    return [int][Math]::Max(0, $ScheduledMs - $ElapsedMs)
}

function Read-ReferenceProcessCounters($Category, [int] $ServiceId, [int] $DesktopId) {
    $snapshot = $Category.ReadCategory()
    $identities = $snapshot['ID Process']
    $parents = $snapshot['Creating Process ID']
    $memory = $snapshot['Working Set - Private']
    $handles = $snapshot['Handle Count']
    $desktopIds = [Collections.Generic.HashSet[int]]::new()
    [void]$desktopIds.Add($DesktopId)
    $webViews = @($identities.Values | Where-Object InstanceName -match '^msedgewebview2(?:#[0-9]+)?$')
    do {
        $priorCount = $desktopIds.Count
        foreach ($child in $webViews) {
            if ($desktopIds.Contains([int]$parents[$child.InstanceName].RawValue)) {
                [void]$desktopIds.Add([int]$child.RawValue)
            }
        }
    } while ($desktopIds.Count -gt $priorCount)

    $serviceRows = @($identities.Values | Where-Object RawValue -eq $ServiceId)
    $desktopRows = @($identities.Values | Where-Object { $desktopIds.Contains([int]$_.RawValue) })
    if ($serviceRows.Count -ne 1 -or $desktopIds.Count -lt 2 -or $desktopRows.Count -ne $desktopIds.Count) {
        throw 'Required private working-set process counters are missing or ambiguous.'
    }
    $serviceName = $serviceRows[0].InstanceName
    [pscustomobject]@{
        ServiceBytes=[long]$memory[$serviceName].RawValue
        DesktopBytes=[long]($desktopRows | ForEach-Object { $memory[$_.InstanceName].RawValue } | Measure-Object -Sum).Sum
        ServiceHandles=[long]$handles[$serviceName].RawValue
        DesktopHandles=[long]($desktopRows | ForEach-Object { $handles[$_.InstanceName].RawValue } | Measure-Object -Sum).Sum
        DesktopProcesses=$desktopRows.Count
    }
}

function Measure-ReferenceStage([string] $Name, [int] $Seconds, [double] $CpuLimit, [switch] $Load) {
    $output = Join-Path $evidence "$Name-Process.csv"
    $telemetry = Join-Path $clientLogs "$Name-Telemetry.txt"
    $loadLog = Join-Path $clientLogs "$Name-Load.txt"
    $servicePid = [int]$state.ProcessId
    $serviceProcess = [Diagnostics.Process]::GetProcessById($servicePid)
    $category = [Diagnostics.PerformanceCounterCategory]::new('Process')
    $writer = $null
    $clock = [Diagnostics.Stopwatch]::new()
    $maximumService = [long]0
    $maximumDesktop = [long]0
    $originalDb = [long]0
    $lastDb = [long]0
    $samples = 0
    $previousElapsedMs = [long]0
    $previousWriteMs = [long]0
    $scheduledMs = [long]0
    $probeMs = $perfReadMs = $dbReadMs = $schedulerLagMs = 0
    $step = 'setup'
    try {
        $writer = [IO.StreamWriter]::new($output,$false,[Text.Encoding]::ASCII)
        $writer.AutoFlush = $true
        $writer.WriteLine('utcMs,elapsedMs,serviceCpuMs,servicePrivateWorkingSet,desktopPrivateWorkingSet,sqliteBytes,serviceHandles,desktopHandles,desktopProcesses,scheduledMs,schedulerLagMs,probeMs,perfReadMs,dbReadMs,previousWriteMs,gc0,gc1,gc2')
        # Initialize PerfLib and these PowerShell paths outside the measured interval.
        $null = Read-ReferenceProcessCounters $category $servicePid $desktopProcess.Id
        $observer = Start-EvidenceProbe "--observe ""$telemetry"" $Seconds 10000"
        $generator = if ($Load) { Start-EvidenceProbe "--reference-load ""$loadLog"" $Seconds" } else { $null }
        $firstCpu = $serviceProcess.TotalProcessorTime.TotalMilliseconds
        $started = Get-Date
        $previousUtcMs = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()
        $clock.Start()
        Evidence "$Name IN_PROGRESS utc=$([DateTime]::UtcNow.ToString('o')); targetSeconds=$Seconds; servicePid=$servicePid; desktopPid=$($desktopProcess.Id); observerPid=$($observer.Id)"
        for ($scheduledMs = 0; $scheduledMs -lt $Seconds * 1000; $scheduledMs += 10000) {
            $step = 'schedule'
            $probeMs = $perfReadMs = $dbReadMs = $schedulerLagMs = 0
            while (($delay = Get-ReferenceSlotDelay $scheduledMs $clock.ElapsedMilliseconds) -gt 0) {
                Start-Sleep -Milliseconds $delay
            }
            $sampleStart = $clock.ElapsedMilliseconds
            $schedulerLagMs = $sampleStart - $scheduledMs
            Assert-ReferenceContinuity $Name $previousUtcMs ([DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()) $previousElapsedMs $sampleStart
            $step = 'probe'
            if (($scheduledMs % 60000) -eq 0 -and $HostDiskMarker -and (Test-Path -LiteralPath $HostDiskMarker)) {
                throw "$Name interrupted by the host disk capacity guard."
            }
            if ($serviceProcess.HasExited -or $desktopProcess.HasExited) { throw "$Name original service or Desktop process exited." }
            Assert-ReferenceProbe $observer "$Name Named Pipe observer" $telemetry
            if ($Load) { Assert-ReferenceProbe $generator "$Name traffic generator" $loadLog }
            $afterProbe = $clock.ElapsedMilliseconds
            $probeMs = $afterProbe - $sampleStart
            $step = 'process counters'
            $serviceProcess.Refresh()
            $counters = Read-ReferenceProcessCounters $category $servicePid $desktopProcess.Id
            $cpuMs = [long]($serviceProcess.TotalProcessorTime.TotalMilliseconds - $firstCpu)
            $afterPerf = $clock.ElapsedMilliseconds
            $perfReadMs = $afterPerf - $afterProbe
            $serviceBytes = $counters.ServiceBytes
            $desktopBytes = $counters.DesktopBytes
            if ($serviceBytes -le 0 -or $desktopBytes -le 0) { throw 'Invalid private working-set counter.' }
            $step = 'SQLite metadata'
            $db = Get-Item -LiteralPath (Join-Path $data 'Data\wirevanta.sqlite')
            $wal = Get-Item -LiteralPath ($db.FullName + '-wal') -ErrorAction SilentlyContinue
            $lastDb = [long]$db.Length
            if ($null -ne $wal) { $lastDb += [long]$wal.Length }
            if ($samples -eq 0) { $originalDb = $lastDb }
            $maximumService = [Math]::Max($maximumService,$serviceBytes)
            $maximumDesktop = [Math]::Max($maximumDesktop,$desktopBytes)
            $samples++
            $nowMs = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()
            $sampleElapsed = $clock.ElapsedMilliseconds
            $dbReadMs = $sampleElapsed - $afterPerf
            $step = 'capture continuity'
            Assert-ReferenceContinuity $Name $previousUtcMs $nowMs $previousElapsedMs $sampleElapsed
            $previousUtcMs = $nowMs
            $previousElapsedMs = $sampleElapsed
            $step = 'write'
            $writer.WriteLine("$nowMs,$sampleElapsed,$cpuMs,$serviceBytes,$desktopBytes,$lastDb,$($counters.ServiceHandles),$($counters.DesktopHandles),$($counters.DesktopProcesses),$scheduledMs,$schedulerLagMs,$probeMs,$perfReadMs,$dbReadMs,$previousWriteMs,$([GC]::CollectionCount(0)),$([GC]::CollectionCount(1)),$([GC]::CollectionCount(2))")
            $previousWriteMs = $clock.ElapsedMilliseconds - $sampleElapsed
        }
        $step = 'end continuity'
        while (($delay = Get-ReferenceSlotDelay ($Seconds * 1000) $clock.ElapsedMilliseconds) -gt 0) {
            Start-Sleep -Milliseconds $delay
        }
        $elapsed = $clock.Elapsed.TotalMilliseconds
        Assert-ReferenceContinuity $Name $previousUtcMs ([DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()) $previousElapsedMs ([long]$elapsed)
        $step = 'result validation'
        $serviceProcess.Refresh()
        $meanCpu = 100 * ($serviceProcess.TotalProcessorTime.TotalMilliseconds - $firstCpu) / ($elapsed * [Environment]::ProcessorCount)
        [void]$observer.WaitForExit(30000)
        Assert-ReferenceProbe $observer "$Name Named Pipe observer" $telemetry -MustEnd
        $frames = @(Read-TelemetrySamples $telemetry)
        $errors = @(Get-Content -LiteralPath $telemetry | Where-Object { $_ -match '^SAMPLE-ERROR ' })
        $bad = @($frames | Where-Object { $_.Adapters -ne 'ready' -or $_.ETW -ne 'ready' -or
            [long]$_.QueueLost -ne 0 -or [long]$_.EtwLost -ne 0 -or [int]$_.Ready -le 0 -or
            [Math]::Abs([long]$_.Captured - [long]$_.Frame) -gt 3000 })
        $continuous = $frames.Count -ge [Math]::Floor($Seconds / 10) -and
            [long]$frames[-1].Captured - [long]$frames[0].Captured -ge ($Seconds - 10) * 1000
        for ($j=1; $continuous -and $j -lt $frames.Count; $j++) {
            if ([long]$frames[$j].Captured - [long]$frames[$j-1].Captured -gt 15000) { $continuous = $false }
        }
        $sleepEvents = @(Get-WinEvent -FilterHashtable @{
            LogName='System'; ProviderName='Microsoft-Windows-Kernel-Power'; Id=42,506; StartTime=$started
        } -ErrorAction SilentlyContinue)
        $loads = 0
        if ($Load) {
            [void]$generator.WaitForExit(30000)
            Assert-ReferenceProbe $generator "$Name traffic generator" $loadLog -MustEnd
            $loadLines = @(Get-Content -LiteralPath $loadLog)
            $loads = @($loadLines | Where-Object { $_ -match '^LOAD [0-9]+,589824$' }).Count
            $attributed = @($loadLines | Where-Object { $_ -match '^ATTRIBUTION PASS;' }).Count
            if ($attributed -ne $loads) { throw "$Name independent process-attribution count differs from the completed load count." }
        }
        $passed = $meanCpu -le $CpuLimit -and $maximumService -lt 150000000 -and $maximumDesktop -lt 350000000 -and
            $continuous -and $bad.Count -eq 0 -and $errors.Count -eq 0 -and $sleepEvents.Count -eq 0 -and
            (-not $Load -or $loads -eq [Math]::Floor($Seconds / 30))
        Evidence ('{0} {1}; elapsedMs={2:F0}; samples={3}; telemetrySamples={4}; meanCpuPercent={5:F3}; servicePrivateWorkingSetMax={6}; desktopPrivateWorkingSetMax={7}; sqliteBytesStart={8}; sqliteBytesEnd={9}; badSamples={10}; pipeErrors={11}; sleepEvents={12}; completedLoadCycles={13}' -f
            $Name,$(if ($passed) {'PASS'} else {'FAIL'}),$elapsed,$samples,$frames.Count,$meanCpu,$maximumService,$maximumDesktop,$originalDb,$lastDb,$bad.Count,$errors.Count,$sleepEvents.Count,$loads)
        Evidence "$Name ended utc=$([DateTime]::UtcNow.ToString('o'))"
        return $passed
    }
    catch {
        Evidence "$Name diagnostics step=$step; scheduledMs=$scheduledMs; elapsedMs=$($clock.ElapsedMilliseconds); schedulerLagMs=$schedulerLagMs; probeMs=$probeMs; perfReadMs=$perfReadMs; dbReadMs=$dbReadMs; previousWriteMs=$previousWriteMs; gc0=$([GC]::CollectionCount(0)); gc1=$([GC]::CollectionCount(1)); gc2=$([GC]::CollectionCount(2))"
        throw
    }
    finally {
        if ($null -ne $writer) { $writer.Dispose() }
        $serviceProcess.Dispose()
    }
}

function Test-ReferenceEvidence {
    if (-not $Reference) { Evidence 'Reference performance and soak NOT RUN. Select -Reference on the 16 GB SSD guest.'; return $false }
    $memory = [long](Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory
    $configuredMemory = [long]0
    foreach ($module in @(Get-CimInstance Win32_PhysicalMemory)) { $configuredMemory += [long]$module.Capacity }
    # VirtualBox can reserve a small portion of the assigned RAM and report no SMBIOS memory modules.
    $assignmentConfirmed = [Math]::Max($configuredMemory,[long]$AssignedMemoryMiB * 1MB) -ge 16GB
    if ((!$assignmentConfirmed -and $memory -lt 16GB) -or $memory -lt (16GB - 256MB) -or
        [Environment]::ProcessorCount -lt 4) {
        Evidence "Reference performance and soak BLOCKED requires at least 4 vCPU and 16 GiB assigned RAM. Physical bytes=$memory; SMBIOS bytes=$configuredMemory; host assigned MiB=$AssignedMemoryMiB."
        return $false
    }
    Evidence "Reference RAM PASS physical bytes=$memory; SMBIOS bytes=$configuredMemory; host assigned MiB=$AssignedMemoryMiB."
    $systemDisk = (Get-Partition -DriveLetter $env:SystemDrive[0]).DiskNumber
    $storage = @(Get-PhysicalDisk | Where-Object { $_.DeviceId -eq [string]$systemDisk })
    $ssdObserved = $storage.Count -eq 1 -and [string]$storage[0].MediaType -eq 'SSD'
    if ($ssdObserved) { Evidence 'Reference system disk media SSD PASS' }
    else { Evidence 'Reference SSD backing BLOCKED guest did not identify its system disk as SSD. Retain the independent host-backing evidence.' }
    $dashboard = $FollowUpCase -eq 'Dashboard'
    $mode = if ($dashboard) { 'dashboard' } else { '0' }
    $script:desktopProcess = Start-StandardProcess $desktop "--phase13-shell-report ""$trayEvidence"" $mode"
    $warmup = [Diagnostics.Stopwatch]::StartNew()
    do {
        if ($desktopProcess.HasExited) { throw 'Desktop exited during the reference warmup.' }
        $desktopProcess.Refresh()
        $desktopLines = @(Read-SharedLines $trayEvidence)
        if ($desktopProcess.MainWindowHandle -ne [IntPtr]::Zero -and $desktopLines -match ' InitialRoute overview$') { break }
        Start-Sleep -Seconds 1
    } while ($warmup.Elapsed.TotalSeconds -lt 30)
    if ($desktopProcess.MainWindowHandle -eq [IntPtr]::Zero -or -not (@(Read-SharedLines $trayEvidence) -match ' InitialRoute overview$')) {
        throw 'Reference Desktop WebView2 did not initialize on Overview.'
    }
    Evidence 'Use the test Desktop Overview page for the reference measurements.'
    if ($dashboard) {
        if (!$ssdObserved) { return $false }
        return (Test-DashboardLatency $desktopProcess)
    }
    if ($FollowUpCase -eq 'All') {
        $null = Read-Host 'Keep the guest awake for the full run, then press Enter'
    }
    Run-Probe --reference-load ReferenceWarmup -FromStandard -Details @('12')
    $passed = $ssdObserved
    $preflight = $FollowUpCase -eq 'Preflight'
    $stages = if ($FollowUpCase -eq 'SamplingPreflight') { @(
        @{ Name='SamplingPreflight'; Seconds=480; Limit=3.0; Load=$true }
    ) } elseif ($FollowUpCase -eq 'ReferenceRemaining') { @(
        @{ Name='Normal'; Seconds=1800; Limit=3.0; Load=$true },
        @{ Name='Soak'; Seconds=86400; Limit=3.0; Load=$true }
    ) } elseif ($preflight) { @(
        @{ Name='PreflightIdle'; Seconds=300; Limit=1.0; Load=$false },
        @{ Name='PreflightNormal'; Seconds=120; Limit=3.0; Load=$true }
    ) } else { @(
        @{ Name='Idle'; Seconds=600; Limit=1.0; Load=$false },
        @{ Name='Normal'; Seconds=1800; Limit=3.0; Load=$true },
        @{ Name='Soak'; Seconds=86400; Limit=3.0; Load=$true }
    ) }
    foreach ($stage in $stages) {
        if ($stage.Name -eq 'Soak' -and !$passed) { Evidence 'Soak NOT RUN because reference validation did not pass.'; break }
        if (-not (Measure-ReferenceStage $stage.Name $stage.Seconds $stage.Limit -Load:$stage.Load)) { $passed = $false }
    }
    return $passed
}

function Invoke-Phase13Remaining {
    if ($LabVpnDirectory) {
        try { return (Test-VpnEvidence) }
        catch { Evidence "VPN FAIL $($_.Exception.Message)"; return $false }
    }
    if ($FollowUpCase -eq 'Policy') { return (Test-GpoEvidence) }
    if ($FollowUpCase -in 'Reference','Preflight','Dashboard','SamplingPreflight','ReferenceRemaining') { return (Test-ReferenceEvidence) }
    $all = $true
    foreach ($name in @('GPO','Sleep','Peer','VPN','Reference')) {
        try {
            $passed = switch ($name) {
                'GPO' { Test-GpoEvidence }
                'Sleep' { Test-SleepEvidence }
                'Peer' {
                    if ($VpnInterfaceIndex -gt 0) { $true }
                    else { Invoke-PeerEvidence }
                }
                'VPN' {
                    $vpnPassed = Test-VpnEvidence
                    $vpnPassed -and ($Peer4 -ne '-' -and $Peer6 -ne '-')
                }
                'Reference' { Test-ReferenceEvidence }
            }
            if (-not $passed) { $all = $false }
        }
        catch { Evidence "$name follow-up FAIL $($_.Exception.Message)"; $all = $false }
    }
    return $all
}
