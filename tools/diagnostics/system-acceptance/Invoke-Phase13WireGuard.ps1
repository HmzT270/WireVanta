[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('WireVanta-Test','WireVanta-Peer')][string] $Guest,
    [Parameter(Mandatory)][guid] $RunId,
    [Parameter(Mandatory)][ValidateSet('Preflight','Prepare','Connect','Disconnect','Readback','Cleanup')][string] $Action,
    [string] $Msi,
    [ValidatePattern('^[A-Za-z0-9+/]{43}=$', Options = 'CultureInvariant')][string] $PeerKey
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = [Security.Principal.WindowsPrincipal]::new($identity)
if ($identity.Name.Split('\')[-1] -ne 'WireVantaAdmin' -or
    !$principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator) -or
    (Get-CimInstance Win32_ComputerSystem).Model -notmatch 'VirtualBox') {
    throw 'This action requires the authorized VirtualBox guest and elevated WireVantaAdmin.'
}
$test = $Guest -eq 'WireVanta-Test'
$local = if ($test) { '10' } else { '20' }
$other = if ($test) { '20' } else { '10' }
$underlay = "192.168.77.$local"
$remote = "192.168.77.$other"
$address = if ($test) { '10.77.0.1' } else { '10.77.0.2' }
$remoteAddress = if ($test) { '10.77.0.2' } else { '10.77.0.1' }
$lab = @(Get-NetIPAddress -AddressFamily IPv4 -IPAddress $underlay -ErrorAction SilentlyContinue)
if ($lab.Count -ne 1 -or $lab[0].PrefixLength -ne 24 -or
    (Get-NetRoute -InterfaceIndex $lab[0].InterfaceIndex -DestinationPrefix '0.0.0.0/0' -ErrorAction SilentlyContinue)) {
    throw 'The isolated WireVanta-Lab interface is missing.'
}
$run = $RunId.ToString('N')
$tunnel = "wv13-$($run.Substring(0,10))"
$service = 'WireGuardTunnel$' + $tunnel
$root = Join-Path $env:ProgramData "WireVantaPhase13Lab-$run"
$conf = Join-Path $root "$tunnel.conf"
$keyFile = Join-Path $root 'private.key'
$stateFile = Join-Path $root 'state.json'
$wg = Join-Path $env:ProgramFiles 'WireGuard\wg.exe'
$wireguard = Join-Path $env:ProgramFiles 'WireGuard\wireguard.exe'
$transportRule = "WV-P13-$run-WireGuard"
$tcpRule = "WV-P13-$run-TCP"
$udpRule = "WV-P13-$run-UDP"

function Confirm-Installer {
    $expected = '7BFED60AD61B785C914B38B61555A975488E1D3EC472DBFB2FCDF498FCA75242'
    if (!$Msi -or (Get-FileHash -LiteralPath $Msi -Algorithm SHA256).Hash -ne $expected) {
        throw 'Expected the verified WireGuard x64 MSI.'
    }
}

function Invoke-CheckedProcess([string] $Executable, [string] $Arguments) {
    $process = Start-Process -FilePath $Executable -ArgumentList $Arguments -PassThru -WindowStyle Hidden
    try {
        if (!$process.WaitForExit(120000)) { throw 'WireGuard command timed out.' }
        if ($process.ExitCode -ne 0) { throw "WireGuard command exit=$($process.ExitCode)." }
    } finally { $process.Dispose() }
}

function Remove-Secret([string] $Path) {
    if (Test-Path -LiteralPath $Path) {
        [IO.File]::WriteAllText($Path,'')
        Remove-Item -LiteralPath $Path
    }
}

function Stop-OwnedTunnel([switch] $Remove) {
    $native = Get-Service -Name $service -ErrorAction SilentlyContinue
    if ($native) {
        try {
            if ($native.Status -ne 'Stopped') {
                if ($native.Status -ne 'StopPending') { $native.Stop() }
                $native.WaitForStatus('Stopped',[TimeSpan]::FromSeconds(30))
            }
        } finally { $native.Dispose() }
        if ($Remove) { Invoke-CheckedProcess $wireguard "/uninstalltunnelservice $tunnel" }
    }
    Get-NetFirewallRule -Name $tcpRule,$udpRule -ErrorAction SilentlyContinue | Remove-NetFirewallRule
    $deadline = [Diagnostics.Stopwatch]::StartNew()
    do {
        $ip = Get-NetIPAddress -IPAddress $address -ErrorAction SilentlyContinue
        $adapter = Get-NetAdapter -Name $tunnel -ErrorAction SilentlyContinue | Where-Object Status -eq 'Up'
        $registered = $Remove -and (Get-Service -Name $service -ErrorAction SilentlyContinue)
        if (!$ip -and !$adapter -and !$registered) {
            if ($Remove) { Remove-Secret $conf }
            return
        }
        Start-Sleep -Milliseconds 500
    } while ($deadline.Elapsed.TotalSeconds -lt 30)
    throw 'The tunnel service, active adapter, or VPN address did not clear.'
}

if ($Action -in 'Connect','Disconnect','Readback','Cleanup') {
    if ((Get-Item -LiteralPath $root).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Unsafe WireGuard workspace.' }
    $state = Get-Content -LiteralPath $stateFile -Raw | ConvertFrom-Json
    if ($state.Run -ne $run -or $state.Guest -ne $Guest) { throw 'The WireGuard workspace belongs to another run.' }
}

switch ($Action) {
    'Preflight' {
        if ((Test-Path -LiteralPath $root) -or
            (Get-NetRoute -DestinationPrefix '10.77.0.0/24','10.77.0.1/32','10.77.0.2/32' -ErrorAction SilentlyContinue) -or
            (Get-NetUDPEndpoint -LocalPort 51820 -ErrorAction SilentlyContinue) -or
            (Get-NetFirewallRule -Name $transportRule,$tcpRule,$udpRule -ErrorAction SilentlyContinue)) {
            throw 'The assigned VPN workspace, route, port, or rules are already in use.'
        }
        "VPN preflight guest=$Guest; labInterface=$($lab[0].InterfaceIndex); existingWireGuard=$(Test-Path -LiteralPath $wg)"
    }
    'Prepare' {
        & $PSCommandPath -Guest $Guest -RunId $RunId -Action Preflight | Out-Null
        $install = !(Test-Path -LiteralPath $wg)
        if ($install) {
            Confirm-Installer
            $signature = Get-AuthenticodeSignature -LiteralPath $Msi
            if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.GetNameInfo('SimpleName',$false) -ne 'WireGuard LLC') {
                throw 'Guest WireGuard MSI signature verification failed.'
            }
        }
        $acl = [Security.AccessControl.DirectorySecurity]::new()
        $acl.SetAccessRuleProtection($true,$false)
        foreach ($sid in 'S-1-5-18','S-1-5-32-544') {
            $acl.AddAccessRule([Security.AccessControl.FileSystemAccessRule]::new(
                [Security.Principal.SecurityIdentifier]::new($sid), 'FullControl', 'ContainerInherit,ObjectInherit', 'None','Allow'))
        }
        [void][IO.Directory]::CreateDirectory($root,$acl)
        @{ Run=$run; Guest=$Guest; InstalledByRun=$install } | ConvertTo-Json | Set-Content -LiteralPath $stateFile
        if ($install) {
            $log = Join-Path $root 'WireGuard-Install.log'
            Invoke-CheckedProcess msiexec.exe ('/i "{0}" /qn /norestart DO_NOT_LAUNCH=1 /l*v "{1}"' -f $Msi,$log)
        }
        $private = [string](& $wg genkey)
        if ($LASTEXITCODE -ne 0 -or $private -cnotmatch '^[A-Za-z0-9+/]{43}=$') { throw 'WireGuard key generation failed.' }
        [IO.File]::WriteAllText($keyFile,$private,[Text.Encoding]::ASCII)
        $public = [string]($private | & $wg pubkey)
        if ($LASTEXITCODE -ne 0 -or $public -cnotmatch '^[A-Za-z0-9+/]{43}=$') { throw 'WireGuard public key generation failed.' }
        $filter = @{ InterfaceAlias=$lab[0].InterfaceAlias; LocalAddress=$underlay; RemoteAddress=$remote; Protocol='UDP'; LocalPort=51820 }
        New-NetFirewallRule -Name $transportRule -DisplayName $transportRule -Direction Inbound -Action Allow -Profile Any @filter | Out-Null
        "VPN publicKey=$public"
    }
    'Connect' {
        if (!$PeerKey) { throw 'A prepared peer is required.' }
        $native = Get-Service -Name $service -ErrorAction SilentlyContinue
        if ($native) {
            try {
                if ($native.Status -ne 'Stopped' -or
                    !(Select-String -LiteralPath $conf -Pattern "^PublicKey = $([regex]::Escape($PeerKey))$" -CaseSensitive -Quiet)) {
                    throw 'Reconnect requires the same stopped tunnel and peer.'
                }
                $native.Start()
            } finally { $native.Dispose() }
        } else {
            $private = [IO.File]::ReadAllText($keyFile)
            $configuration = @(
                '[Interface]', "PrivateKey = $private", "Address = $address/32", 'ListenPort = 51820',
                '', '[Peer]', "PublicKey = $PeerKey", "AllowedIPs = $remoteAddress/32", "Endpoint = $($remote):51820"
            )
            [IO.File]::WriteAllLines($conf,$configuration,[Text.Encoding]::ASCII)
            Invoke-CheckedProcess $wireguard ('/installtunnelservice "{0}"' -f $conf)
        }
        $native = Get-Service -Name $service
        try { $native.WaitForStatus('Running',[TimeSpan]::FromSeconds(30)) }
        catch {
            $status = Get-CimInstance Win32_Service -Filter "Name='$service'" -ErrorAction SilentlyContinue
            if (!$status) { throw 'The tunnel service disappeared before reaching Running.' }
            throw "Tunnel did not reach Running. State=$($status.State); exit=$($status.ExitCode); serviceExit=$($status.ServiceSpecificExitCode)."
        } finally { $native.Dispose() }
        $vpn = Get-NetIPAddress -IPAddress $address
        if ($vpn.InterfaceIndex -eq $lab[0].InterfaceIndex) { throw 'The VPN address is present on the physical lab interface.' }
        if (!$test) {
            $filter = @{ InterfaceAlias=$vpn.InterfaceAlias; LocalAddress=$address; RemoteAddress=$remoteAddress; LocalPort=47170 }
            New-NetFirewallRule -Name $tcpRule -DisplayName $tcpRule -Direction Inbound -Action Allow -Profile Any -Protocol TCP @filter | Out-Null
            New-NetFirewallRule -Name $udpRule -DisplayName $udpRule -Direction Inbound -Action Allow -Profile Any -Protocol UDP @filter | Out-Null
        }
        "VPN connected; interface=$($vpn.InterfaceIndex); guest=$Guest"
    }
    'Readback' {
        $vpn = Get-NetIPAddress -IPAddress $address
        $route = @(Find-NetRoute -RemoteIPAddress $remoteAddress | Where-Object { $_.PSObject.Properties['DestinationPrefix'] })
        if ($route.Count -ne 1 -or $route[0].InterfaceIndex -ne $vpn.InterfaceIndex -or
            $vpn.InterfaceIndex -eq $lab[0].InterfaceIndex -or $route[0].DestinationPrefix -ne "$remoteAddress/32") {
            throw 'The effective route does not select the intended WireGuard host route.'
        }
        $handshakes = @(& $wg show $tunnel latest-handshakes)
        if ($LASTEXITCODE -ne 0 -or $handshakes.Count -ne 1 -or $handshakes[0] -notmatch '\s(\d+)$') {
            throw 'WireGuard did not report an expected peer handshake.'
        }
        $age = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds() - [long]$Matches[1]
        if ($age -lt 0 -or $age -gt 120) { throw 'No fresh WireGuard peer handshake was observed.' }
        "VPN route and handshake verified; interface=$($vpn.InterfaceIndex); handshakeAgeSeconds=$age"
    }
    'Disconnect' {
        Stop-OwnedTunnel
        "VPN disconnected; guest=$Guest"
    }
    'Cleanup' {
        Stop-OwnedTunnel -Remove
        Get-NetFirewallRule -Name $transportRule -ErrorAction SilentlyContinue | Remove-NetFirewallRule
        if (Get-NetFirewallRule -Name $transportRule,$tcpRule,$udpRule -ErrorAction SilentlyContinue) {
            throw 'A run-owned VPN firewall rule remains.'
        }
        if ($state.InstalledByRun -and (Test-Path -LiteralPath $wg)) {
            Confirm-Installer
            Invoke-CheckedProcess msiexec.exe ('/x "{0}" /qn /norestart' -f $Msi)
            if (Test-Path -LiteralPath $wg) { throw 'The temporary WireGuard installation remains.' }
        }
        Remove-Secret $keyFile
        "VPN resource cleanup PASS; guest=$Guest; protected diagnostic directory retained"
    }
}
