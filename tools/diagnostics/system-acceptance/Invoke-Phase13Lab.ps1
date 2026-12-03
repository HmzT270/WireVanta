[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('Authorize','Collect','CollectRun','LaunchVpn','RequestApproval','InspectApproval','InspectTunnel','FeedStandard','SaveCredential','RestoreCredential','ClearCredential')][string] $Action,
    [Parameter(Mandatory)][guid] $Session,
    [guid] $RunId = $Session,
    [ValidateSet('Vpn','VpnReference','PolicyReference','AllRemaining','Reference','Dashboard','ReferenceRemaining','ResumeNormal')][string] $Workload = 'Vpn',
    [Alias('UseElevatedConsole')][switch] $StageOnly,
    [ValidateSet('WireVanta-Test','WireVanta-Peer')][string] $ApprovalGuest = 'WireVanta-Test',
    [ValidatePattern('^[A-Fa-f0-9]{64}$')][string] $EntrypointHash,
    [Alias('AfterVmReset')][switch] $AfterVmInterruption
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$root = Join-Path $env:LOCALAPPDATA "Temp\WireVanta-Phase13-$($Session.ToString('N'))"
$encrypted = Join-Path $root 'credential.dpapi'
$vault = Join-Path $env:LOCALAPPDATA 'WireVanta\Phase13\Credential'
$saved = Join-Path $vault 'credential.dpapi'
$vbox = Join-Path $env:ProgramFiles 'Oracle\VirtualBox\VBoxManage.exe'
$guests = @('WireVanta-Test','WireVanta-Peer')
$repository = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$labShare = Join-Path $env:LOCALAPPDATA "WireVanta\Phase13\vpn-$($RunId.ToString('N'))"
$shareName = "WV13-$($RunId.ToString('N'))"
$credentialDestination = "C:\Users\WireVantaUser\AppData\Local\Temp\$shareName.password"

function New-PrivateDirectory([string] $Path) {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent().User
    $acl = [Security.AccessControl.DirectorySecurity]::new()
    $acl.SetAccessRuleProtection($true, $false)
    $acl.AddAccessRule([Security.AccessControl.FileSystemAccessRule]::new(
        $identity, 'FullControl', 'ContainerInherit,ObjectInherit', 'None', 'Allow'))
    [void][IO.Directory]::CreateDirectory($Path, $acl)
}

function Assert-PrivateDirectory([string] $Path) {
    $directory = Get-Item -LiteralPath $Path
    if ($directory.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Credential directory is a reparse point.' }
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
    $acl = Get-Acl -LiteralPath $Path
    $rules = @($acl.GetAccessRules($true, $true, [Security.Principal.SecurityIdentifier]))
    if (!$acl.AreAccessRulesProtected -or $rules.Count -ne 1 -or
        $rules[0].IdentityReference.Value -ne $identity -or $rules[0].AccessControlType -ne 'Allow') {
        throw 'The credential directory must be restricted to the current host user.'
    }
}

function Request-LocalPassword {
    Add-Type -AssemblyName System.Windows.Forms
    $dialog = [Windows.Forms.Form]::new()
    $dialog.Text = 'WireVanta Lab'
    $dialog.ClientSize = [Drawing.Size]::new(425,155)
    $dialog.StartPosition = 'CenterScreen'
    $dialog.FormBorderStyle = 'FixedDialog'
    $dialog.MinimizeBox = $false
    $dialog.MaximizeBox = $false
    $dialog.TopMost = $true
    $label = [Windows.Forms.Label]::new()
    $label.Text = 'Shared test-VM password for WireVantaAdmin and WireVantaUser' + [Environment]::NewLine +
        'Local input only. The password is never sent to chat.'
    $label.SetBounds(14,14,398,42)
    $entry = [Windows.Forms.TextBox]::new()
    $entry.UseSystemPasswordChar = $true
    $entry.SetBounds(14,62,398,25)
    $confirm = [Windows.Forms.Button]::new()
    $confirm.Text = 'Continue'
    $confirm.DialogResult = 'OK'
    $confirm.SetBounds(236,105,84,27)
    $cancel = [Windows.Forms.Button]::new()
    $cancel.Text = 'Cancel'
    $cancel.DialogResult = 'Cancel'
    $cancel.SetBounds(328,105,84,27)
    $dialog.Controls.AddRange(@($label,$entry,$confirm,$cancel))
    $dialog.AcceptButton = $confirm
    $dialog.CancelButton = $cancel
    $dialog.ActiveControl = $entry
    try {
        if ($dialog.ShowDialog() -ne 'OK' -or !$entry.TextLength) { throw 'Local credential input cancelled.' }
        return (ConvertTo-SecureString -String $entry.Text -AsPlainText -Force)
    } finally {
        $entry.Clear()
        $dialog.Dispose()
    }
}

if ($Action -eq 'Authorize') {
    if (Test-Path -LiteralPath $root) { throw 'The credential session already exists.' }
    New-PrivateDirectory $root
    Assert-PrivateDirectory $root
    try {
        $secret = Request-LocalPassword
        try { Set-Content -LiteralPath $encrypted -Value ($secret | ConvertFrom-SecureString) -Encoding Ascii -NoNewline }
        finally { $secret.Dispose() }
    } catch {
        if (!(Test-Path -LiteralPath $encrypted)) { Remove-Item -LiteralPath $root }
        throw
    }
    return
}

if ($Action -eq 'RestoreCredential') {
    Assert-PrivateDirectory $vault
    if (Test-Path -LiteralPath $root) { throw 'The credential session already exists.' }
    New-PrivateDirectory $root
    Copy-Item -LiteralPath $saved -Destination $encrypted
    (Get-Item -LiteralPath $encrypted).LastWriteTimeUtc = [DateTime]::UtcNow
    return
}
Assert-PrivateDirectory $root
if ($Action -eq 'ClearCredential') {
    if (Test-Path -LiteralPath $encrypted) { Remove-Item -LiteralPath $encrypted }
    Get-ChildItem -LiteralPath $root -File | Where-Object {
        $_.Name -match '^[0-9a-f]{32}-WireVanta-(?:Test|Peer)\.sha256$'
    } | ForEach-Object { Remove-Item -LiteralPath $_.FullName }
    Remove-Item -LiteralPath $root
    return
}
if ($Action -eq 'SaveCredential') {
    if (!(Test-Path -LiteralPath $vault)) { New-PrivateDirectory $vault }
    Assert-PrivateDirectory $vault
    Copy-Item -LiteralPath $encrypted -Destination $saved -Force
    return
}
if (!(Test-Path -LiteralPath $vbox)) { throw 'Oracle VBoxManage was not found.' }
if ((Get-Item -LiteralPath $encrypted).LastWriteTimeUtc.AddHours(2) -lt [DateTime]::UtcNow) {
    Remove-Item -LiteralPath $encrypted
    throw 'The local credential session expired.'
}

function Invoke-Guest {
    param(
        [Parameter(Mandatory)][ValidateSet('WireVanta-Test','WireVanta-Peer')][string] $Guest,
        [Parameter(Mandatory)][ValidateSet('WireVantaAdmin','WireVantaUser')][string] $User,
        [Parameter(Mandatory)][string[]] $Arguments
    )
    if (!(Test-Path -LiteralPath $passwordFile -PathType Leaf)) {
        $secret = (Get-Content -LiteralPath $encrypted -Raw).Trim() | ConvertTo-SecureString
        $memory = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secret)
        try { [IO.File]::WriteAllText($passwordFile, [Runtime.InteropServices.Marshal]::PtrToStringBSTR($memory), [Text.UTF8Encoding]::new($false)) }
        finally {
            [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($memory)
            $secret.Dispose()
        }
    }
    $tail = $Arguments[1..($Arguments.Count - 1)]
    $output = & $vbox guestcontrol $Guest $Arguments[0] "--username=$User" "--passwordfile=$passwordFile" @tail 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "GuestControl $Guest/$User $($Arguments[0]) returned $LASTEXITCODE. $($output -join ' ')"
    }
    return $output
}

function Invoke-GuestPowerShell([string] $Guest,[string] $Verb,[string] $Code) {
    $encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($Code))
    Invoke-Guest $Guest 'WireVantaUser' @($Verb,'--timeout=45000','--exe=C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe','--','-NoProfile','-NonInteractive','-WindowStyle','Hidden','-EncodedCommand',$encoded)
}

$passwordFile = Join-Path $root "$([guid]::NewGuid().ToString('N')).password"
function Request-LabApproval([string] $Guest, [string] $ExpectedHash) {
    if ((Test-Path -LiteralPath (Join-Path $labShare "$Guest-authorized.txt")) -or
        (Test-Path -LiteralPath (Join-Path $labShare "$Guest-exit.txt"))) {
        throw "The staged run is no longer waiting for $Guest approval."
    }
    $entry = Join-Path $labShare "$Guest-Run.ps1"
    if (!$ExpectedHash -or (Get-FileHash -LiteralPath $entry -Algorithm SHA256).Hash -ne $ExpectedHash) {
        throw 'The staged entrypoint hash does not match the approved launcher.'
    }
    $launcher = 'C:\Users\WireVantaUser\AppData\Local\Temp\{0}-consent.ps1' -f $shareName
    $invocation = Join-Path $PSScriptRoot 'Request-Phase13Consent.ps1'
    Invoke-Guest $Guest 'WireVantaUser' @('copyto',$invocation,$launcher) | Out-Null
    $code = @'
$ErrorActionPreference='Stop'
$name='WireVanta-Phase13-Consent-RUN-NAME'
$file='LAUNCHER-PATH'
$identity=[Security.Principal.WindowsIdentity]::GetCurrent().Name
$argument='-NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -WindowStyle Hidden -File "{0}" -RunId {1} -EntrypointHash {2} -Guest GUEST-NAME' -f $file,'RUN-ID','ENTRYPOINT-DIGEST'
$taskAction=New-ScheduledTaskAction -Execute (Join-Path $PSHOME 'powershell.exe') -Argument $argument
$principal=New-ScheduledTaskPrincipal -UserId $identity -LogonType Interactive -RunLevel Limited
$settings=New-ScheduledTaskSettingsSet -ExecutionTimeLimit ([TimeSpan]::FromMinutes(5))
$registered=$false
try {
    Register-ScheduledTask -TaskName $name -Action $taskAction -Principal $principal -Settings $settings | Out-Null
    $registered=$true
    Start-ScheduledTask -TaskName $name
} catch {
    if ($registered) {
        Unregister-ScheduledTask -TaskName $name -Confirm:$false -ErrorAction SilentlyContinue
        Remove-Item -LiteralPath $file -ErrorAction SilentlyContinue
    }
    throw
}
'@
    $values = @{
        'RUN-NAME'=$RunId.ToString('N'); 'RUN-ID'=$RunId.ToString(); 'GUEST-NAME'=$Guest
        'LAUNCHER-PATH'=$launcher; 'ENTRYPOINT-DIGEST'=$ExpectedHash
    }
    foreach ($value in $values.GetEnumerator()) { $code = $code.Replace($value.Key,$value.Value) }
    Invoke-GuestPowerShell $Guest 'run' $code | Out-Null
    "$Guest interactive launcher scheduled."
}

try {
    if ($Action -eq 'LaunchVpn') {
        . (Join-Path $PSScriptRoot 'Start-Phase13LabVpn.ps1')
        Start-LabVpn
        return
    }
    if ($Action -eq 'RequestApproval') {
        Request-LabApproval $ApprovalGuest $EntrypointHash
        return
    }
    if ($Action -eq 'InspectApproval') {
        $code = @'
$ErrorActionPreference='Stop'
Add-Type -TypeDefinition @"
using System.Runtime.InteropServices;
public static class WireVantaConsoleSession {
    [DllImport("kernel32.dll")] public static extern uint WTSGetActiveConsoleSessionId();
}
"@
$console=[WireVantaConsoleSession]::WTSGetActiveConsoleSessionId()
[pscustomobject]@{
    ConsoleSession=$console
    GuestControlSession=[Diagnostics.Process]::GetCurrentProcess().SessionId
    ConsentProcessIds=@(Get-Process -Name consent -ErrorAction SilentlyContinue | Where-Object SessionId -eq $console | Select-Object -ExpandProperty Id)
} | ConvertTo-Json -Compress
'@
        Invoke-GuestPowerShell $ApprovalGuest 'run' $code
        return
    }
    if ($Action -eq 'InspectTunnel') {
        $code = @'
$ErrorActionPreference='Stop'
$tunnel='TUNNEL-NAME'
$ids=7000,7001,7009,7011,7023,7024,7031,7034,7036,7045
$events=Get-WinEvent -FilterHashtable @{
    LogName='System';ProviderName='Service Control Manager';Id=$ids;StartTime=(Get-Date).AddMinutes(-30)
} -ErrorAction SilentlyContinue
foreach($event in $events){
    $text=($event.Properties | ForEach-Object Value) -join ' '
    if($text -match [regex]::Escape($tunnel)){
        [pscustomobject]@{Id=$event.Id;Utc=$event.TimeCreated.ToUniversalTime().ToString('o');Records=$text} | ConvertTo-Json -Compress
    }
}
'@
        $code = $code.Replace('TUNNEL-NAME',"wv13-$($RunId.ToString('N').Substring(0,10))")
        Invoke-GuestPowerShell $ApprovalGuest 'run' $code
        return
    }
    if ($Action -eq 'FeedStandard') {
        if (!(Test-Path -LiteralPath (Join-Path $labShare 'WireVanta-Test-authorized.txt'))) {
            throw 'WireVanta-Test has not authorized the fixed elevated test runner.'
        }
        $part = $credentialDestination + '.part'
        try {
            Invoke-Guest 'WireVanta-Test' 'WireVantaUser' @('copyto',$passwordFile,$part) | Out-Null
            Invoke-GuestPowerShell 'WireVanta-Test' 'run' "Move-Item -ErrorAction Stop -LiteralPath '$part' -Destination '$credentialDestination'" | Out-Null
        }
        finally {
            Invoke-GuestPowerShell 'WireVanta-Test' 'run' "if (Test-Path -LiteralPath '$part') { [IO.File]::WriteAllText('$part',''); Remove-Item -LiteralPath '$part' }" | Out-Null
        }
        return
    }
    if ($Action -eq 'CollectRun') {
        $hasExit = Test-Path -LiteralPath (Join-Path $labShare 'WireVanta-Test-exit.txt') -PathType Leaf
        if (!$hasExit) {
            $vmLog = Join-Path $labShare 'Host-hypervisor.txt'
            if (!$AfterVmInterruption -or !(Test-Path -LiteralPath $vmLog -PathType Leaf) -or
                !(Select-String -LiteralPath $vmLog -Pattern "Changing the VM state from '(?:RUNNING|SUSPENDED)' to '(?:RESETTING|POWERING_OFF)'" -Quiet)) {
                throw 'A final guest exit or a recorded VM reset or power-off is required to collect the run.'
            }
        }
        $summaries = Get-ChildItem -LiteralPath $labShare -File | Where-Object {
            $_.Name -in 'WireVanta-Test-result.txt','WireVanta-Test-policy.txt','WireVanta-Test-preflight.txt','WireVanta-Test-reference.txt'
        }
        $evidenceLabel = if ($hasExit) { 'file' } else { '(?:path|file)' }
        $paths = @($summaries | Select-String -Pattern "Evidence $evidenceLabel (C:\\ProgramData\\WireVanta-Phase13-[0-9a-f]{32})\\Run\.txt" |
            ForEach-Object { $_.Matches[0].Groups[1].Value } | Sort-Object -Unique)
        if (!$paths.Count) { throw 'No guest evidence directories were recorded by the test runner.' }
        $collection = Join-Path $labShare "Evidence-$([guid]::NewGuid().ToString('N'))"
        New-PrivateDirectory $collection
        foreach ($guestPath in $paths) {
            $copied = Join-Path $collection ([IO.Path]::GetFileName($guestPath))
            New-PrivateDirectory $copied
            if ($hasExit) {
                Invoke-Guest 'WireVanta-Test' 'WireVantaUser' @('copyfrom','--recursive',$guestPath,$copied) | Out-Null
                $hashEvidence = @'
$ErrorActionPreference = 'Stop'
$root = 'EVIDENCE-PATH'
Get-ChildItem -LiteralPath $root -Recurse -File | ForEach-Object {
    "$((Get-FileHash -LiteralPath $_.FullName).Hash)  $($_.FullName.Substring($root.Length + 1))"
}
'@
                $sourceHashes = @(Invoke-GuestPowerShell 'WireVanta-Test' 'run' ($hashEvidence.Replace('EVIDENCE-PATH',$guestPath)) |
                    Where-Object { $_.Trim() })
                $copiedHashes = @(Get-ChildItem -LiteralPath $copied -Recurse -File | ForEach-Object {
                    "$((Get-FileHash -LiteralPath $_.FullName).Hash)  $($_.FullName.Substring($copied.Length + 1))"
                })
                if (!$sourceHashes.Count -or (Compare-Object $sourceHashes $copiedHashes -CaseSensitive)) {
                    throw "Guest and copied evidence hashes differ for $guestPath."
                }
            } else {
                $listEvidence = @'
$root = 'EVIDENCE-PATH'
Get-ChildItem -LiteralPath $root -File | Where-Object Extension -in '.txt','.csv' | ForEach-Object Name
foreach ($subdirectory in 'Client','Service-Logs') {
    $folder = Join-Path $root $subdirectory
    if (Test-Path -LiteralPath $folder -PathType Container) {
        Get-ChildItem -LiteralPath $folder -File | Where-Object Extension -in '.txt','.log' | ForEach-Object { "$subdirectory\$($_.Name)" }
    }
}
'@
                # An interrupted run can leave a transient WebView2 profile with long paths.
                $names = @(Invoke-GuestPowerShell 'WireVanta-Test' 'run' ($listEvidence.Replace('EVIDENCE-PATH',$guestPath)))
                foreach ($name in $names) {
                    if (!$name.Trim()) { continue }
                    if ($name -cnotmatch '^(?:(?:Client|Service-Logs)\\)?[A-Za-z0-9._-]+\.(?:txt|csv|log)$') {
                        throw 'Unexpected interrupted evidence filename.'
                    }
                    $localFile = Join-Path $copied $name
                    [void][IO.Directory]::CreateDirectory((Split-Path -Parent $localFile))
                    Invoke-Guest 'WireVanta-Test' 'WireVantaUser' @('copyfrom',(Join-Path $guestPath $name),$localFile) | Out-Null
                    if (!(Test-Path -LiteralPath $localFile -PathType Leaf)) { throw "Missing copied evidence $name." }
                }
            }
            if (@(Get-ChildItem -LiteralPath $copied -Recurse -File -Filter 'Run.txt').Count -ne 1) {
                throw 'The isolated guest report copy did not contain exactly one Run.txt.'
            }
        }
        $coordination = Join-Path $collection 'Coordination'
        New-Item -ItemType Directory -Path $coordination | Out-Null
        Get-ChildItem -LiteralPath $labShare -File | Where-Object {
            $_.Name -match '^(Host-(watch\.txt|disk\.csv|disk-blocked\.txt|hypervisor\.txt|recovery\.txt)|Peer-[12](-Error)?\.txt|WireVanta-(Test|Peer)-((policy|preflight|reference|vpn)-)?(result|scm|exit|error|cleanup)\.txt)$'
        } | Copy-Item -Destination $coordination
        $digests = Get-ChildItem -LiteralPath $collection -Recurse -File | ForEach-Object {
            "$((Get-FileHash -LiteralPath $_.FullName).Hash)  $($_.FullName.Substring($collection.Length + 1))"
        }
        $evidenceManifest = Join-Path $collection 'EVIDENCE-SHA256.txt'
        $digests | Set-Content -LiteralPath $evidenceManifest -Encoding Ascii
        foreach ($entry in Get-Content -LiteralPath $evidenceManifest) {
            if ($entry -cnotmatch '^([A-F0-9]{64})  (.+)$' -or
                (Get-FileHash -LiteralPath (Join-Path $collection $Matches[2])).Hash -ne $Matches[1]) {
                throw 'The collected evidence manifest failed readback.'
            }
        }
        if ($hasExit) {
            foreach ($guest in $guests) {
                if (Test-Path -LiteralPath (Join-Path $labShare "$guest-Run.ps1") -PathType Leaf) {
                    & $vbox sharedfolder remove $guest "--name=$shareName" --transient | Out-Null
                }
            }
        }
        "Collected $($paths.Count) evidence directorie(s)."
        return
    }
    $evidence = Join-Path $env:LOCALAPPDATA "WireVanta\Phase13\evidence-$([guid]::NewGuid().ToString('N'))"
    New-PrivateDirectory $evidence
    "Evidence directory $evidence"
    $facts = @'
$ErrorActionPreference = 'Stop'
$id = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = [Security.Principal.WindowsPrincipal]::new($id)
$os = Get-CimInstance Win32_OperatingSystem
$computer = Get-CimInstance Win32_ComputerSystem
$disk = Get-CimInstance Win32_LogicalDisk -Filter "DeviceID='$env:SystemDrive'"
[pscustomobject]@{
    Utc = [DateTime]::UtcNow.ToString('o')
    Identity = $id.Name
    AdministratorEnabled = $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    Session = (Get-Process -Id $PID).SessionId
    Build = "$($os.BuildNumber).$((Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion').UBR)"
    Architecture = $os.OSArchitecture
    PhysicalBytes = $computer.TotalPhysicalMemory
    LogicalCpu = $computer.NumberOfLogicalProcessors
    SystemDriveFreeBytes = $disk.FreeSpace
    Media = @(Get-PhysicalDisk | Select-Object FriendlyName, MediaType, HealthStatus)
    Explorers = @(Get-Process explorer -ErrorAction SilentlyContinue | Select-Object Id, SessionId)
    Sleep = @(powercfg.exe /a)
} | ConvertTo-Json -Depth 5 -Compress
'@
    $encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($facts))
    foreach ($guest in $guests) {
        foreach ($user in 'WireVantaAdmin','WireVantaUser') {
            $raw = Invoke-Guest $guest $user @('run','--timeout=45000','--exe=C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe','--','-NoProfile','-NonInteractive','-EncodedCommand',$encoded)
            $raw | Set-Content -LiteralPath (Join-Path $evidence "$guest-$user.json") -Encoding UTF8
            "GuestControl $guest / $user authenticated"
        }
    }
    $runs = [ordered]@{
        'IPv4' = '66ed98523cdc429088e1082f7f28bc9f'
        'IPv6' = '784053c0e0c341349b9b091ba1ef7e08'
        'IPv4-initial-failure' = '4a6af2d00c8c48b2a70949b8b2baf0bb'
        'Authentication-failure' = 'a86294f3f01f4f30a21423a9b9394734'
        'Manifest-Policy-Allowed' = 'bb37268e94e1478c8204614111e28be1'
        'r8-traffic' = '6904e1dc58f24db2a35adc413dc8394d'
    }
    $failures = 0
    foreach ($entry in $runs.GetEnumerator()) {
        $source = "C:\ProgramData\WireVanta-Phase13-$($entry.Value)\Run.txt"
        $target = Join-Path $evidence "$($entry.Key)-Run.txt"
        try {
            Invoke-Guest 'WireVanta-Test' 'WireVantaUser' @('copyfrom',$source,$target) | Out-Null
            $hash = (Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash
            Add-Content -LiteralPath (Join-Path $evidence 'SHA256SUMS.txt') -Encoding Ascii -Value "$hash  $([IO.Path]::GetFileName($target))"
            "$($entry.Key) evidence copied and hashed"
        } catch {
            $failures++
            Write-Warning "Evidence $($entry.Key) could not be collected. $($_.Exception.Message)"
        }
    }
    if ($failures) { throw "$failures known evidence files could not be copied." }
} finally {
    if (Test-Path -LiteralPath $passwordFile) {
        [IO.File]::WriteAllText($passwordFile, '')
        Remove-Item -LiteralPath $passwordFile
    }
}
