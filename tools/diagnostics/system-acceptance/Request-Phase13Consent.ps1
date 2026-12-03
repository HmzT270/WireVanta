[CmdletBinding()]
param(
    [Parameter(Mandatory)][guid] $RunId,
    [Parameter(Mandatory)][ValidatePattern('^[0-9a-fA-F]{64}$')][string] $EntrypointHash,
    [Parameter(Mandatory)][ValidateSet('WireVanta-Test','WireVanta-Peer')][string] $Guest
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$share = "\\VBOXSVR\WV13-$($RunId.ToString('N'))"
$task = "WireVanta-Phase13-Consent-$($RunId.ToString('N'))"
$status = Join-Path $share "$Guest-consent.txt"
$expected = Join-Path $env:LOCALAPPDATA "Temp\WV13-$($RunId.ToString('N'))-consent.ps1"
if ($PSCommandPath -ne $expected) { throw 'Run only the staged guest copy of the approval launcher.' }
function Record([string] $Message) {
    Add-Content -LiteralPath $status -Value "$([DateTime]::UtcNow.ToString('o')) $Message" -Encoding UTF8
}

try {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $session = [Diagnostics.Process]::GetCurrentProcess().SessionId
    if (!$session -or ![Environment]::UserInteractive -or $identity.Name.Split('\')[-1] -ne 'WireVantaUser') {
        throw 'The approval launcher must run as the signed-in standard user on the guest desktop.'
    }
    Record "Interactive caller ready (session=$session)."
    $entry = Join-Path $share "$Guest-Run.ps1"
    $bytes = [IO.File]::ReadAllBytes($entry)
    $sha = [Security.Cryptography.SHA256]::Create()
    try { $digest = [BitConverter]::ToString($sha.ComputeHash($bytes)).Replace('-','') }
    finally { $sha.Dispose() }
    if ($digest -ne $EntrypointHash) { throw 'The approved guest entrypoint failed SHA-256 verification.' }
    $payload = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes([Text.Encoding]::UTF8.GetString($bytes)))
    Record 'Requesting Windows elevation for the verified entrypoint.'
    $process = Start-Process -FilePath (Join-Path $PSHOME 'powershell.exe') -ArgumentList @(
        '-NoProfile','-ExecutionPolicy','RemoteSigned','-EncodedCommand',$payload
    ) -Verb RunAs -WindowStyle Hidden -PassThru
    if ($null -eq $process) { throw 'Windows did not return an elevated launcher.' }
    Record "Windows returned the elevated launcher (pid=$($process.Id))."
} catch {
    Record "Approval launcher failed. $($_.Exception.Message)"
    exit 1
} finally {
    Unregister-ScheduledTask -TaskName $task -Confirm:$false -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $PSCommandPath -ErrorAction SilentlyContinue
}
