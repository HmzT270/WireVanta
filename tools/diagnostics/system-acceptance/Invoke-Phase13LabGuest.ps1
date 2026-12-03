[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('WireVanta-Test','WireVanta-Peer')][string] $Guest,
    [Parameter(Mandatory)][guid] $RunId,
    [Parameter(Mandatory)][string] $CredentialFile,
    [ValidateSet('Vpn','VpnReference','PolicyReference','AllRemaining','Reference','Dashboard','ReferenceRemaining','ResumeNormal')][string] $Workload = 'Vpn',
    [ValidateRange(0,1048576)][int] $AssignedMemoryMiB
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$isTest = $Guest -eq 'WireVanta-Test'
$run = $RunId.ToString('N')
$channel = "\\VBOXSVR\WV13-$run"
$work = $PSScriptRoot
$vpnScript = Join-Path $work 'Invoke-Phase13WireGuard.ps1'
$msi = Join-Path $work 'wireguard-amd64-1.1.1.msi'
$rootLetter = (Get-Volume -FileSystemLabel 'WV_PHASE13_R8').DriveLetter
$iso = "$($rootLetter):\"
$prepared = $false
$result = 1
$startedAt = Get-Date

function Set-LabSignal([string] $Name, [string] $Value = 'ready') {
    $path = Join-Path $channel "$Name.txt"
    [IO.File]::WriteAllText($path,$Value,[Text.Encoding]::ASCII)
}

function Wait-LabSignal([string] $Name, [int] $Seconds = 120) {
    $path = Join-Path $channel "$Name.txt"
    $clock = [Diagnostics.Stopwatch]::StartNew()
    do {
        if (Test-Path -LiteralPath $path) {
            $value = Get-Content -LiteralPath $path -Raw
            if ($value) { return $value.Trim() }
        }
        Start-Sleep -Seconds 1
    } while ($clock.Elapsed.TotalSeconds -lt $Seconds)
    throw "Timed out waiting for $Name."
}

function Invoke-LabWireGuard([string] $Action, [string] $Key = '') {
    $parameters = @{ Guest=$Guest; RunId=$RunId; Action=$Action; Msi=$msi }
    if ($Key) { $parameters.PeerKey = $Key }
    & $vpnScript @parameters
}

function Invoke-LabVpnAcceptance([string] $LabDirectory) {
    if ($LabDirectory -ne $channel) { throw 'Unexpected VPN coordination location.' }
    Run-Probe --health BeforeVpn -FromStandard
    $originalService = [int](Get-CimInstance Win32_Service -Filter "Name='WireVanta'").ProcessId
    for ($round = 1; $round -le 2; $round++) {
        Set-LabSignal "connect-$round"
        Invoke-LabWireGuard Connect $peerKey | ForEach-Object { Evidence $_ }
        Wait-LabSignal "listener-$round" | Out-Null
        Run-Probe --external-traffic "VpnTraffic-$round" -FromStandard -Details @('10.77.0.2','-','47170')
        if ((Wait-LabSignal "peer-verified-$round") -ne 'PASS') { throw 'Independent peer did not verify transfer and handshake.' }
        Invoke-LabWireGuard Readback | ForEach-Object { Evidence $_ }
        Run-Probe --health "VpnPipeConnected-$round" -FromStandard
        Invoke-LabWireGuard Disconnect | ForEach-Object { Evidence $_ }
        Set-LabSignal "disconnect-$round"
        if ((Wait-LabSignal "peer-disconnected-$round") -ne 'PASS') { throw 'Peer tunnel teardown was not verified.' }
        Run-Probe --health "VpnPipeDisconnected-$round" -FromStandard
        if ([int](Get-CimInstance Win32_Service -Filter "Name='WireVanta'").ProcessId -ne $originalService) {
            throw 'The production service did not retain its process identity across the VPN transition.'
        }
    }
    Evidence 'VPN PASS Two real connection cycles, independent TCP/UDP, handshake, Windows route, ETW and IPC.'
    return $true
}

function Invoke-PolicyReference([PSCredential] $Standard) {
    if (!$isTest -or (Get-NetAdapter -Name 'wv13-*' -ErrorAction SilentlyContinue)) {
        throw 'Policy/reference requires WireVanta-Test and a restored VPN baseline.'
    }
    $policyResult = 0
    if ($Workload -in 'PolicyReference','AllRemaining') {
        try {
            & (Join-Path $work 'Invoke-Phase13RestrictedPolicy.ps1') -StandardCredential $Standard -PayloadRoot $iso *>&1 |
                Tee-Object -FilePath (Join-Path $channel 'WireVanta-Test-policy.txt') | Out-Host
        } catch {
            $policyResult = 1
            Set-LabSignal 'WireVanta-Test-policy-error' $_.Exception.Message
        }
        Set-LabSignal 'WireVanta-Test-policy-exit' ([string]$policyResult)
    }
    $fw = New-Object -ComObject HNetCfg.FwPolicy2
    try { $baseline = [int]$fw.LocalPolicyModifyState }
    finally { [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($fw) }
    if ($baseline -ne 0 -or (Get-NetAdapter -Name 'wv13-*' -ErrorAction SilentlyContinue)) {
        throw 'Reference requires the restored firewall and VPN baseline.'
    }
    $runner = Join-Path $work 'Run-Phase13Vm.ps1'
    $settings = @{
        ConfirmVm=$Guest; StandardUser='WireVantaUser'; StandardCredential=$Standard; R8PayloadRoot=$iso
        Reference=$true; AssignedMemoryMiB=$AssignedMemoryMiB; HostDiskMarker=(Join-Path $channel 'Host-disk-blocked.txt')
    }
    if ($Workload -notin 'Reference','Dashboard','ResumeNormal') {
        $preflightCase = if ($Workload -eq 'ReferenceRemaining') { 'SamplingPreflight' } else { 'Preflight' }
        & $runner @settings -FollowUpCase $preflightCase *>&1 |
            Tee-Object -FilePath (Join-Path $channel 'WireVanta-Test-preflight.txt') | Out-Host
        $preflightResult = $LASTEXITCODE
        Set-LabSignal 'WireVanta-Test-preflight-exit' ([string]$preflightResult)
        if ($preflightResult -ne 0) {
            Set-LabSignal 'WireVanta-Test-reference-error' "Reference BLOCKED: $preflightCase did not pass."
            return 1
        }
    }
    $case = switch ($Workload) {
        'Dashboard' { 'Dashboard' }
        { $_ -in 'ReferenceRemaining','ResumeNormal' } { 'ReferenceRemaining' }
        default { 'Reference' }
    }
    & $runner @settings -FollowUpCase $case *>&1 |
        Tee-Object -FilePath (Join-Path $channel 'WireVanta-Test-reference.txt') | Out-Host
    $referenceResult = $LASTEXITCODE
    Set-LabSignal 'WireVanta-Test-reference-exit' ([string]$referenceResult)
    if ($policyResult -eq 0 -and $referenceResult -eq 0) { return 0 }
    return 1
}

$credential = $null
$secret = $null
try {
    if (!(Test-Path -LiteralPath $channel -PathType Container)) { throw 'The private host coordination share is unavailable.' }
    Set-LabSignal "$Guest-authorized" ([DateTime]::UtcNow.ToString('o'))
    if ($isTest) {
        try {
            $delivery = [Diagnostics.Stopwatch]::StartNew()
            while (!(Test-Path -LiteralPath $CredentialFile -PathType Leaf)) {
                if ($delivery.Elapsed.TotalSeconds -gt 120) { throw 'The local standard guest credential was not delivered.' }
                Start-Sleep -Milliseconds 500
            }
            $secret = ConvertTo-SecureString -String ([IO.File]::ReadAllText($CredentialFile)) -AsPlainText -Force
            $credential = [PSCredential]::new("$env:COMPUTERNAME\WireVantaUser",$secret)
        } finally {
            if (Test-Path -LiteralPath $CredentialFile) {
                [IO.File]::WriteAllText($CredentialFile,'')
                Remove-Item -LiteralPath $CredentialFile
            }
        }
    }
    if ($Workload -in 'PolicyReference','Reference','Dashboard','ReferenceRemaining','ResumeNormal') {
        $result = Invoke-PolicyReference $credential
        exit $result
    }
    $partner = if ($isTest) { 'WireVanta-Peer' } else { 'WireVanta-Test' }
    if (!$isTest) { $peerKey = Wait-LabSignal "$partner-public-key" 14700 }
    Invoke-LabWireGuard Preflight | Out-Null
    $prepared = $true
    $key = [string](Invoke-LabWireGuard Prepare)
    if ($key -cnotmatch '^VPN publicKey=([A-Za-z0-9+/]{43}=)$') { throw 'Guest did not publish exactly one local public key.' }
    Set-LabSignal "$Guest-public-key" $Matches[1]
    if ($isTest) { $peerKey = Wait-LabSignal "$partner-public-key" 300 }
    if ($peerKey -cnotmatch '^[A-Za-z0-9+/]{43}=$') { throw 'Invalid WireGuard peer key.' }
    if ($isTest) {
        & (Join-Path $work 'Run-Phase13Vm.ps1') -ConfirmVm $Guest -StandardUser WireVantaUser -StandardCredential $credential -R8PayloadRoot $iso -LabVpnDirectory $channel *>&1 |
            Tee-Object -FilePath (Join-Path $channel 'WireVanta-Test-result.txt')
        $result = $LASTEXITCODE
    } else {
        for ($round = 1; $round -le 2; $round++) {
            Wait-LabSignal "connect-$round" 300 | Out-Null
            Invoke-LabWireGuard Connect $peerKey
            # The test reverses a completed two-direction transfer, so start readiness
            # from an actual listener line rather than a process start notification.
            $output = Join-Path $channel "Peer-$round.txt"
            $script = Join-Path $work 'Start-Phase13Peer.ps1'
            $shell = Join-Path $PSHOME 'powershell.exe'
            $args = '-NoProfile -ExecutionPolicy RemoteSigned -File "{0}" -R8PayloadRoot {1} -BindAddress 10.77.0.2 -WireVantaTestAddress 10.77.0.1' -f $script,$iso
            $stderr = Join-Path $channel "Peer-$round-Error.txt"
            $start = [Diagnostics.ProcessStartInfo]::new($shell,$args)
            $start.UseShellExecute = $false
            $start.CreateNoWindow = $true
            $start.RedirectStandardOutput = $true
            $start.RedirectStandardError = $true
            $listener = [Diagnostics.Process]::Start($start)
            try {
                $errors = $listener.StandardError.ReadToEndAsync()
                $ready = $listener.StandardOutput.ReadLineAsync()
                if (!$ready.Wait(35000)) { throw 'Peer listener timed out before readiness.' }
                $readiness = $ready.GetAwaiter().GetResult()
                if ($readiness -notmatch '^Peer ready;') { throw "Peer listener did not become ready. $readiness" }
                Set-Content -LiteralPath $output -Value $readiness -Encoding UTF8
                $remainingOutput = $listener.StandardOutput.ReadToEndAsync()
                Set-LabSignal "listener-$round"
                if (!$listener.WaitForExit(110000)) { throw 'Peer timed out waiting for TCP and UDP completion.' }
                Add-Content -LiteralPath $output -Value $remainingOutput.GetAwaiter().GetResult() -Encoding UTF8
                Set-Content -LiteralPath $stderr -Value $errors.GetAwaiter().GetResult() -Encoding UTF8
                $code = $listener.ExitCode
                if ($null -eq $code -or $code -ne 0) { throw "Peer listener returned an unexpected exit status ($code)." }
                Invoke-LabWireGuard Readback | Add-Content -LiteralPath $output
                Set-LabSignal "peer-verified-$round" 'PASS'
            } finally {
                if (!$listener.HasExited) {
                    # Stop the runner and its own fixture child, never an unrelated listener.
                    & taskkill.exe /PID $listener.Id /T /F | Out-Null
                }
                $listener.Dispose()
            }
            Wait-LabSignal "disconnect-$round" | Out-Null
            Invoke-LabWireGuard Disconnect
            Set-LabSignal "peer-disconnected-$round" 'PASS'
        }
        $result = 0
    }
} catch {
    Set-LabSignal "$Guest-error" $_.Exception.Message
    throw
} finally {
    if ($isTest -and (Test-Path -LiteralPath $CredentialFile)) {
        [IO.File]::WriteAllText($CredentialFile,'')
        Remove-Item -LiteralPath $CredentialFile
    }
    if ($prepared) {
        $vpnEvents = @(Get-WinEvent -FilterHashtable @{
            LogName='System'; ProviderName='Service Control Manager'; Id=7023,7031,7034,7036,7045; StartTime=$startedAt
        } -ErrorAction SilentlyContinue | Where-Object { $_.Message -match [regex]::Escape("wv13-$($run.Substring(0,10))") })
        if ($vpnEvents.Count) {
            $vpnEvents | ForEach-Object { "$($_.TimeCreated.ToUniversalTime().ToString('o')) SCM $($_.Id) $($_.Message)" } |
                Set-Content -LiteralPath (Join-Path $channel "$Guest-vpn-scm.txt") -Encoding UTF8
        }
        try {
            Invoke-LabWireGuard Cleanup | ForEach-Object { Set-LabSignal "$Guest-cleanup" $_ }
        } catch {
            Set-LabSignal "$Guest-cleanup" "FAIL $($_.Exception.Message)"
            $result = 1
        }
    }
    if ($Workload -in 'VpnReference','AllRemaining' -and $isTest -and $credential) {
        try {
            Set-LabSignal 'WireVanta-Test-vpn-exit' ([string]$result)
            if (Test-Path -LiteralPath (Join-Path $channel 'WireVanta-Peer-public-key.txt')) {
                if ((Wait-LabSignal 'WireVanta-Peer-exit' 360) -ne '0') { throw 'VPN peer acceptance or cleanup failed.' }
            }
            if ($result -ne 0) { throw 'Reference blocked by incomplete VPN acceptance.' }
            if ((Invoke-PolicyReference $credential) -ne 0) { $result = 1 }
        } catch {
            Set-LabSignal 'WireVanta-Test-reference-error' $_.Exception.Message
            $result = 1
        }
    }
    if ($null -ne $secret) { $secret.Dispose() }
    Set-LabSignal "$Guest-exit" ([string]$result)
}
exit $result
