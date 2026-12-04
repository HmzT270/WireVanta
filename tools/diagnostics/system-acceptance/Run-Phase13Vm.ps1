[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('WireVanta-Test')][string] $ConfirmVm,
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string] $StandardUser,
    [switch] $RepeatInteractiveChecks,
    [string] $R8PayloadRoot,
    [ValidatePattern('^[A-Fa-f0-9]{64}$')][string] $MeasurementManifestSha256,
    [string] $Peer4 = '-',
    [string] $Peer6 = '-',
    [ValidateRange(1024,65535)][int] $PeerPort = 47170,
    [switch] $CheckSleep,
    [int] $VpnInterfaceIndex = 0,
    [ValidateSet('None','Allowed','Restricted')][string] $Gpo = 'Allowed',
    [switch] $Reference,
    [PSCredential] $StandardCredential,
    [string] $LabVpnDirectory,
    [ValidateSet('All','Policy','Reference','Preflight','Dashboard','SamplingPreflight','ReferenceRemaining')][string] $FollowUpCase = 'All',
    [ValidateRange(0,1048576)][int] $AssignedMemoryMiB,
    [string] $HostDiskMarker
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$remaining = -not [string]::IsNullOrEmpty($R8PayloadRoot)
$currentMeasurement = -not [string]::IsNullOrEmpty($MeasurementManifestSha256)
$runStarted = Get-Date
if ($currentMeasurement -and ($remaining -or $RepeatInteractiveChecks -or $Reference -or $CheckSleep -or
    $Peer4 -ne '-' -or $Peer6 -ne '-' -or $Gpo -eq 'Restricted' -or $VpnInterfaceIndex -ne 0)) {
    throw 'The current measurement package runs only the isolated loopback and late-send cases.'
}
if ($remaining -and $RepeatInteractiveChecks) { throw 'Choose the Phase 13 remaining checks without repeating the interactive r5 checks.' }
if (!$remaining -and $FollowUpCase -ne 'All') { throw 'A targeted follow-up requires the verified r8 payload.' }
$payloadRoot = if ($remaining) { (Resolve-Path -LiteralPath $R8PayloadRoot).ProviderPath } else { $PSScriptRoot }
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = [Security.Principal.WindowsPrincipal]::new($identity)
$vm = Get-CimInstance Win32_ComputerSystem
$os = Get-CimInstance Win32_OperatingSystem
if ($vm.Model -notmatch 'VirtualBox' -or [int]$os.BuildNumber -lt 26100 -or
    [Runtime.InteropServices.RuntimeInformation]::OSArchitecture -ne 'X64' -or
    $identity.Name.Split('\')[-1] -ne 'WireVantaAdmin' -or
    -not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Run in the WireVanta-Test VirtualBox guest as WireVantaAdmin in elevated 64-bit Windows PowerShell.'
}

$reader = Get-LocalUser -Name $StandardUser
$administrators = [Security.Principal.SecurityIdentifier]::new('S-1-5-32-544')
if (-not $reader.Enabled -or $reader.SID -eq $identity.User -or
    $reader.SID -in (Get-LocalGroupMember -SID $administrators).SID) {
    throw 'Choose a distinct, enabled local standard account.'
}
$account = "$env:COMPUTERNAME\$($reader.Name)"
$testSession = [Diagnostics.Process]::GetCurrentProcess().SessionId
$shell = @(Get-CimInstance Win32_Process -Filter "Name='explorer.exe' AND SessionId=$testSession" |
    Where-Object { (Invoke-CimMethod -InputObject $_ -MethodName GetOwnerSid).Sid -eq $reader.SID.Value })
if ($testSession -le 0 -or $shell.Count -eq 0) {
    throw 'Sign in to the Windows desktop as the standard user first. Open Windows PowerShell as administrator from that desktop using WireVantaAdmin.'
}
$credential = $StandardCredential
if ($null -eq $credential) { $credential = Get-Credential -UserName $account -Message 'WireVanta-Test standard user' }
if ($null -eq $credential -or
    [Security.Principal.NTAccount]::new($credential.UserName).Translate([Security.Principal.SecurityIdentifier]) -ne $reader.SID) {
    throw 'Enter the designated VM standard account in the Windows dialog.'
}

$programs = [Environment]::GetFolderPath([Environment+SpecialFolder]::ProgramFiles)
$shared = [Environment]::GetFolderPath([Environment+SpecialFolder]::CommonApplicationData)
$application = Join-Path $programs 'WireVanta'
$data = Join-Path $shared 'WireVanta'
$groupName = 'WireVanta Readers'
if ((Get-Service WireVanta -ErrorAction SilentlyContinue) -or
    (Get-LocalGroup -Name $groupName -ErrorAction SilentlyContinue) -or
    (Test-Path -LiteralPath $application) -or (Test-Path -LiteralPath $data)) {
    throw 'A WireVanta service, group, or product directory already exists. Use a clean test snapshot.'
}
if (Get-NetFirewallRule -Group 'WireVanta.Managed' -ErrorAction SilentlyContinue) {
    throw 'WireVanta-managed firewall rules already exist. Use a clean test snapshot.'
}
foreach ($required in @('Desktop\WireVanta.Desktop.exe', 'Service\WireVanta.Service.exe', 'Probe\WireVanta.Acceptance.exe')) {
    if (-not (Test-Path -LiteralPath (Join-Path $payloadRoot $required) -PathType Leaf)) { throw "Missing $required." }
}
$measurementBinary = (Get-Item -LiteralPath (Join-Path $payloadRoot 'Service/WireVanta.Service.dll')).VersionInfo.ProductVersion -match '\+phase15\.measurement'
if ($measurementBinary -ne $currentMeasurement) {
    throw 'A current measurement payload requires the caller-supplied manifest SHA-256.'
}
$manifestFile = Join-Path $payloadRoot 'PAYLOAD-SHA256.txt'
if ($currentMeasurement -and (Get-FileHash -LiteralPath $manifestFile -Algorithm SHA256).Hash -ne $MeasurementManifestSha256) {
    throw 'The measurement payload does not match its expected manifest.'
}
if ($remaining -and (Get-FileHash -LiteralPath $manifestFile).Hash -ne '6A7E904577F8269D03362D928955233E81C0B9AB06547A9E0C82C16E04860531') {
    throw 'The mounted payload is not the accepted r8 package.'
}
$manifest = @(Get-Content -LiteralPath $manifestFile)
$listed = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
foreach ($line in $manifest) {
    if ($line -notmatch '^([A-Fa-f0-9]{64})  (Run-Phase13Vm\.ps1|Test-EtwManifest\.ps1|(?:Desktop|Service|Probe)\\[^:]+)$') {
        throw 'Invalid package checksum entry.'
    }
    $expected = $Matches[1]
    $path = [IO.Path]::GetFullPath((Join-Path $payloadRoot $Matches[2]))
    if (!$listed.Add($path)) { throw 'Duplicate payload checksum entry.' }
    if (-not $path.StartsWith($payloadRoot.TrimEnd('\') + '\', [StringComparison]::OrdinalIgnoreCase) -or
        (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $expected) {
        throw 'The test ISO payload does not match its SHA-256 manifest.'
    }
}
if ($manifest.Count -lt 4) { throw 'The package checksum manifest is incomplete.' }
if ($currentMeasurement) {
    $actual = @(Get-ChildItem -LiteralPath $payloadRoot -Force -Recurse | Where-Object {
        if ($_.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'The measurement payload contains a reparse point.' }
        -not $_.PSIsContainer -and $_.FullName -ne $manifestFile
    })
    if ($actual.Count -ne $listed.Count -or @($actual | Where-Object { !$listed.Contains($_.FullName) }).Count) {
        throw 'The measurement payload contains files outside its verified manifest.'
    }
}
if ($remaining) {
    $overlayManifest = @(Get-Content -LiteralPath (Join-Path $PSScriptRoot 'FOLLOWUP-SHA256.txt'))
    $names = @('Run-Phase13Vm.ps1','Test-EtwManifest.ps1','Run-Phase13Remaining.ps1','WireVanta.Acceptance.dll','Start-Phase13Peer.ps1')
    $referenceFiles = @{ 'WireVanta.Desktop.dll' = 'Desktop'; 'WireVanta.Service.runtimeconfig.json' = 'Service' }
    if ($Reference -or @($referenceFiles.Keys | Where-Object { Test-Path -LiteralPath (Join-Path $PSScriptRoot $_) -PathType Leaf }).Count) {
        $names += @($referenceFiles.Keys)
    }
    $verified = @()
    foreach ($line in $overlayManifest) {
        if ($line -notmatch '^([A-Fa-f0-9]{64})  ([A-Za-z0-9.-]+)$' -or $Matches[2] -notin $names -or $Matches[2] -in $verified) {
            throw 'Invalid follow-up checksum entry.'
        }
        $fileName = $Matches[2]
        if ((Get-FileHash -LiteralPath (Join-Path $PSScriptRoot $fileName)).Hash -ne $Matches[1]) {
            throw "Follow-up checksums differ for $fileName."
        }
        $verified += $fileName
    }
    if ($verified.Count -ne $names.Count) { throw 'Follow-up checksum manifest incomplete.' }
    . (Join-Path $PSScriptRoot 'Run-Phase13Remaining.ps1')
}

$run = [guid]::NewGuid().ToString('N')
$evidence = Join-Path $shared "WireVanta-Phase13-$run"
$clientLogs = Join-Path $evidence 'Client'
$report = Join-Path $evidence 'Run.txt'
$svc = Join-Path $application 'Service\WireVanta.Service.exe'
$desktop = Join-Path $application 'Desktop\WireVanta.Desktop.exe'
$probe = Join-Path $application 'Probe\WireVanta.Acceptance.exe'
$workload = Join-Path $application 'Probe\WvVmTraffic.exe'
$registered = $false
$installedOwned = $false
$dataOwned = $false
$group = $null
$desktopProcess = $null
$additionalProcesses = [Collections.Generic.List[Diagnostics.Process]]::new()
$workProcess = $null
$workLog = Join-Path $clientLogs 'FirewallWorkload.txt'
$trayEvidence = Join-Path $clientLogs 'Desktop.txt'
$failed = $false
$inherit = [Security.AccessControl.InheritanceFlags]'ContainerInherit, ObjectInherit'
$system = [Security.Principal.SecurityIdentifier]::new('S-1-5-18')

function Evidence([string] $Line) {
    Add-Content -LiteralPath $report -Value $Line -Encoding UTF8
    Write-Host $Line
}
function Read-SharedLines([string] $Path) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { return }
    $share = [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete
    $file = [IO.File]::Open($Path, [IO.FileMode]::Open, [IO.FileAccess]::Read, $share)
    try {
        $reader = [IO.StreamReader]::new($file)
        while (-not $reader.EndOfStream) { $reader.ReadLine() }
    }
    finally { $file.Dispose() }
}
function Permit($Acl, $Sid, $Rights) {
    $Acl.AddAccessRule([Security.AccessControl.FileSystemAccessRule]::new($Sid, $Rights, $inherit, 'None', 'Allow'))
}
function Invoke-TestScm([string[]] $Parts) {
    & sc.exe @Parts | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "SCM $($Parts[0]) failed ($LASTEXITCODE)." }
}
function Start-StandardProcess([string] $Executable, [string] $Arguments = '') {
    # Keep the handle returned by secondary logon so Windows can report the exit code.
    $start = [Diagnostics.ProcessStartInfo]::new($Executable, $Arguments)
    $start.UseShellExecute = $false
    $start.UserName = $reader.Name
    $start.Domain = $env:COMPUTERNAME
    $start.Password = $credential.Password
    $start.LoadUserProfile = $true
    $start.WorkingDirectory = Split-Path -Parent $Executable
    return [Diagnostics.Process]::Start($start)
}
function Run-Probe([string] $Action, [string] $Name, [switch] $FromStandard, [string[]] $Details = @()) {
    $file = Join-Path $(if ($FromStandard) { $clientLogs } else { $evidence }) "$Name.txt"
    $arguments = "$Action ""$file"""
    if ($FromStandard) {
        foreach ($detail in $Details) {
            if ($detail -notmatch '^[0-9]+$' -and
                ($Action -ne '--external-traffic' -or $detail -notmatch '^(?:-|[0-9A-Fa-f:.]+)$')) {
                throw 'Expected a numeric probe argument or a literal lab IP address.'
            }
            $arguments += " $detail"
        }
        $process = Start-StandardProcess $probe $arguments
        try {
            $deadlineMs = if ($Action -eq '--traffic') { 345000 } else { 100000 }
            if (-not $process.WaitForExit($deadlineMs)) { throw "$Name timed out." }
            $code = $process.ExitCode
        } finally {
            if (-not $process.HasExited) { $process.Kill() }
            $process.Dispose()
        }
    } else {
        & $probe $Action $file @Details
        $code = $LASTEXITCODE
    }
    if (-not (Test-Path -LiteralPath $file)) { throw "$Name produced no evidence (exit=$code)." }
    $lines = @(Get-Content -LiteralPath $file)
    $lines | ForEach-Object { Evidence "  $_" }
    if ($null -eq $code -or @($lines | Where-Object { $_ -match '^RESULT=' }).Count -ne 1 -or $lines[-1] -ne "RESULT=$code") {
        throw "$Name Windows exit status and evidence do not agree (exit=$code)."
    }
    if ($code -ne 0) { throw "$Name returned $code." }
    Evidence "$Name PASS"
}
function Clear-OwnedDirectory([string] $Path, [string] $ExpectedParent) {
    if (-not (Test-Path -LiteralPath $Path)) { return }
    $item = Get-Item -LiteralPath $Path
    $actual = (Resolve-Path -LiteralPath $Path).ProviderPath
    $allowed = Join-Path (Resolve-Path -LiteralPath $ExpectedParent).ProviderPath 'WireVanta'
    if ($actual -ne $allowed -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Unsafe cleanup target $actual."
    }
    Remove-Item -LiteralPath $actual -Recurse -Force
}

$evidenceAcl = [Security.AccessControl.DirectorySecurity]::new()
$evidenceAcl.SetAccessRuleProtection($true, $false)
Permit $evidenceAcl $administrators 'FullControl'
Permit $evidenceAcl $system 'FullControl'
Permit $evidenceAcl $reader.SID 'ReadAndExecute'
[IO.Directory]::CreateDirectory($evidence, $evidenceAcl) | Out-Null
New-Item -ItemType Directory -Path $clientLogs | Out-Null
$clientAcl = Get-Acl -LiteralPath $clientLogs
Permit $clientAcl $reader.SID 'Modify'
Set-Acl -LiteralPath $clientLogs -AclObject $clientAcl
$revision = (Get-ItemProperty -LiteralPath 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion' -Name UBR).UBR
$packageLabel = if ($currentMeasurement) { 'Phase15-measurement' } else { 'Phase13-r8' }
Evidence "Package=$packageLabel; FollowUp=$remaining; VM=$ConfirmVm; Windows=$($os.Caption); Build=$($os.BuildNumber); UBR=$revision; architecture=x64"
if ($currentMeasurement) { Evidence "Expected payload manifest SHA-256=$MeasurementManifestSha256" }
Evidence "Evidence path $report"
Evidence "Payload SHA-256 manifest PASS ($($manifest.Count) files)"
Evidence "Interactive session=$testSession; standard Explorer PID=$($shell[0].ProcessId); requester=$($reader.SID.Value); coordinator=$($identity.User.Value)"

try {
    New-Item -ItemType Directory -Path $application | Out-Null
    $installedOwned = $true
    foreach ($folder in @('Desktop', 'Service', 'Probe')) {
        Copy-Item -LiteralPath (Join-Path $payloadRoot $folder) -Destination $application -Recurse
    }
    if ($remaining) {
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'WireVanta.Acceptance.dll') -Destination (Join-Path $application 'Probe\WireVanta.Acceptance.dll') -Force
        foreach ($file in $referenceFiles.Keys | Where-Object { $_ -in $verified }) {
            Copy-Item -LiteralPath (Join-Path $PSScriptRoot $file) -Destination (Join-Path $application $referenceFiles[$file]) -Force
        }
    }
    if ($RepeatInteractiveChecks) { Copy-Item -LiteralPath $probe -Destination $workload }
    $group = New-LocalGroup -Name $groupName -Description 'Temporary WireVanta Phase 13 Readers'
    $create = Invoke-CimMethod -ClassName Win32_Service -MethodName Create -Arguments @{
        Name = 'WireVanta'
        DisplayName = 'WireVanta'
        PathName = '"' + $svc + '"'
        ServiceType = [byte]16
        ErrorControl = [byte]1
        StartMode = 'Manual'
        DesktopInteract = $false
        StartName = 'NT AUTHORITY\LocalService'
    }
    if ($create.ReturnValue -ne 0) { throw "SCM create failed ($($create.ReturnValue))." }
    $registered = $true
    Invoke-TestScm @('sidtype','WireVanta','unrestricted')
    $serviceSid = [Security.Principal.NTAccount]::new('NT SERVICE\WireVanta').Translate([Security.Principal.SecurityIdentifier])
    $dataAcl = [Security.AccessControl.DirectorySecurity]::new()
    $dataAcl.SetAccessRuleProtection($true, $false)
    Permit $dataAcl $administrators 'FullControl'
    Permit $dataAcl $system 'FullControl'
    Permit $dataAcl $serviceSid 'Modify'
    [IO.Directory]::CreateDirectory($data, $dataAcl) | Out-Null
    $dataOwned = $true

    Start-Service WireVanta
    $state = Get-CimInstance Win32_Service -Filter "Name='WireVanta'"
    if ($state.StartName -ne 'NT AUTHORITY\LocalService' -or $state.ProcessId -le 0) {
        throw 'Unexpected account or PID for the SCM instance.'
    }
    Evidence 'SCM LocalService identity PASS'
    $ready = $false
    for ($step = 0; $step -lt 8 -and -not $ready; $step++) {
        & $probe --health (Join-Path $evidence 'Ready.txt')
        $ready = $LASTEXITCODE -eq 0
        if (-not $ready) { Start-Sleep -Seconds 1 }
    }
    if (-not $ready) { throw 'Production IPC did not report ready.' }
    if (Get-NetTCPConnection -State Listen | Where-Object OwningProcess -EQ $state.ProcessId) {
        throw 'The backend process opened an inbound TCP listener.'
    }
    Evidence 'Backend TCP listener count=0 PASS'
    if (-not $remaining) {
        try { Run-Probe --denied NonReader -FromStandard } catch { $failed = $true; Evidence "NonReader FAIL $($_.Exception.Message)" }
    }
    Add-LocalGroupMember -Group $group -Member $account
    try { Run-Probe --health Reader -FromStandard } catch { $failed = $true; Evidence "Reader FAIL $($_.Exception.Message)" }
    try { & (Join-Path $PSScriptRoot 'Test-EtwManifest.ps1') | ForEach-Object { Evidence $_ } }
    catch { $failed = $true; Evidence "ETW registered manifest FAIL $($_.Exception.Message)" }
    $traceReady = $true
    try { Run-Probe --trace-ready EtwSubscription -FromStandard }
    catch { $failed = $true; $traceReady = $false; Evidence "EtwSubscription FAIL $($_.Exception.Message)" }
    if ($traceReady -and $remaining) {
        Evidence 'The r8 loopback and late TCP VM evidence is retained.'
        $remainingPassed = Invoke-Phase13Remaining
        if (-not $remainingPassed) { $failed = $true }
    }
    elseif ($traceReady) {
        try { Run-Probe --traffic Traffic -FromStandard }
        catch { $failed = $true; Evidence "Traffic FAIL $($_.Exception.Message)" }
    }
    else { Evidence 'Traffic BLOCKED by ETW subscription preflight.' }

    $sessions = @(& logman.exe query -ets)
    $sessionQuery = $LASTEXITCODE
    $captureSessions = @($sessions | ForEach-Object {
        if ($_ -match '\bWireVanta\.Traffic\.[a-f0-9]{32}\b') { $Matches[0] }
    })
    Evidence "Windows ETW query exit=$sessionQuery; WireVanta session count=$($captureSessions.Count)"
    if ($captureSessions.Count -eq 1) {
        $providerRows = @(& logman.exe query $captureSessions[0] -ets)
        $providerQuery = $LASTEXITCODE
        $networkEnabled = [bool]($providerRows -match '7dd42a49-5329-4832-8dfd-43d979153a88|Microsoft-Windows-Kernel-Network')
        $processEnabled = [bool]($providerRows -match '22fb2cd6-0e7b-422b-a0c7-2fad1fd0e716|Microsoft-Windows-Kernel-Process')
        Evidence "Windows ETW provider query exit=$providerQuery; Kernel-Network listed=$networkEnabled; Kernel-Process listed=$processEnabled"
        if ($sessionQuery -ne 0 -or $providerQuery -ne 0 -or -not $networkEnabled -or -not $processEnabled) {
            $failed = $true
            Evidence 'Windows ETW readback FAIL both subscribed providers could not be confirmed.'
        }
        else { Evidence 'Windows ETW readback PASS' }
    }
    else {
        $failed = $true
        Evidence 'Windows ETW readback FAIL expected exactly one WireVanta traffic session.'
    }
    if ($RepeatInteractiveChecks) {
        try {
            $workProcess = Start-StandardProcess $workload "--firewall-workload ""$workLog"""
        }
        catch { $failed = $true; Evidence "Firewall workload launch FAIL $($_.Exception.Message)" }
        if ($null -ne $workProcess) {
            try { Run-Probe --candidate FirewallCandidate -FromStandard -Details @([string]$workProcess.Id) }
            catch { $failed = $true; Evidence "FirewallCandidate FAIL $($_.Exception.Message)" }
            try { Run-Probe --verify-image FirewallAdminImage -Details @([string]$workProcess.Id) }
            catch { $failed = $true; Evidence "FirewallAdminImage FAIL $($_.Exception.Message)" }
        }
        else { Evidence 'FirewallCandidate and FirewallAdminImage BLOCKED by fixture launch.' }
        try {
            $fixturePid = if ($null -ne $workProcess) { $workProcess.Id } else { 0 }
            $desktopProcess = Start-StandardProcess $desktop "--phase13-shell-report ""$trayEvidence"" $fixturePid"
            if ($desktopProcess.SessionId -ne $testSession) { throw 'The application is in a different Windows session.' }
            Evidence "Desktop launch PID=$($desktopProcess.Id); session=$($desktopProcess.SessionId); shell session matched"
            $deadline = [DateTime]::UtcNow.AddSeconds(25)
            do {
                if ($desktopProcess.HasExited) { throw "Desktop exited before interactive checks (exit=$($desktopProcess.ExitCode))." }
                if ($null -ne $workProcess -and $workProcess.HasExited) {
                    Evidence "Firewall workload exited before UI (exit=$($workProcess.ExitCode))."
                    break
                }
                if (@(Read-SharedLines $trayEvidence) -match ' FirewallUI pid=[0-9]+; listed=True; enabled=True;') {
                    break
                }
                Start-Sleep -Milliseconds 500
            }
            while ([DateTime]::UtcNow -lt $deadline)
        }
        catch { $failed = $true; Evidence "Desktop launch FAIL $($_.Exception.Message)" }
        $interactiveStart = Get-Date
        Write-Host ''
        if ($null -ne $workProcess) {
            Write-Host 'In the standard-user WireVanta window, open Firewall.'
            Write-Host "Select WvVmTraffic (PID $($workProcess.Id)) and block it. Approve the request, UAC as WireVantaAdmin, and the native confirmation."
            Write-Host 'Then disable the same WireVanta rule and repeat the confirmations.'
        }
        Write-Host 'Finally choose Restart service from the WireVanta tray icon and approve as WireVantaAdmin.'
        Write-Host 'Use only WvVmTraffic for this test. Return here when done or if the action is unavailable.'
        $trayObserved = Read-Host 'Type y if the WireVanta icon was visible in the tray or overflow, then press Enter'
        if ($trayObserved -ieq 'y') { Evidence 'Tray icon visually observed PASS' }
        else { $failed = $true; Evidence 'Tray icon visual confirmation FAIL' }
        $desktopLines = @()
        try {
            $desktopLines = @(Read-SharedLines $trayEvidence | Where-Object {
                $_ -match '^[0-9T:.+Z-]+ (DesktopStart|DesktopActivation|TrayInitialized|WebViewReady|WebViewError|FirewallBridge|FirewallUI|FirewallUIError) [A-Za-z0-9 =;:_-]+$'
            })
            $desktopLines | ForEach-Object { Evidence $_ }
        }
        catch { $failed = $true; Evidence "Desktop evidence read FAIL $($_.Exception.Message)" }
        if ($null -ne $desktopProcess -and ($desktopLines -match " TrayInitialized pid=$($desktopProcess.Id); session=$testSession; requested=True; configured=True;")) {
            Evidence 'Desktop initialization PASS'
        }
        else { $failed = $true; Evidence 'Desktop initialization FAIL no matching tray evidence for the launched process.' }
        if ($null -ne $workProcess -and ($desktopLines -match " FirewallUI pid=$($workProcess.Id); listed=True; enabled=True;")) {
            Evidence 'Firewall UI candidate PASS'
        }
        else { $failed = $true; Evidence 'Firewall UI candidate FAIL real WebView2 did not record the enabled fixture option.' }
        if ($null -ne $workProcess) {
            try {
                Run-Probe --audit FirewallUac -Details @($workload, $reader.SID.Value, $identity.User.Value)
                $rules = @(Get-NetFirewallRule -Group 'WireVanta.Managed' -ErrorAction SilentlyContinue |
                    Where-Object {
                        $_.DisplayName -match '^WireVanta\.Block\.[0-9a-f]{32}$' -and
                        $_.Direction -eq 'Outbound' -and $_.Action -eq 'Block' -and $_.Enabled -eq 'False' -and
                        (Get-NetFirewallApplicationFilter -AssociatedNetFirewallRule $_).Program -eq $workload
                    })
                if ($rules.Count -ne 1) { throw 'Independent PowerShell readback did not find the exact disabled test rule.' }
                Evidence 'Firewall PowerShell rule and immutable fixture readback PASS'
            }
            catch { $failed = $true; Evidence "FirewallUac FAIL $($_.Exception.Message)" }
        }
        else { Evidence 'FirewallUac BLOCKED by fixture launch.' }
        try {
            $restarted = Get-CimInstance Win32_Service -Filter "Name='WireVanta'"
            if ($restarted.ProcessId -le 0 -or $restarted.ProcessId -eq $state.ProcessId -or $restarted.StartName -ne $state.StartName) {
                throw 'SCM did not observe a different running LocalService process.'
            }
            $auditPrefix = "action=Restart requester=$($reader.SID.Value) approver=$($identity.User.Value) outcome=verified"
            $events = @(Get-WinEvent -FilterHashtable @{ LogName='Application'; Id=100; StartTime=$interactiveStart } -ErrorAction SilentlyContinue)
            if (-not ($events | Where-Object { $_.ProviderName -eq 'WireVanta' -and @($_.Properties.Value) -like "*$auditPrefix" })) {
                throw 'The Windows Event Log does not contain a verified restart for the designated identities.'
            }
            Run-Probe --health ReaderAfterRestart -FromStandard
            Evidence 'Tray restart, different administrator audit, and pipe reconnection PASS'
        }
        catch { $failed = $true; Evidence "Tray restart FAIL $($_.Exception.Message)" }
    }
    else { Evidence 'NOT RUN r8 interactive Firewall/UAC/tray checks. Phase13-r5 Windows evidence retained.' }
    if (-not $remaining) {
        Evidence 'BLOCKED non-loopback peer, VPN/sleep/resume, GPO matrix and 16 GB reference-load evidence are separate Phase 13 cases.'
    }
    Evidence 'DEFERRED installer, upgrade, rollback and uninstall to Phase 14.'
}
catch {
    $failed = $true
    Evidence "VM acceptance FAIL $($_.Exception.Message)"
}
finally {
    try {
        if ($null -ne $workProcess -and -not $workProcess.HasExited) {
            Set-Content -LiteralPath ($workLog + '.stop') -Value 'stop' -Encoding Ascii
            $null = $workProcess.WaitForExit(3000)
        }
        if ($null -ne $workProcess -and $workProcess.HasExited) {
            Evidence "Firewall workload exit=$($workProcess.ExitCode)"
            if ($workProcess.ExitCode -ne 0) { $failed = $true }
            if (Test-Path -LiteralPath ($workLog + '.stop') -PathType Leaf) {
                Remove-Item -LiteralPath ($workLog + '.stop') -Force
            }
        }
    }
    catch { $failed = $true; Evidence "Firewall workload stop FAIL $($_.Exception.Message)" }
    foreach ($owned in (@($desktopProcess, $workProcess) + $additionalProcesses.ToArray())) {
        try {
            if ($null -ne $owned -and -not $owned.HasExited) {
                if ($owned -eq $desktopProcess) { $null = $owned.CloseMainWindow() }
                if (-not $owned.WaitForExit(3000)) { $owned.Kill(); $null = $owned.WaitForExit(3000) }
            }
        }
        catch {
            $failed = $true
            Evidence "Owned process cleanup FAIL $($_.Exception.Message)"
        }
        finally { if ($null -ne $owned) { $owned.Dispose() } }
    }
    try {
        foreach ($rule in @(Get-NetFirewallRule -Group 'WireVanta.Managed' -ErrorAction SilentlyContinue)) {
            $filter = Get-NetFirewallApplicationFilter -AssociatedNetFirewallRule $rule
            if ($rule.DisplayName -match '^WireVanta\.Block\.([0-9a-f]{32})$' -and
                $rule.Description -eq "WireVanta outbound application block $($Matches[1])" -and $filter.Program -eq $workload) {
                Remove-NetFirewallRule -InputObject $rule
            }
        }
        if (Get-NetFirewallRule -Group 'WireVanta.Managed' -ErrorAction SilentlyContinue) {
            throw 'A managed firewall rule remains. Unrecognized rules were preserved.'
        }
        Evidence 'Owned firewall rule cleanup PASS'
    }
    catch {
        $failed = $true
        Evidence "Firewall cleanup FAIL $($_.Exception.Message)"
    }
    try {
        if ($registered) {
            $existing = Get-CimInstance Win32_Service -Filter "Name='WireVanta'"
            if ($null -ne $existing) {
                if ($existing.PathName.Trim('"') -ne $svc) { throw 'SCM image changed during the run.' }
                try { Stop-Service WireVanta -ErrorAction Stop } catch { if ((Get-Service WireVanta).Status -ne 'Stopped') { throw } }
                (Get-Service WireVanta).WaitForStatus('Stopped', [TimeSpan]::FromSeconds(20))
                Invoke-TestScm @('delete','WireVanta')
            }
            for ($step = 0; $step -lt 20 -and (Get-Service WireVanta -ErrorAction SilentlyContinue); $step++) { Start-Sleep -Milliseconds 250 }
            if (Get-Service WireVanta -ErrorAction SilentlyContinue) { throw 'WireVanta service is still registered.' }
            $sessions = & logman.exe query -ets
            if ($LASTEXITCODE -ne 0 -or ($sessions -match 'WireVanta\.Traffic\.')) { throw 'Trace session cleanup could not be verified.' }
            Evidence 'SCM and ETW session cleanup PASS'
        }
    }
    catch {
        $failed = $true
        Evidence "SCM/ETW cleanup FAIL $($_.Exception.Message)"
    }
    try {
        if ($null -ne $group) {
            $actualGroup = Get-LocalGroup -Name $groupName -ErrorAction SilentlyContinue
            if ($null -ne $actualGroup -and $actualGroup.SID -eq $group.SID) { Remove-LocalGroup -SID $group.SID }
            if (Get-LocalGroup -Name $groupName -ErrorAction SilentlyContinue) { throw 'The Readers group still exists.' }
            Evidence 'Readers group cleanup PASS'
        }
    }
    catch {
        $failed = $true
        Evidence "Readers group cleanup FAIL $($_.Exception.Message)"
    }
    try {
        if ($dataOwned) {
            $logs = Join-Path $data 'Logs'
            if (Test-Path -LiteralPath $logs -PathType Container) {
                Copy-Item -LiteralPath $logs -Destination (Join-Path $evidence 'Service-Logs') -Recurse
            }
            $eventPath = Join-Path $evidence 'Windows-Events.txt'
            foreach ($log in 'System','Application') {
                Get-WinEvent -FilterHashtable @{LogName=$log; StartTime=$runStarted} -ErrorAction SilentlyContinue |
                    Where-Object { $_.ProviderName -match 'Kernel-Power|Power-Troubleshooter|Resource-Exhaustion' -or $_.Message -match 'WireVanta|WireGuard' } |
                    ForEach-Object { "$($_.TimeCreated.ToUniversalTime().ToString('o')) $log $($_.ProviderName) $($_.Id) $($_.Message)" } |
                    Add-Content -LiteralPath $eventPath -Encoding UTF8
            }
        }
    }
    catch {
        $failed = $true
        Evidence "Service or Windows evidence collection FAIL $($_.Exception.Message)"
    }
    try {
        if (Get-Service WireVanta -ErrorAction SilentlyContinue) { throw 'Product directories were preserved because the service is still registered.' }
        if ($dataOwned) { Clear-OwnedDirectory $data $shared }
        if ($installedOwned) { Clear-OwnedDirectory $application $programs }
        Evidence 'Owned application and data directories cleanup PASS'
    }
    catch {
        $failed = $true
        Evidence "Directory cleanup FAIL $($_.Exception.Message)"
    }
    try {
        $temporaryProfile = Join-Path $clientLogs 'DesktopProfile'
        if (Test-Path -LiteralPath $temporaryProfile) {
            $profile = Get-Item -LiteralPath $temporaryProfile
            if (($profile.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $profile.Parent.FullName -ne $clientLogs) {
                throw 'Unsafe temporary desktop profile target.'
            }
            [IO.Directory]::Delete($profile.FullName, $true)
        }
        Evidence 'Temporary desktop profile cleanup PASS'
    }
    catch {
        $failed = $true
        Evidence "Temporary desktop profile cleanup FAIL $($_.Exception.Message)"
    }
}
Evidence "Evidence file $report"
if ($failed) { exit 1 }
exit 0
