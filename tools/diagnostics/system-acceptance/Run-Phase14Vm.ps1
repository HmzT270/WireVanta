[CmdletBinding()]
param([Parameter(Mandatory)][guid] $RunId, [Parameter(Mandatory)][string] $ManifestHash,
    [guid] $ResumeGermanRunId = [guid]::Empty, [guid] $ResumeRollbackRunId = [guid]::Empty,
    [guid] $RetryLegacyRunId = [guid]::Empty, [switch] $DesktopOnly)

$ErrorActionPreference = 'Stop'
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$administrator = [Security.Principal.WindowsPrincipal]::new($identity)
$computer = Get-CimInstance Win32_ComputerSystem
if ($env:COMPUTERNAME -ne 'WireVanta-Test' -or $computer.Model -notlike '*VirtualBox*' -or
    $identity.Name -notlike '*\WireVantaAdmin' -or
    !$administrator.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'This acceptance run requires the approved elevated guest account.'
}

$id = $RunId.ToString('N')
$media = "\\VBOXSVR\WV14-$id"
$work = Join-Path $env:LOCALAPPDATA "WireVanta-Phase14-$id"
if (Test-Path -LiteralPath $work) { throw 'The unique test evidence folder already exists.' }
[void](New-Item -ItemType Directory -Path $work)
$report = Join-Path $work 'results.txt'
$data = Join-Path ([Environment]::GetFolderPath('CommonApplicationData')) 'WireVanta'
$product = Join-Path ([Environment]::GetFolderPath('ProgramFiles')) 'WireVanta'
$serviceImage = Join-Path $product 'Service/WireVanta.Service.exe'
$database = Join-Path $data 'Data/wirevanta.sqlite'
$guestMsi = Join-Path $env:windir 'System32/msiexec.exe'
$installer = New-Object -ComObject WindowsInstaller.Installer
$runtimeKey = 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}'
$candidate = 'WireVanta-1.0.0-win-x64.msi'
$rc = 'WireVanta-1.0.0-rc.1-win-x64.msi'
$fixture = 'WireVanta-1.0.0-win-x64-ROLLBACK-TEST.msi'
$bundle = 'WireVanta-Setup-1.0.0-win-x64.exe'

function Record([string] $Result) { Add-Content -LiteralPath $report -Value $Result -Encoding UTF8 }
function Invoke-Msi([string] $Label, [string[]] $Arguments, [int] $Expected = 0) {
    $log = Join-Path $work "$Label.log"
    $process = Start-Process -FilePath $guestMsi -ArgumentList ($Arguments + @('/qn', '/norestart', '/L*v', "`"$log`"")) -PassThru
    if (!$process.WaitForExit(180000)) { throw "$Label timed out." }
    $code = $process.ExitCode
    $process.Dispose()
    if ($code -ne $Expected) { throw "$Label returned $code (expected $Expected)." }
    Record "PASS $Label exit=$code"
}
function Invoke-Bundle([string] $Label, [string[]] $Arguments) {
    $log = Join-Path $work "$Label.log"
    $process = Start-Process -FilePath $bundlePath -ArgumentList ($Arguments + @('/quiet', '/norestart', '/log', "`"$log`"")) -PassThru
    if (!$process.WaitForExit(180000)) { throw "$Label timed out." }
    $code = $process.ExitCode
    $process.Dispose()
    if ($code -ne 0) { throw "$Label returned $code." }
    Record "PASS $Label exit=0"
}
function Get-MsiProperty([string] $Path, [string] $Name) {
    $db = $installer.OpenDatabase($Path, 0)
    $view = $db.OpenView(('SELECT `Value` FROM `Property` WHERE `Property` = ''{0}''' -f $Name))
    [void]$view.Execute()
    $row = $view.Fetch()
    return $row.StringData(1)
}
function Confirm-Service([string] $Label, [string] $ProductVersion) {
    $svc = Get-CimInstance Win32_Service -Filter "Name='WireVanta'"
    $version = (Get-Item -LiteralPath (Join-Path (Split-Path $serviceImage) 'WireVanta.Service.dll')).VersionInfo.ProductVersion
    $listeners = @(Get-NetTCPConnection -State Listen -OwningProcess $svc.ProcessId -ErrorAction SilentlyContinue)
    if ($svc.State -ne 'Running' -or $svc.StartName -notlike '*LocalService' -or $svc.PathName.Trim('"') -ne $serviceImage -or
        ($version -split '\+', 2)[0] -cne $ProductVersion -or $listeners.Count -or
        !(Test-Path -LiteralPath $database -PathType Leaf)) { throw "Service or SQLite postcondition failed ($Label)." }
    $serviceKey = Get-ItemProperty -LiteralPath 'HKLM:\SYSTEM\CurrentControlSet\Services\WireVanta' -Name ServiceSidType
    if ($serviceKey.ServiceSidType -ne 1) { throw "SCM did not retain the unrestricted service SID ($Label)." }
    $health = Join-Path $work "$Label-health.txt"
    & $probe '--health' $health
    if ($LASTEXITCODE -or !(Select-String -LiteralPath $health -SimpleMatch 'RESULT=0')) { throw "Named Pipe health failed ($Label)." }
    Record "PASS $Label LocalService SQLite Named Pipe zero TCP listeners version=$version"
}
function Confirm-Traffic([string] $Label) {
    $traffic = Join-Path $work "$Label-traffic.txt"
    & $probe '--traffic' $traffic
    if ($LASTEXITCODE -or !(Select-String -LiteralPath $traffic -SimpleMatch 'RESULT=0')) { throw "Real ETW traffic smoke failed ($Label)." }
    Record "PASS $Label installed traffic and ETW smoke"
}
function Confirm-Language([string] $Log, [int] $Expected) {
    if (!(Select-String -LiteralPath $Log -Pattern "^Property\(S\): ProductLanguage = $Expected\s*$")) {
        throw "MSI execute log did not confirm ProductLanguage=$Expected."
    }
    $expectedDescription = switch ($Expected) {
        1033 { 'Local network measurement for WireVanta' }
        1031 { 'Lokale Netzwerkmessung f' + [char]0xfc + 'r WireVanta' }
        1055 { 'WireVanta yerel a' + [char]0x11f + ' ' + [char]0xf6 + 'l' + [char]0xe7 + [char]0xfc + 'm' + [char]0xfc }
    }
    $service = Get-CimInstance Win32_Service -Filter "Name='WireVanta'"
    if ($service.Description -cne $expectedDescription) { throw "SCM description did not confirm MSI language $Expected." }
    Record "PASS MSI executed and installed service language=$Expected"
}
function Confirm-Removed([bool] $Keep) {
    if ((Get-Service WireVanta -ErrorAction SilentlyContinue) -or (Test-Path -LiteralPath $serviceImage) -or
        (Get-LocalGroup -Name 'WireVanta Readers' -ErrorAction SilentlyContinue) -or
        ($Keep -ne (Test-Path -LiteralPath $database -PathType Leaf))) {
        throw "Uninstall readback failed (keep=$Keep)."
    }
    Record "PASS uninstall service app files Readers group SQLite keep=$Keep"
}

function Confirm-InstalledDesktop {
    $reader = Get-LocalUser -Name WireVantaUser
    $profile = Get-CimInstance Win32_UserProfile -Filter "SID='$($reader.SID.Value)'"
    if (!$profile.Loaded -or !$profile.LocalPath) { throw 'The standard test account must have an interactive Windows session.' }
    $task = "WireVanta-Phase14-Desktop-$id"
    $folderName = 'wv14-' + $id.Substring(0, 16)
    $scratch = Join-Path $profile.LocalPath "AppData/Local/Temp/$folderName"
    $summary = Join-Path $scratch 'desktop-results.txt'
    if (Test-Path -LiteralPath $scratch) { throw 'The unique Desktop test directory already exists.' }
    $desktopTest = 'Test-Phase14InstalledDesktop.ps1'
    $digest = (Get-FileHash -LiteralPath (Join-Path $work $desktopTest)).Hash
    $command = @'
$ErrorActionPreference='Stop'
if ($env:USERNAME -ne 'WireVantaUser' -or [Diagnostics.Process]::GetCurrentProcess().SessionId -eq 0) { exit 2 }
$folder=Join-Path $env:LOCALAPPDATA 'Temp\FOLDER_NAME'
[void](New-Item -ItemType Directory -Path $folder)
$summary=Join-Path $folder 'desktop-results.txt'
try {
    $bytes=[IO.File]::ReadAllBytes('\\VBOXSVR\WV14-RUNID\Test-Phase14InstalledDesktop.ps1')
    $sha=[Security.Cryptography.SHA256]::Create()
    try { $hash=[BitConverter]::ToString($sha.ComputeHash($bytes)).Replace('-','') } finally { $sha.Dispose() }
    if ($hash -cne 'SCRIPT_HASH') { throw 'Desktop test script hash mismatch.' }
    & ([scriptblock]::Create([Text.Encoding]::UTF8.GetString($bytes))) -Work $folder |
        Add-Content -LiteralPath $summary -Encoding UTF8
    Add-Content -LiteralPath $summary -Value 'DONE Desktop under standard user' -Encoding UTF8
} catch {
    Add-Content -LiteralPath $summary -Value ('FAIL Desktop under standard user: '+$_.Exception.Message) -Encoding UTF8
    exit 1
}
'@.Replace('RUNID', $id).Replace('FOLDER_NAME', $folderName).Replace('SCRIPT_HASH', $digest)
    $encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($command))
    $principal = New-ScheduledTaskPrincipal -UserId "$env:COMPUTERNAME\WireVantaUser" -LogonType Interactive -RunLevel Limited
    $action = New-ScheduledTaskAction -Execute (Join-Path $PSHOME 'powershell.exe') -Argument "-NoProfile -WindowStyle Hidden -EncodedCommand $encoded"
    $settings = New-ScheduledTaskSettingsSet -ExecutionTimeLimit ([TimeSpan]::FromMinutes(4))
    Register-ScheduledTask -TaskName $task -Action $action -Principal $principal -Settings $settings | Out-Null
    try {
        Start-ScheduledTask -TaskName $task
        $clock = [Diagnostics.Stopwatch]::StartNew()
        do {
            Start-Sleep -Milliseconds 500
            if (Test-Path -LiteralPath $summary -PathType Leaf) {
                try {
                    $resultStream = [IO.File]::Open($summary, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite)
                    try {
                        $resultReader = [IO.StreamReader]::new($resultStream)
                        $results = $resultReader.ReadToEnd() -split '\r?\n' | Where-Object { $_ }
                    } finally { $resultStream.Dispose() }
                } catch [IO.IOException] {
                    if (($_.Exception.HResult -band 0xFFFF) -notin 32, 33) { throw }
                }
            }
        } while ($clock.Elapsed.TotalSeconds -lt 225 -and !(@($results) -match '^(DONE|FAIL)'))
        foreach ($line in $results) { Record $line }
        $shell = Join-Path $scratch 'desktop-shell.txt'
        if (Test-Path -LiteralPath $shell -PathType Leaf) { Copy-Item -LiteralPath $shell -Destination $work }
        if (!(@($results) -match '^DONE Desktop under standard user$')) { throw 'The installed Desktop scenarios did not finish successfully.' }
    } finally {
        if ((Get-ScheduledTask -TaskName $task).State -eq 'Running') { Stop-ScheduledTask -TaskName $task }
        Unregister-ScheduledTask -TaskName $task -Confirm:$false
    }
}

function Test-OwnedFirewallUninstall {
    $sqlite = Join-Path $work 'test-e_sqlite3.dll'
    Copy-Item -LiteralPath (Join-Path (Split-Path $serviceImage) 'e_sqlite3.dll') -Destination $sqlite
    Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class WireVantaPhase14Sqlite {
    [DllImport(@"$sqlite", CallingConvention=CallingConvention.Cdecl)]
    private static extern int sqlite3_open_v2(string path, out IntPtr db, int flags, IntPtr vfs);
    [DllImport(@"$sqlite", CallingConvention=CallingConvention.Cdecl)]
    private static extern int sqlite3_busy_timeout(IntPtr db, int milliseconds);
    [DllImport(@"$sqlite", CallingConvention=CallingConvention.Cdecl)]
    private static extern int sqlite3_exec(IntPtr db, string sql, IntPtr callback, IntPtr context, IntPtr error);
    [DllImport(@"$sqlite", CallingConvention=CallingConvention.Cdecl)]
    private static extern int sqlite3_close(IntPtr db);
    public static void Insert(string path, string sql) {
        var db = IntPtr.Zero;
        try {
            var status = sqlite3_open_v2(path, out db, 2, IntPtr.Zero);
            if (status == 0) status = sqlite3_busy_timeout(db, 5000);
            if (status == 0) status = sqlite3_exec(db, sql, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
            if (status != 0) throw new InvalidOperationException("Fixture database insert failed: " + status);
        } finally {
            if (db != IntPtr.Zero) sqlite3_close(db);
        }
    }
}
"@
    $names = @()
    try {
        $policy = New-Object -ComObject HNetCfg.FwPolicy2
        $ids = @()
        foreach ($sample in 'audited','unaudited') {
            $app = Join-Path $work "$sample-$id.exe"
            Copy-Item -LiteralPath $probe -Destination $app
            $algorithm = [Security.Cryptography.SHA256]::Create()
            try { $bytes = $algorithm.ComputeHash([Text.Encoding]::UTF8.GetBytes($app.ToUpperInvariant())) }
            finally { $algorithm.Dispose() }
            $target = [guid]::new([byte[]]($bytes[0..15]))
            $name = 'WireVanta.Block.' + $target.ToString('N')
            if ($policy.Rules | Where-Object Name -eq $name) { throw 'Unexpected firewall fixture collision.' }
            $rule = New-Object -ComObject HNetCfg.FWRule
            $rule.Name = $name
            $rule.Description = 'WireVanta outbound application block ' + $target.ToString('N')
            $rule.Grouping = 'WireVanta.Managed'
            $rule.ApplicationName = $app
            $rule.Protocol = 256
            $rule.Direction = 2
            $rule.Action = 0
            $rule.Profiles = 7
            $rule.InterfaceTypes = 'All'
            $rule.LocalAddresses = '*'
            $rule.RemoteAddresses = '*'
            $rule.Enabled = $true
            $policy.Rules.Add($rule)
            $names += $name
            $ids += $target
        }
        $requester = (Get-LocalUser -Name WireVantaUser).SID.Value
        $approver = $identity.User.Value
        $utc = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()
        [WireVantaPhase14Sqlite]::Insert($database, "INSERT INTO FirewallAudits (OperationId, RequesterSid, ApproverSid, SessionId, Target, RequestedEnabled, OriginalEnabled, OriginalExists, CreatedUtcMs, Outcome) VALUES ('phase14-$id', '$requester', '$approver', 1, '$($ids[0].ToString('D'))', 1, 0, 0, $utc, 'verified')")
        Invoke-Msi 'upgrade-purge-uninstall' @('/x', $candidateCode, 'WVPURGE=1')
        $readback = New-Object -ComObject HNetCfg.FwPolicy2
        if (($readback.Rules | Where-Object Name -eq $names[0]) -or !($readback.Rules | Where-Object Name -eq $names[1])) {
            throw 'Firewall ownership uninstall did not distinguish audited and unaudited fixtures.'
        }
        Record 'PASS audited Windows firewall fixture removed and unaudited fixture preserved'
    } finally {
        foreach ($name in $names) { $policy.Rules.Remove($name) }
    }
}

try {
    Record "Guest=$env:COMPUTERNAME build=$((Get-CimInstance Win32_OperatingSystem).BuildNumber) elevated=true"
    if (!$DesktopOnly -and $ResumeGermanRunId -eq [guid]::Empty -and $ResumeRollbackRunId -eq [guid]::Empty -and
        $RetryLegacyRunId -eq [guid]::Empty -and ((Get-Service WireVanta -ErrorAction SilentlyContinue) -or
        (Get-LocalGroup -Name 'WireVanta Readers' -ErrorAction SilentlyContinue) -or (Test-Path -LiteralPath $product) -or
        (Test-Path -LiteralPath $data))) { throw 'The guest has an existing WireVanta resource.' }
    $manifest = Join-Path $media 'test-media.sha256'
    if ((Get-FileHash -LiteralPath $manifest).Hash -ne $ManifestHash) { throw 'Acceptance manifest hash mismatch.' }
    foreach ($line in Get-Content -LiteralPath $manifest) {
        $match = [regex]::Match($line, '^([A-F0-9]{64})  ([A-Za-z0-9_.-]+(?:/[A-Za-z0-9_.-]+)*)$')
        $hash = $match.Groups[1].Value; $name = $match.Groups[2].Value
        if (!$match.Success -or $name.Split('/') -contains '..') { throw 'Unexpected acceptance file path.' }
        $path = Join-Path $work $name
        [void][IO.Directory]::CreateDirectory((Split-Path $path))
        Copy-Item -LiteralPath (Join-Path $media $name) -Destination $path
        if ((Get-FileHash -LiteralPath $path).Hash -ne $hash) { throw 'Copied VM artifact verification failed.' }
    }
    $probe = Join-Path $work 'probe/WireVanta.Acceptance.exe'
    $msiPath = Join-Path $work $candidate
    $rcPath = Join-Path $work $rc
    $fixturePath = Join-Path $work $fixture
    $bundlePath = Join-Path $work $bundle
    $candidateCode = Get-MsiProperty $msiPath ProductCode
    $rcCode = Get-MsiProperty $rcPath ProductCode
    foreach ($path in @($msiPath, $bundlePath)) { Record "Observed Authenticode $(Split-Path -Leaf $path)=$((Get-AuthenticodeSignature -LiteralPath $path).Status)" }
    $runtime = (Get-ItemProperty $runtimeKey -Name pv).pv
    Record "Runtime before=$runtime"

    if ($DesktopOnly) {
        if ((Get-Service WireVanta -ErrorAction SilentlyContinue) -or (Test-Path -LiteralPath $product) -or
            (Test-Path -LiteralPath $database) -or [int]$installer.ProductState($rcCode) -eq 5 -or
            [int]$installer.ProductState($candidateCode) -eq 5) { throw 'Desktop test expects no installed product or service data.' }
        $legacyGroup = Get-LocalGroup -Name 'WireVanta Readers' -ErrorAction SilentlyContinue
        $parkingName = 'WV14-' + $id.Substring(0, 16)
        if ($legacyGroup -and (@(Get-LocalGroupMember -Group $legacyGroup).Count -or
                (Get-LocalGroup -Name $parkingName -ErrorAction SilentlyContinue))) {
            throw 'The pre-existing group is not empty or the temporary name is already in use.'
        }
        $parked = $false
        try {
            if ($legacyGroup) {
                Rename-LocalGroup -SID $legacyGroup.SID -NewName $parkingName
                $parked = $true
                Record 'Temporarily renamed the empty legacy group without changing its SID.'
            }
            Invoke-Msi 'desktop-final-install' @('/i', "`"$msiPath`"")
            Confirm-Service 'before Desktop' '1.0.0'
            Confirm-InstalledDesktop
            Confirm-Service 'after Desktop exit' '1.0.0'
        } finally {
            try {
                if ([int]$installer.ProductState($candidateCode) -eq 5) {
                    Invoke-Msi 'desktop-final-purge' @('/x', $candidateCode, 'WVPURGE=1')
                    Confirm-Removed $false
                }
            } finally {
                if ($parked) {
                    Rename-LocalGroup -SID $legacyGroup.SID -NewName $legacyGroup.Name
                    if ((Get-LocalGroup -Name $legacyGroup.Name).SID -ne $legacyGroup.SID) {
                        throw 'The previous group SID could not be restored.'
                    }
                    Record 'Restored the legacy group name and verified the original SID.'
                }
            }
        }
        Record 'DONE installed Desktop lifecycle'
        return
    }

    if ($RetryLegacyRunId -ne [guid]::Empty) {
        $previousWork = Join-Path $env:LOCALAPPDATA "WireVanta-Phase14-$($RetryLegacyRunId.ToString('N'))"
        if ((Get-FileHash -LiteralPath (Join-Path $previousWork $rc)).Hash -ne (Get-FileHash -LiteralPath $rcPath).Hash -or
            [int]$installer.ProductState($rcCode) -ne 5 -or [int]$installer.ProductState($candidateCode) -eq 5) {
            throw 'The previously restored RC registration does not match the test package.'
        }
        Invoke-Msi 'repair-rc-baseline' @('/fa', "`"$rcPath`"")
        Confirm-Service 'RC baseline' '1.0.0-rc.1'
        Invoke-Msi 'forced-rollback' @('/i', "`"$fixturePath`"") 1603
        $rollbackLog = Join-Path $work 'forced-rollback.log'
    } elseif ($ResumeRollbackRunId -eq [guid]::Empty) {
        $foreign = Join-Path $data 'User-owned-fixture.txt'
        if ($ResumeGermanRunId -eq [guid]::Empty) {
            Invoke-Msi 'en-install' @('/i', "`"$msiPath`"")
            Confirm-Language (Join-Path $work 'en-install.log') 1033
            Confirm-Service 'clean MSI' '1.0.0'
            Confirm-Traffic 'clean MSI'
            $groupSid = (Get-LocalGroup -Name 'WireVanta Readers').SID.Value
            Invoke-Msi 'repair' @('/fa', $candidateCode)
            Confirm-Service 'repair' '1.0.0'
            if ((Get-LocalGroup -Name 'WireVanta Readers').SID.Value -ne $groupSid) { throw 'Repair changed the Readers SID.' }
            Set-Content -LiteralPath $foreign -Value 'foreign fixture' -Encoding Ascii
            Invoke-Msi 'keep-uninstall' @('/x', $candidateCode)
            Confirm-Removed $true

            Invoke-Msi 'de-install' @('/i', "`"$msiPath`"", 'TRANSFORMS=:1031')
            $germanLog = Join-Path $work 'de-install.log'
    } else {
        $previousWork = Join-Path $env:LOCALAPPDATA "WireVanta-Phase14-$($ResumeGermanRunId.ToString('N'))"
        if (!(Select-String -LiteralPath (Join-Path $previousWork 'results.txt') -SimpleMatch 'PASS de-install exit=0') -or
            (Get-FileHash -LiteralPath (Join-Path $previousWork $candidate)).Hash -ne (Get-FileHash -LiteralPath $msiPath).Hash -or
            [int]$installer.ProductState($candidateCode) -ne 5) { throw 'Resume German installation evidence does not match the current MSI.' }
        $germanLog = Join-Path $previousWork 'de-install.log'
        Record 'Resumed the verified German MSI installation from the prior run.'
    }
    if ((Get-Content -LiteralPath $foreign -Raw).Trim() -cne 'foreign fixture') { throw 'Missing or changed foreign fixture.' }
    $foreignHash = (Get-FileHash -LiteralPath $foreign).Hash
    Confirm-Language $germanLog 1031
    Confirm-Service 'German MSI' '1.0.0'
    Invoke-Msi 'purge-uninstall' @('/x', $candidateCode, 'WVPURGE=1')
    Confirm-Removed $false
    if ((Get-FileHash -LiteralPath $foreign).Hash -ne $foreignHash) { throw 'Purge changed a foreign fixture.' }
    Record 'PASS purge preserved the foreign fixture'

    $network = @(Get-NetAdapter -Physical | Where-Object Status -eq Up | Select-Object -ExpandProperty Name)
    try {
        Record "Guest network interfaces to suspend for offline Burn: $($network.Count)"
        foreach ($adapter in $network) { Disable-NetAdapter -Name $adapter -Confirm:$false }
        if (Get-NetAdapter -Physical | Where-Object Status -eq Up) { throw 'Guest still has an active physical network adapter.' }
        Invoke-Bundle 'burn-offline-install' @('/install', '/lang', '1055')
        Confirm-Service 'offline Burn' '1.0.0'
        $burnMsiLog = @(Get-ChildItem -LiteralPath $work -Filter 'burn-offline-install_*_WireVantaMsi.log')
        if ($burnMsiLog.Count -ne 1) { throw 'Missing Burn MSI execute log.' }
        Confirm-Language $burnMsiLog[0].FullName 1055
        Invoke-Bundle 'burn-offline-purge' @('/uninstall', 'WVPURGE=1')
        Confirm-Removed $false
        if ((Get-ItemProperty $runtimeKey -Name pv).pv -ne $runtime) { throw 'Shared WebView2 changed in runtime-present scenario.' }
        Record 'PASS offline Burn and shared runtime preserved'
    } finally {
        foreach ($adapter in $network) { Enable-NetAdapter -Name $adapter -Confirm:$false }
        Record "Restored originally active guest network interfaces: $($network.Count)"
    }

    Invoke-Msi 'rc-install' @('/i', "`"$rcPath`"")
        Confirm-Service 'RC' '1.0.0-rc.1'
    Invoke-Msi 'forced-rollback' @('/i', "`"$fixturePath`"") 1603
    $rollbackLog = Join-Path $work 'forced-rollback.log'
    } else {
        $previousWork = Join-Path $env:LOCALAPPDATA "WireVanta-Phase14-$($ResumeRollbackRunId.ToString('N'))"
        foreach ($name in @($candidate, $rc, $fixture)) {
            if ((Get-FileHash -LiteralPath (Join-Path $previousWork $name)).Hash -ne
                (Get-FileHash -LiteralPath (Join-Path $work $name)).Hash) { throw 'Resume rollback package hash mismatch.' }
        }
        $rollbackLog = Join-Path $previousWork 'forced-rollback.log'
    }
    if (!(Select-String -LiteralPath $rollbackLog -Pattern 'CustomAction WireVantaVmFixtureFail returned actual error code 2\b') -or
        !(Select-String -LiteralPath $rollbackLog -Pattern 'MainEngineThread is returning 1603') -or
        !(Select-String -LiteralPath $rollbackLog -Pattern 'Executing op: CustomActionRollback\(Action=RestoreUpgradeDatabase,') -or
        (Select-String -LiteralPath $rollbackLog -Pattern 'CustomAction RestoreUpgradeDatabase returned actual error code [1-9]') -or
        [int]$installer.ProductState($rcCode) -ne 5 -or [int]$installer.ProductState($candidateCode) -eq 5) {
        throw 'Failure was not attributed to the rollback fixture or previous product was not restored.'
    }
    Confirm-Service 'rollback recovered RC' '1.0.0-rc.1'
    Invoke-Msi 'tr-upgrade' @('/i', "`"$msiPath`"", 'TRANSFORMS=:1055')
    Confirm-Language (Join-Path $work 'tr-upgrade.log') 1055
    Confirm-Service 'major upgrade' '1.0.0'
    Confirm-Traffic 'major upgrade'
    if ([int]$installer.ProductState($rcCode) -eq 5) { throw 'Old MSI remained registered after upgrade.' }
    Invoke-Msi 'downgrade' @('/i', "`"$rcPath`"") 1603
    if (!(Select-String -LiteralPath (Join-Path $work 'downgrade.log') -SimpleMatch 'A newer version of WireVanta is already installed.')) {
        throw 'The RC failure did not come from its downgrade guard.'
    }
    Confirm-Service 'downgrade preserved final' '1.0.0'
    Test-OwnedFirewallUninstall

    # The legacy MSI might have reused a preexisting group. Its lack of a SID record is evidence to preserve it.
    if (Get-LocalGroup -Name 'WireVanta Readers' -ErrorAction SilentlyContinue) { Record 'Observed legacy group preserved without installer ownership record.' }
    if ((Get-Service WireVanta -ErrorAction SilentlyContinue) -or (Test-Path -LiteralPath $database)) { throw 'Upgrade uninstall postcondition failed.' }
    Record 'PASS upgrade uninstall removed verified data and service'
    Record 'DONE initial lifecycle'
} catch {
    Record "FAIL $($_.Exception.Message)"
    exit 1
}
