function Start-LabVpn {
    if (Test-Path -LiteralPath $labShare) { throw 'The VPN run already has a coordination directory.' }
    $artifacts = Join-Path $repository 'artifacts\phase13-vm'
    $iso = Join-Path $artifacts 'WireVanta-Phase13-VM-r8-win-x64.iso'
    $zip = Join-Path $artifacts 'WireVanta-Phase13-FollowUp.zip'
    if ((Get-FileHash -LiteralPath $iso).Hash -ne '5B04B9A5D8C791452EAC9710F5E7D5C735B43541A854D6E4307329D8349F075B' -or
        (Get-FileHash -LiteralPath $zip).Hash -ne 'E4A62FEF85CD0F75F05837248191E90FF3E12E644AB963A1A3849148E7747DED') {
        throw 'The accepted r8 media or FollowUp package digest differs.'
    }
    New-PrivateDirectory $labShare
    Expand-Archive -LiteralPath $zip -DestinationPath $labShare
    $overlay = @('Run-Phase13Vm.ps1','Test-EtwManifest.ps1','Run-Phase13Remaining.ps1','WireVanta.Acceptance.dll','Start-Phase13Peer.ps1')
    $scripts = @($overlay | Where-Object { $_ -like '*.ps1' }) + 'Invoke-Phase13LabGuest.ps1'
    $targets = $guests
    $assignedMemory = 0
    $withVpn = $Workload -in 'Vpn','VpnReference','AllRemaining'
    if ($withVpn) { $scripts += 'Invoke-Phase13WireGuard.ps1' }
    else { $targets = @('WireVanta-Test') }
    if ($Workload -ne 'Vpn') {
        $vmInfo = @(& $vbox showvminfo 'WireVanta-Test' --machinereadable)
        if ($LASTEXITCODE -ne 0 -or ($vmInfo -join [Environment]::NewLine) -notmatch '(?m)^memory=(\d+)\r?$') {
            throw 'Could not determine assigned Test VM memory from VirtualBox.'
        }
        $assignedMemory = [int]$Matches[1]
        if ($assignedMemory -lt 16384) { throw 'Reference requires at least 16 GiB assigned to WireVanta-Test.' }
        if ($Workload -in 'PolicyReference','AllRemaining') { $scripts += 'Invoke-Phase13RestrictedPolicy.ps1' }
        $referenceFiles = @('WireVanta.Acceptance.dll','WireVanta.Desktop.dll','WireVanta.Service.runtimeconfig.json')
        $overlay += @($referenceFiles | Where-Object { $_ -notin $overlay })
        foreach ($item in $referenceFiles) {
            Copy-Item -LiteralPath (Join-Path $artifacts "reference-update\$item") -Destination $labShare -Force
        }
    }
    foreach ($item in $scripts) {
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot $item) -Destination $labShare -Force
    }
    $spec = foreach ($item in $overlay) {
        "$((Get-FileHash -LiteralPath (Join-Path $labShare $item)).Hash)  $item"
    }
    $spec | Set-Content -LiteralPath (Join-Path $labShare 'FOLLOWUP-SHA256.txt') -Encoding Ascii
    $trusted = @($scripts + @($overlay | Where-Object { $_ -notlike '*.ps1' }) + 'FOLLOWUP-SHA256.txt')
    if ($withVpn) {
        $msi = 'wireguard-amd64-1.1.1.msi'
        $dependency = Join-Path $artifacts "dependencies\$msi"
        if ((Get-FileHash -LiteralPath $dependency).Hash -ne '7BFED60AD61B785C914B38B61555A975488E1D3EC472DBFB2FCDF498FCA75242') {
            throw 'The verified WireGuard installer changed.'
        }
        Copy-Item -LiteralPath $dependency -Destination $labShare
        $trusted += $msi
    }
    $manifest = foreach ($item in $trusted) {
        "$((Get-FileHash -LiteralPath (Join-Path $labShare $item)).Hash)  $item"
    }
    $shaPath = Join-Path $labShare 'BOOTSTRAP-SHA256.txt'
    $manifest | Set-Content -LiteralPath $shaPath -Encoding Ascii
    $bootstrapHash = (Get-FileHash -LiteralPath $shaPath).Hash
    $registered = [Collections.Generic.List[string]]::new()
    try {
        foreach ($guest in $targets) {
            & $vbox sharedfolder add $guest "--name=$shareName" "--hostpath=$labShare" --transient
            if ($LASTEXITCODE -ne 0) { throw "Cannot stage the private share in $guest." }
            $registered.Add($guest)
        }
        foreach ($guest in $targets) {
            $bootstrap = @'
$ErrorActionPreference = 'Stop'
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = [Security.Principal.WindowsPrincipal]::new($identity)
if ($identity.Name.Split('\')[-1] -ne 'WireVantaAdmin' -or !$principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) { throw 'WireVantaAdmin elevation is required.' }
$share = '\\VBOXSVR\SHARE-NAME'
$state = Join-Path $env:ProgramData 'WV13-PUBLISH-ID'
try {
    if (Test-Path -LiteralPath $state) { throw 'Guest workspace already exists.' }
    $manifest = [IO.File]::ReadAllBytes((Join-Path $share 'BOOTSTRAP-SHA256.txt'))
    $sha = [Security.Cryptography.SHA256]::Create()
    if ([BitConverter]::ToString($sha.ComputeHash($manifest)).Replace('-','') -ne 'BOOTSTRAP-HASH') { throw 'Bootstrap manifest digest differs.' }
    $acl = [Security.AccessControl.DirectorySecurity]::new()
    $acl.SetAccessRuleProtection($true,$false)
    foreach ($sid in 'S-1-5-18','S-1-5-32-544') {
        $acl.AddAccessRule([Security.AccessControl.FileSystemAccessRule]::new([Security.Principal.SecurityIdentifier]::new($sid),'FullControl','ContainerInherit,ObjectInherit','None','Allow'))
    }
    [void][IO.Directory]::CreateDirectory($state,$acl)
    foreach ($entry in [Text.Encoding]::ASCII.GetString($manifest).Trim() -split '\r?\n') {
        if ($entry -cnotmatch '^([A-F0-9]{64})  ([A-Za-z0-9.-]+)$') { throw 'Invalid bootstrap manifest entry.' }
        $digest = $Matches[1]
        $name = $Matches[2]
        $bytes = [IO.File]::ReadAllBytes((Join-Path $share $name))
        if ([BitConverter]::ToString($sha.ComputeHash($bytes)).Replace('-','') -ne $digest) { throw "Staged $name changed." }
        [IO.File]::WriteAllBytes((Join-Path $state $name),$bytes)
    }
    & (Join-Path $state 'Invoke-Phase13LabGuest.ps1') -Guest 'GUEST-NAME' -RunId 'RUN-ID' -CredentialFile 'CREDENTIAL-PATH' -Workload 'WORKLOAD-NAME' -AssignedMemoryMiB ASSIGNED-MEMORY
    exit $LASTEXITCODE
} catch {
    $_.Exception.Message | Set-Content -LiteralPath (Join-Path $share 'GUEST-NAME-bootstrap-error.txt')
    exit 1
}
'@
            $values = @{
                'SHARE-NAME'=$shareName; 'PUBLISH-ID'=$RunId.ToString('N'); 'BOOTSTRAP-HASH'=$bootstrapHash
                'GUEST-NAME'=$guest; 'RUN-ID'=$RunId.ToString(); 'CREDENTIAL-PATH'=$credentialDestination; 'WORKLOAD-NAME'=$Workload
                'ASSIGNED-MEMORY'=[string]$assignedMemory
            }
            foreach ($entry in $values.GetEnumerator()) { $bootstrap = $bootstrap.Replace($entry.Key,$entry.Value) }
            $entryPoint = Join-Path $labShare "$guest-Run.ps1"
            [IO.File]::WriteAllText($entryPoint,$bootstrap,[Text.UTF8Encoding]::new($false))
            $hash = (Get-FileHash -LiteralPath $entryPoint).Hash
            "$guest entrypoint SHA256=$hash"
            if (!$StageOnly) { Request-LabApproval $guest $hash }
        }
    } catch {
        if ($registered.Count -lt $targets.Count) {
            foreach ($guest in $registered) {
                & $vbox sharedfolder remove $guest "--name=$shareName" --transient
            }
        }
        throw
    }
    "VPN coordination directory $labShare"
}
