[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('Stage','Inspect','Collect','RemoveShare')][string] $Action,
    [Parameter(Mandatory)][guid] $RunId,
    [string] $Fixture,
    [string] $ProbeDirectory,
    [ValidatePattern('^[a-zA-Z0-9_-]+$')][string] $Log,
    [ValidatePattern('^[a-zA-Z0-9][a-zA-Z0-9 _-]*\.(log|txt)$')][string] $EvidenceFile,
    [guid] $ResumeGermanRunId = [guid]::Empty,
    [guid] $ResumeRollbackRunId = [guid]::Empty,
    [guid] $RetryLegacyRunId = [guid]::Empty,
    [switch] $DesktopOnly
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$vbox = Join-Path $env:ProgramFiles 'Oracle/VirtualBox/VBoxManage.exe'
$guest = 'WireVanta-Test'
$repository = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../../..')).Path
$run = $RunId.ToString('N')
$root = Join-Path $repository "artifacts/phase14-acceptance/$run"
$shareName = "WV14-$run"
$share = Join-Path $root 'media'
$vault = Join-Path $env:LOCALAPPDATA 'WireVanta/Phase13/Credential'
$credentialFile = Join-Path $vault 'credential.dpapi'
$passwordFile = Join-Path $vault ("phase14-$run-" + [guid]::NewGuid().ToString('N') + '.password')

function Invoke-VBox([string[]] $Arguments) {
    $lines = & $vbox @Arguments 2>&1
    if ($LASTEXITCODE -ne 0) { throw "VirtualBox $($Arguments[0]) failed ($LASTEXITCODE). $($lines -join ' ')" }
    $lines
}
function Invoke-Guest([string] $User, [string[]] $Arguments) {
    $verb = $Arguments[0]
    Invoke-VBox (@('guestcontrol', $guest, $verb, "--username=$User", "--passwordfile=$passwordFile") + $Arguments[1..($Arguments.Count-1)])
}
function Encode([string] $Code) { [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($Code)) }

if ($Action -eq 'RemoveShare') {
    Invoke-VBox @('sharedfolder', 'remove', $guest, '--name', $shareName, '--transient')
    return
}

$guestState = Invoke-VBox @('showvminfo', $guest, '--machinereadable')
$peerState = Invoke-VBox @('showvminfo', 'WireVanta-Peer', '--machinereadable')
if ($guestState -notcontains 'VMState="running"' -or $peerState -notcontains 'VMState="poweroff"' -or
    !($guestState -match '^CurrentSnapshotName="WireVanta Phase 14 pre-acceptance ')) { throw 'Lab state or recovery snapshot mismatch.' }

$access = Get-Acl -LiteralPath $vault
$rules = @($access.GetAccessRules($true, $true, [Security.Principal.SecurityIdentifier]))
if (!$access.AreAccessRulesProtected -or $rules.Count -ne 1 -or $rules[0].AccessControlType -ne 'Allow' -or
    $rules[0].IdentityReference -ne [Security.Principal.WindowsIdentity]::GetCurrent().User -or
    (Get-Item -LiteralPath $vault).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Unsafe lab credential vault.' }

$secret = (Get-Content -LiteralPath $credentialFile -Raw).Trim() | ConvertTo-SecureString
$memory = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secret)
try {
    [IO.File]::WriteAllText($passwordFile, [Runtime.InteropServices.Marshal]::PtrToStringBSTR($memory), [Text.UTF8Encoding]::new($false))
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($memory)
    $memory = [IntPtr]::Zero
    if ($Action -eq 'Inspect') {
        $code = @'
$log=Join-Path $env:LOCALAPPDATA 'Temp\WireVanta-Phase14-RUNID-consent.txt'
if (Test-Path -LiteralPath $log -PathType Leaf) { Get-Content -LiteralPath $log }
$desktopLog=Join-Path $env:LOCALAPPDATA 'Temp\wv14-RUNPREFIX\desktop-results.txt'
if (Test-Path -LiteralPath $desktopLog -PathType Leaf) { Get-Content -LiteralPath $desktopLog -Encoding UTF8 -ErrorAction SilentlyContinue }
Get-Process consent -ErrorAction SilentlyContinue | Select-Object -ExpandProperty SessionId
Write-Output ('Media available='+(Test-Path -LiteralPath '\\VBOXSVR\WV14-RUNID\Run-Phase14Vm.ps1'))
exit 0
'@.Replace('RUNID',$run).Replace('RUNPREFIX',$run.Substring(0,16))
        Invoke-Guest 'WireVantaUser' @('run','--timeout=15000','--exe=C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe',
            '--','-NoProfile','-NonInteractive','-EncodedCommand',(Encode $code))
        $adminCode = @'
$folder=Join-Path $env:LOCALAPPDATA 'WireVanta-Phase14-RUNID'
Write-Output ('Admin evidence folder='+(Test-Path -LiteralPath $folder))
if (Test-Path -LiteralPath (Join-Path $folder 'results.txt')) { Get-Content -LiteralPath (Join-Path $folder 'results.txt') }
$desktopTask=Get-ScheduledTask -TaskName 'WireVanta-Phase14-Desktop-RUNID' -ErrorAction SilentlyContinue
if ($desktopTask) {
    'Desktop task state='+$desktopTask.State+' lastResult='+($desktopTask | Get-ScheduledTaskInfo).LastTaskResult
    Get-Process -Name WireVanta.Desktop -ErrorAction SilentlyContinue | Select-Object Id,SessionId | ConvertTo-Json -Compress
}
$svc=Get-CimInstance Win32_Service -Filter "Name='WireVanta'"
if ($svc) {
    $svc | Select-Object State,StartName,ExitCode,ServiceSpecificExitCode,ProcessId | ConvertTo-Json -Compress
    & sc.exe qsidtype WireVanta
    $app=Join-Path ([Environment]::GetFolderPath('ProgramFiles')) 'WireVanta/Service/WireVanta.Service.dll'
    if (Test-Path -LiteralPath $app) { 'Service product version='+(Get-Item -LiteralPath $app).VersionInfo.ProductVersion }
}
$group=Get-LocalGroup -Name 'WireVanta Readers' -ErrorAction SilentlyContinue
if ($group) { 'Readers group members='+@(Get-LocalGroupMember -Group $group).Count }
exit 0
'@.Replace('RUNID',$run)
        Invoke-Guest 'WireVantaAdmin' @('run','--timeout=15000','--exe=C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe',
            '--','-NoProfile','-NonInteractive','-EncodedCommand',(Encode $adminCode))
        return
    }
    if ($Action -eq 'Collect') {
        $evidence = Join-Path $root 'evidence'
        [void](New-Item -ItemType Directory -Path $evidence -Force)
        if ($Log) { $EvidenceFile = "$Log.log" }
        if ($EvidenceFile) {
            $metadata = @'
$ErrorActionPreference='Stop'
$folder=Join-Path $env:LOCALAPPDATA 'WireVanta-Phase14-RUNID'
$file=Join-Path $folder 'FILENAME'
Write-Output $file
Write-Output (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash
'@.Replace('RUNID',$run).Replace('FILENAME',$EvidenceFile)
            $remote = @(Invoke-Guest 'WireVantaAdmin' @('run','--timeout=15000',
                '--exe=C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe',
                '--','-NoProfile','-NonInteractive','-EncodedCommand',(Encode $metadata)))
            if ($remote.Count -ne 2 -or (Split-Path -Leaf $remote[0]) -cne $EvidenceFile -or
                $remote[1] -cnotmatch '^[A-F0-9]{64}$') { throw 'Unexpected guest evidence metadata.' }
            $local = Join-Path $evidence $EvidenceFile
            Invoke-Guest 'WireVantaAdmin' @('copyfrom',$remote[0],$local) | Out-Null
            if ((Get-FileHash -LiteralPath $local -Algorithm SHA256).Hash -cne $remote[1]) {
                throw 'Guest evidence SHA-256 mismatch.'
            }
            Write-Output "$($remote[1])  $EvidenceFile"
            return
        }
        $collect = @'
$ErrorActionPreference='Stop'
$evidence=Join-Path $env:LOCALAPPDATA 'WireVanta-Phase14-RUNID'
Get-Content -LiteralPath (Join-Path $evidence 'results.txt') -Encoding UTF8
'@.Replace('RUNID',$run)
        $lines = Invoke-Guest 'WireVantaAdmin' @('run','--timeout=15000','--exe=C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe',
            '--','-NoProfile','-NonInteractive','-EncodedCommand',(Encode $collect))
        $lines | Set-Content -LiteralPath (Join-Path $evidence 'results.txt') -Encoding UTF8
        $lines
        return
    }

    if (!(Test-Path -LiteralPath $Fixture -PathType Leaf) -or !(Test-Path -LiteralPath $ProbeDirectory -PathType Container) -or
        (Test-Path -LiteralPath $root)) { throw 'An isolated rollback fixture and acceptance probe are required.' }
    $release = Join-Path $repository 'artifacts/releases/1.0.0'
    & (Join-Path $repository 'scripts/test/test-release-package.ps1') -Release $release | Out-Null
    [void](New-Item -ItemType Directory -Path $share -Force)
    Copy-Item -LiteralPath @((Join-Path $release 'WireVanta-1.0.0-win-x64.msi'),
        (Join-Path $release 'WireVanta-Setup-1.0.0-win-x64.exe'),
        (Join-Path $repository 'artifacts/releases/1.0.0-rc.1/WireVanta-1.0.0-rc.1-win-x64.msi'), $Fixture) -Destination $share
    Copy-Item -LiteralPath $ProbeDirectory -Destination (Join-Path $share 'probe') -Recurse
    if ($DesktopOnly) {
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Test-Phase14InstalledDesktop.ps1') -Destination $share
    }
    Get-ChildItem -LiteralPath $share -File -Recurse | Sort-Object FullName | ForEach-Object {
        "$((Get-FileHash -LiteralPath $_.FullName).Hash)  $($_.FullName.Substring($share.Length + 1).Replace('\','/'))"
    } | Set-Content -LiteralPath (Join-Path $share 'test-media.sha256') -Encoding Ascii
    $manifestHash = (Get-FileHash -LiteralPath (Join-Path $share 'test-media.sha256')).Hash
    $entry = Join-Path $share 'Run-Phase14Vm.ps1'
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Run-Phase14Vm.ps1') -Destination $entry
    $digest = (Get-FileHash -LiteralPath $entry).Hash

    $worker = @'
$ErrorActionPreference='Stop'
$entry='\\VBOXSVR\WV14-RUNID\Run-Phase14Vm.ps1'
$bytes=[IO.File]::ReadAllBytes($entry)
$sha=[Security.Cryptography.SHA256]::Create()
try { $actual=[BitConverter]::ToString($sha.ComputeHash($bytes)).Replace('-','') } finally { $sha.Dispose() }
if ($actual -ne 'ENTRYDIGEST') { throw 'Guest entrypoint hash mismatch.' }
$bootstrapLog=Join-Path $env:LOCALAPPDATA 'Temp\WireVanta-Phase14-RUNID-worker.txt'
try { & ([scriptblock]::Create([Text.Encoding]::UTF8.GetString($bytes))) -RunId 'RUNID' -ManifestHash 'MANIFESTDIGEST' -ResumeGermanRunId 'GERMANID' -ResumeRollbackRunId 'ROLLBACKID' -RetryLegacyRunId 'LEGACYID' -DesktopOnly:$DESKTOPONLY }
catch { Set-Content -LiteralPath $bootstrapLog -Value $_.Exception.Message; exit 1 }
'@.Replace('RUNID',$run).Replace('ENTRYDIGEST',$digest).Replace('MANIFESTDIGEST',$manifestHash).Replace('GERMANID',$ResumeGermanRunId.ToString('N')).Replace('ROLLBACKID',$ResumeRollbackRunId.ToString('N')).Replace('LEGACYID',$RetryLegacyRunId.ToString('N')).Replace('DESKTOPONLY',([string][bool]$DesktopOnly).ToLowerInvariant())
    $consent = @'
$ErrorActionPreference='Stop'
$task='WireVanta-Phase14-Consent-RUNID'
$result=Join-Path $env:LOCALAPPDATA 'Temp\WireVanta-Phase14-RUNID-consent.txt'
try {
    if ([Diagnostics.Process]::GetCurrentProcess().SessionId -le 0 -or $env:USERNAME -ne 'WireVantaUser') { throw 'Expected interactive guest standard user.' }
    Set-Content -LiteralPath $result -Value 'Prompt requested by interactive WireVantaUser.'
    $process=Start-Process -FilePath (Join-Path $PSHOME 'powershell.exe') -ArgumentList @('-NoProfile','-EncodedCommand','WORKERCODE') -Verb RunAs -WindowStyle Hidden -PassThru
    Add-Content -LiteralPath $result -Value 'Windows started the elevated worker.'
    $process.Dispose()
} catch { Add-Content -LiteralPath $result -Value $_.Exception.Message; exit 1 }
finally { Unregister-ScheduledTask -TaskName $task -Confirm:$false -ErrorAction SilentlyContinue }
'@.Replace('RUNID',$run).Replace('WORKERCODE',(Encode $worker))
    $trigger = @'
$ErrorActionPreference='Stop'
$task='WireVanta-Phase14-Consent-RUNID'
$principal=New-ScheduledTaskPrincipal -UserId "$env:COMPUTERNAME\WireVantaUser" -LogonType Interactive -RunLevel Limited
$action=New-ScheduledTaskAction -Execute (Join-Path $PSHOME 'powershell.exe') -Argument '-NoProfile -WindowStyle Hidden -EncodedCommand CONSENTCODE'
$settings=New-ScheduledTaskSettingsSet -ExecutionTimeLimit ([TimeSpan]::FromMinutes(5))
Register-ScheduledTask -TaskName $task -Action $action -Principal $principal -Settings $settings | Out-Null
try { Start-ScheduledTask -TaskName $task } catch { Unregister-ScheduledTask -TaskName $task -Confirm:$false; throw }
'@.Replace('RUNID',$run).Replace('CONSENTCODE',(Encode $consent))
    Invoke-VBox @('sharedfolder','add',$guest,'--name',$shareName,'--hostpath',$share,'--readonly','--transient') | Out-Null
    try {
        Invoke-Guest 'WireVantaUser' @('run','--timeout=25000','--exe=C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe',
            '--','-NoProfile','-NonInteractive','-EncodedCommand',(Encode $trigger)) | Out-Null
        Write-Output "Guest acceptance submitted for interactive UAC. Run=$run"
    } catch {
        Invoke-VBox @('sharedfolder','remove',$guest,'--name',$shareName,'--transient') | Out-Null
        throw
    }
} finally {
    if ($memory -ne [IntPtr]::Zero) { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($memory) }
    $secret.Dispose()
    if (Test-Path -LiteralPath $passwordFile) { Remove-Item -LiteralPath $passwordFile }
}
