[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('WireVanta-Test')][string] $ConfirmVm,
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string] $StandardUser
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = [Security.Principal.WindowsPrincipal]::new($identity)
$computer = Get-CimInstance Win32_ComputerSystem
$os = Get-CimInstance Win32_OperatingSystem
if ($computer.Model -notmatch 'VirtualBox' -or [int] $os.BuildNumber -lt 26100 -or
    [Runtime.InteropServices.RuntimeInformation]::OSArchitecture -ne 'X64' -or
    $identity.Name.Split('\')[-1] -ne 'WireVantaAdmin' -or
    -not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Run only in WireVanta-Test as WireVantaAdmin in an elevated PowerShell session.'
}

$clientAccount = Get-LocalUser -Name $StandardUser
$adminSid = [Security.Principal.SecurityIdentifier]::new('S-1-5-32-544')
if (-not $clientAccount.Enabled -or $clientAccount.SID -eq $identity.User -or
    $clientAccount.SID -in (Get-LocalGroupMember -SID $adminSid).SID) {
    throw 'Choose a separate enabled local standard account on the VM.'
}
$credential = Get-Credential -UserName "$env:COMPUTERNAME\$($clientAccount.Name)" -Message 'WireVanta VM standard test account'
if ($null -eq $credential -or
    [Security.Principal.NTAccount]::new($credential.UserName).Translate([Security.Principal.SecurityIdentifier]) -ne $clientAccount.SID) {
    throw 'Select the designated standard account in the VM credential dialog.'
}

$serviceNames = 'WireVantaFeasibilityEtw', 'WireVantaFeasibilityPipe'
if (Get-Service -Name $serviceNames -ErrorAction SilentlyContinue) {
    throw 'A test service name already exists. No existing service will be replaced.'
}
foreach ($probe in @('EtwProbe', 'NamedPipeProbe')) {
    if (-not (Test-Path -LiteralPath (Join-Path $PSScriptRoot "$probe/$probe.exe") -PathType Leaf)) {
        throw "Missing published executable in $probe."
    }
}

$runId = [guid]::NewGuid().ToString('N')
$runRoot = Join-Path $env:ProgramData "WireVanta-Phase01-$runId"
$traceName = "WireVanta.Feasibility.ETW.$runId"
$pipeName = "WireVanta.Feasibility.Pipe.$runId"
$localServiceSid = [Security.Principal.SecurityIdentifier]::new('S-1-5-19')
$inherit = [Security.AccessControl.InheritanceFlags] 'ContainerInherit, ObjectInherit'

function Add-DirectoryAccess($Acl, $Sid, $Rights) {
    $rule = [Security.AccessControl.FileSystemAccessRule]::new($Sid, $Rights, $inherit, 'None', 'Allow')
    $Acl.AddAccessRule($rule)
}

$rootAcl = [Security.AccessControl.DirectorySecurity]::new()
$rootAcl.SetAccessRuleProtection($true, $false)
Add-DirectoryAccess $rootAcl $adminSid 'FullControl'
Add-DirectoryAccess $rootAcl ([Security.Principal.SecurityIdentifier]::new('S-1-5-18')) 'FullControl'
Add-DirectoryAccess $rootAcl $localServiceSid 'ReadAndExecute'
Add-DirectoryAccess $rootAcl $clientAccount.SID 'ReadAndExecute'
[IO.Directory]::CreateDirectory($runRoot, $rootAcl) | Out-Null
foreach ($probe in @('EtwProbe', 'NamedPipeProbe')) {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $probe) -Destination $runRoot -Recurse
}

$results = Join-Path $runRoot 'results'
$etwResults = Join-Path $results 'service'
$clientResults = Join-Path $results 'client'
New-Item -ItemType Directory -Path $etwResults, $clientResults | Out-Null
$acl = Get-Acl -LiteralPath $etwResults
Add-DirectoryAccess $acl $localServiceSid 'Modify'
Set-Acl -LiteralPath $etwResults -AclObject $acl
$acl = Get-Acl -LiteralPath $clientResults
Add-DirectoryAccess $acl $clientAccount.SID 'Modify'
Set-Acl -LiteralPath $clientResults -AclObject $acl

$report = Join-Path $results 'Run.txt'
$etwLog = Join-Path $etwResults 'Etw.txt'
$clientLog = Join-Path $clientResults 'Pipe.txt'
$etwExe = Join-Path $runRoot 'EtwProbe/EtwProbe.exe'
$pipeExe = Join-Path $runRoot 'NamedPipeProbe/NamedPipeProbe.exe'
$created = [System.Collections.Generic.List[string]]::new()
$testFailed = $false
$cleanupFailed = $false

function Write-Evidence([string] $Line) {
    Add-Content -LiteralPath $report -Value $Line -Encoding UTF8
    Write-Host $Line
}

function New-ProbeService([string] $Name, [string] $CommandLine) {
    $creation = Invoke-CimMethod -ClassName Win32_Service -MethodName Create -Arguments @{
        Name = $Name
        DisplayName = $Name
        PathName = $CommandLine
        ServiceType = [byte] 16
        ErrorControl = [byte] 1
        StartMode = 'Manual'
        DesktopInteract = $false
        StartName = 'NT AUTHORITY\LocalService'
    }
    if ($creation.ReturnValue -ne 0) {
        throw "Service creation failed for $Name (WMI code $($creation.ReturnValue))."
    }
    $created.Add($Name)
    $service = Get-CimInstance Win32_Service -Filter "Name='$Name'"
    if ($service.StartName -ne 'NT AUTHORITY\LocalService') {
        throw "Unexpected SCM identity for $Name."
    }
    Write-Evidence "$Name SCM account=$($service.StartName)"
}

Write-Evidence "VM=$ConfirmVm; Windows=$($os.Caption); Build=$($os.BuildNumber); OSArchitecture=X64"
Write-Evidence "Trace=$traceName; Pipe=$pipeName; DesignatedStandardSid=$($clientAccount.SID)"
try {
    try {
        New-ProbeService $serviceNames[0] ('"{0}" --service "{1}" {2}' -f $etwExe, $etwLog, $traceName)
        Start-Service -Name $serviceNames[0]
        (Get-Service -Name $serviceNames[0]).WaitForStatus('Stopped', [TimeSpan]::FromSeconds(75))
        if (-not (Test-Path -LiteralPath $etwLog)) { throw 'ETW service produced no log.' }
        $lines = @(Get-Content -LiteralPath $etwLog)
        if ('Service SID: S-1-5-19' -notin $lines -or 'ETW_RESULT=0' -notin $lines) {
            throw 'The LocalService ETW acceptance checks did not pass.'
        }
        Write-Evidence 'LocalService ETW: PASS'
    }
    catch {
        $testFailed = $true
        Write-Evidence "LocalService ETW: FAIL - $($_.Exception.Message)"
    }
    finally {
        if (Test-Path -LiteralPath $etwLog) {
            Get-Content -LiteralPath $etwLog | ForEach-Object { Write-Evidence "  $_" }
        }
    }

    try {
        New-ProbeService $serviceNames[1] ('"{0}" --service {1} {2}' -f $pipeExe, $pipeName, $clientAccount.SID.Value)
        Start-Service -Name $serviceNames[1]
        $servicePid = (Get-CimInstance Win32_Service -Filter "Name='$($serviceNames[1])'").ProcessId
        if ($servicePid -le 0) { throw 'SCM returned no running pipe service process.' }
        $clientOptions = @{
            FilePath = $pipeExe
            Credential = $credential
            PassThru = $true
            WorkingDirectory = Split-Path -Parent $pipeExe
            ArgumentList = '--client {0} {1} "{2}"' -f $pipeName, $servicePid, $clientLog
        }
        $client = Start-Process @clientOptions
        if (-not $client.WaitForExit(25000)) {
            Stop-Process -Id $client.Id
            throw 'Standard named pipe client timed out.'
        }
        if (-not (Test-Path -LiteralPath $clientLog)) { throw 'Standard client produced no log.' }
        $clientOutput = Get-Content -Raw -LiteralPath $clientLog
        Write-Evidence "  $clientOutput"
        if ($client.ExitCode -ne 0 -or -not $clientOutput.StartsWith("PASS: standard client $($clientAccount.SID.Value);")) {
            throw 'Standard client failed or returned an unexpected SID.'
        }

        $extraClient = [IO.Pipes.NamedPipeClientStream]::new('.', $pipeName, 'InOut')
        try {
            $extraClient.Connect(3000)
            throw 'An account outside the pipe ACL connected.'
        }
        catch {
            if ($_.Exception.GetBaseException() -isnot [UnauthorizedAccessException]) { throw }
            Write-Evidence 'Non-listed client ACL: PASS (access denied)'
        }
        finally {
            $extraClient.Dispose()
        }
        Write-Evidence 'LocalService Named Pipes: PASS'
    }
    catch {
        $testFailed = $true
        Write-Evidence "LocalService Named Pipes: FAIL - $($_.Exception.Message)"
    }
}
finally {
    foreach ($name in $created) {
        try {
            $service = Get-Service -Name $name
            if ($service.Status -ne 'Stopped') { Stop-Service -Name $name }
            $service.WaitForStatus('Stopped', [TimeSpan]::FromSeconds(20))
            $deleted = Invoke-CimMethod -InputObject (Get-CimInstance Win32_Service -Filter "Name='$name'") -MethodName Delete
            $service.Dispose()
            if ($deleted.ReturnValue -ne 0) { throw "Delete returned WMI code $($deleted.ReturnValue)." }
            $removed = $false
            for ($attempt = 0; $attempt -lt 20; $attempt++) {
                if (-not (Get-Service -Name $name -ErrorAction SilentlyContinue)) { $removed = $true; break }
                Start-Sleep -Milliseconds 250
            }
            if (-not $removed) { throw 'The service registration remains visible.' }
            Write-Evidence "$name cleanup: PASS"
        }
        catch {
            $cleanupFailed = $true
            Write-Evidence "$name cleanup: FAIL - $($_.Exception.Message)"
        }
    }

    try {
        if ($serviceNames[1] -in $created) {
            $closedOutput = & $pipeExe --closed $pipeName
            if ($LASTEXITCODE -ne 0) { throw "Closed-pipe check exit $LASTEXITCODE." }
            Write-Evidence "Pipe shutdown: PASS - $closedOutput"
        }
        if ($serviceNames[0] -in $created) {
            $sessions = & logman.exe query -ets
            if ($LASTEXITCODE -ne 0) { throw "logman query exit $LASTEXITCODE." }
            if ($sessions | Select-String -SimpleMatch -Quiet $traceName) {
                & logman.exe stop $traceName -ets | Out-Null
                if ($LASTEXITCODE -ne 0) { throw "Owned trace stop exit $LASTEXITCODE." }
                $sessions = & logman.exe query -ets
                if ($LASTEXITCODE -ne 0 -or ($sessions | Select-String -SimpleMatch -Quiet $traceName)) {
                    throw 'Could not confirm closure of the owned trace.'
                }
                $testFailed = $true
                Write-Evidence 'ETW session needed manual stop by the test runner.'
            }
            Write-Evidence 'Owned ETW session cleanup: PASS'
        }
    }
    catch {
        $cleanupFailed = $true
        Write-Evidence "Endpoint cleanup: FAIL - $($_.Exception.Message)"
    }
}

$passed = -not ($testFailed -or $cleanupFailed)
Write-Evidence ('PHASE01_VM_RESULT={0}' -f $(if ($passed) { 'PASS' } else { 'FAIL' }))
Write-Host "Evidence file: $report"
if (-not $passed) { exit 1 }
