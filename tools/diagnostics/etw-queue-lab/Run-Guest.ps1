param(
    [Parameter(Mandatory)][ValidatePattern('^[a-f0-9]{32}$')][string]$RunId,
    [Parameter(Mandatory)][ValidatePattern('^[A-F0-9]{64}$')][string]$Manifest
)

$ErrorActionPreference = 'Stop'
$expected = '140ec208-7ac1-4239-9a20-bf35b532c5a5'
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = [Security.Principal.WindowsPrincipal]::new($identity)
$system = Get-CimInstance Win32_ComputerSystem
$os = Get-CimInstance Win32_OperatingSystem
if ((Get-CimInstance Win32_ComputerSystemProduct).UUID -ine $expected -or $system.Model -ne 'VirtualBox' -or
    [int]$os.BuildNumber -lt 22000 -or !$principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'An elevated Windows 11 WireVanta-Peer guest is required.'
}
if ((Get-Service WireVanta -ErrorAction SilentlyContinue) -or
    (Test-Path 'HKLM:/SOFTWARE/Microsoft/Windows/CurrentVersion/Component Based Servicing/RebootPending') -or
    (Test-Path 'HKLM:/SOFTWARE/Microsoft/Windows/CurrentVersion/WindowsUpdate/Auto Update/RebootRequired')) {
    throw 'The guest has an existing production service or a pending restart.'
}

$media = "\\VBOXSVR\WVIcon-$RunId"
$work = Join-Path $env:ProgramData "WVIcon-$RunId"
if (Test-Path -LiteralPath $work) { throw 'The run directory already exists.' }
$manifestPath = Join-Path $media 'test-media.sha256'
if ((Get-FileHash -LiteralPath $manifestPath).Hash -cne $Manifest) { throw 'Media manifest hash mismatch.' }
$lock = [Threading.Mutex]::new($false, 'Global\WireVanta.QueueLab')
if (!$lock.WaitOne(0)) { $lock.Dispose(); throw 'Another queue lab is running.' }
try {
    if (& logman query -ets | Select-String 'WireVanta\.QueueLab\.') { throw 'A lab ETW session already exists.' }
    [void][IO.Directory]::CreateDirectory($work)
    $probe = Join-Path $work 'probe'
    [void][IO.Directory]::CreateDirectory($probe)
    $result = Join-Path $work 'result.txt'
    "Run=$RunId Windows=$($os.BuildNumber) Guest=WireVanta-Peer" | Set-Content -LiteralPath $result -Encoding UTF8
    try {
        foreach ($entry in Get-Content -LiteralPath $manifestPath) {
            if ($entry -cnotmatch '^([A-F0-9]{64})  probe/([A-Za-z0-9_][A-Za-z0-9_.-]+)$') {
                throw 'Unexpected manifest entry.'
            }
            $expectedHash = $Matches[1]
            $name = $Matches[2]
            $path = Join-Path $probe $name
            Copy-Item -LiteralPath (Join-Path $media "probe/$name") -Destination $path
            if ((Get-FileHash -LiteralPath $path).Hash -cne $expectedHash) { throw 'Copied file hash mismatch.' }
        }
        $env:WIREVANTA_QUEUE_LAB_PEER = $expected
        $exe = Join-Path $probe 'WireVanta.QueueLab.exe'
        $runner = Start-Process -FilePath $exe -WorkingDirectory $probe -PassThru -WindowStyle Hidden `
            -RedirectStandardOutput (Join-Path $probe 'stdout.txt') -RedirectStandardError (Join-Path $probe 'stderr.txt')
        try {
            # Keep the native handle open so Windows PowerShell can read the exit status.
            $null = $runner.Handle
            if (!$runner.WaitForExit(110000)) {
                $runner.Kill()
                [void]$runner.WaitForExit(5000)
                throw 'Queue lab exceeded its time budget.'
            }
            $runner.Refresh()
            $code = $runner.ExitCode
            if ($null -eq $code) { throw 'The queue lab exit code could not be read.' }
        } finally { $runner.Dispose() }
        Get-Content -LiteralPath (Join-Path $probe 'stdout.txt') | Add-Content -LiteralPath $result -Encoding UTF8
        if ($code -ne 0) {
            Get-Content -LiteralPath (Join-Path $probe 'stderr.txt') | Add-Content -LiteralPath $result -Encoding UTF8
        }
        "EXIT=$code" | Add-Content -LiteralPath $result -Encoding UTF8
    } finally {
        $resolved = (Resolve-Path -LiteralPath $probe).Path
        if ($resolved -ceq (Join-Path $work 'probe')) { Remove-Item -LiteralPath $resolved -Recurse -Force }
        $remaining = @(& logman query -ets | Select-String 'WireVanta\.QueueLab\.')
        "ETW_SESSION_COUNT=$($remaining.Count)" | Add-Content -LiteralPath $result -Encoding UTF8
    }
} finally {
    $lock.ReleaseMutex()
    $lock.Dispose()
}
