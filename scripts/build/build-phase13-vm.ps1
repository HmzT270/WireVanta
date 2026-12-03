[CmdletBinding()]
param([switch] $ReferenceUpdate)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../setup/toolchain.ps1')
$dotnet = Resolve-WireVantaTool -Name 'dotnet.exe' -LocalPath '.tools/dotnet/dotnet.exe'
$destination = Join-Path $WireVantaRoot 'artifacts/phase13-vm'
$layout = Join-Path $destination ('payload-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $layout -Force | Out-Null

if (!$ReferenceUpdate) {
    $npm = Resolve-WireVantaTool -Name 'npm.cmd' -LocalPath '.tools/node/npm.cmd'
    $previousPath = $env:Path
    Push-Location (Join-Path $WireVantaRoot 'frontend')
    try {
        $env:Path = (Split-Path -Parent $npm) + [IO.Path]::PathSeparator + $env:Path
        & $npm run build
        if ($LASTEXITCODE -ne 0) { throw "Frontend build failed ($LASTEXITCODE)." }
    }
    finally {
        $env:Path = $previousPath
        Pop-Location
    }
}

$apps = @{
    Desktop = 'desktop/src/WireVanta.Desktop/WireVanta.Desktop.csproj'
    Service = 'backend/src/Hosts/WireVanta.Service/WireVanta.Service.csproj'
    Probe = 'tools/diagnostics/system-acceptance/WireVanta.Acceptance.csproj'
}
$lock = '-p:NuGetLockFilePath=obj\phase13-win-x64.packages.lock.json'
foreach ($name in @('Desktop', 'Service', 'Probe')) {
    $project = Join-Path $WireVantaRoot $apps[$name]
    $publish = Join-Path $layout $name
    & $dotnet restore $project -r win-x64 -p:SelfContained=true $lock
    if ($LASTEXITCODE -ne 0) { throw "$name runtime restore failed ($LASTEXITCODE)." }
    & $dotnet restore $project -r win-x64 -p:SelfContained=true $lock --locked-mode
    if ($LASTEXITCODE -ne 0) { throw "$name runtime locked restore failed ($LASTEXITCODE)." }
    & $dotnet publish $project -c Release -r win-x64 --self-contained --no-restore $lock -p:Version=1.0.0-rc.1 -p:InformationalVersion=1.0.0-rc.1+phase13.r8 -o $publish
    if ($LASTEXITCODE -ne 0) { throw "$name win-x64 publish failed ($LASTEXITCODE)." }
}

& (Join-Path $layout 'Probe/WireVanta.Acceptance.exe') --fixture
if ($LASTEXITCODE -ne 0) { throw "The local loopback payload fixture failed ($LASTEXITCODE)." }

foreach ($entry in @('Desktop/WireVanta.Desktop','Service/WireVanta.Service','Probe/WireVanta.Acceptance')) {
    $binary = Get-Item -LiteralPath (Join-Path $layout "$entry.dll")
    if (-not $binary.VersionInfo.ProductVersion.StartsWith('1.0.0-rc.1+phase13.r8')) {
        throw "Stale or unlabelled binary: $entry."
    }
}
if ($ReferenceUpdate) {
    $runtime = 'Service/WireVanta.Service.runtimeconfig.json'
    $configuration = Get-Content -LiteralPath (Join-Path $layout $runtime) -Raw | ConvertFrom-Json
    if (!$configuration.runtimeOptions.includedFrameworks -or $configuration.runtimeOptions.configProperties.'System.GC.Server' -ne $false) {
        throw 'The reference update requires a self-contained Service runtime configured for workstation GC.'
    }
    $update = New-Item -ItemType Directory -Path (Join-Path $destination 'reference-update') -Force
    foreach ($file in $runtime,'Desktop/WireVanta.Desktop.dll','Probe/WireVanta.Acceptance.dll') {
        Copy-Item -LiteralPath (Join-Path $layout $file) -Destination $update.FullName -Force
    }
    Write-Output "Reference update: $($update.FullName)"
    return
}

foreach ($script in @('Run-Phase13Vm.ps1','Test-EtwManifest.ps1')) {
    Copy-Item -LiteralPath (Join-Path $WireVantaRoot "tools/diagnostics/system-acceptance/$script") -Destination $layout
}
Get-ChildItem -LiteralPath $layout -File -Recurse | ForEach-Object {
    $relative = $_.FullName.Substring($layout.Length + 1)
    "$((Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash)  $relative"
} | Set-Content -LiteralPath (Join-Path $layout 'PAYLOAD-SHA256.txt') -Encoding UTF8

& (Join-Path $PSScriptRoot 'build-phase13-rc.ps1') -PayloadRoot $layout

Add-Type -TypeDefinition @'
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
public static class WireVantaAcceptanceIso {
    public static void Write(string path, object image) {
        var source = (IStream)image;
        var buffer = new byte[65536];
        var count = Marshal.AllocHGlobal(sizeof(int));
        try {
            using (var file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None)) {
                while (true) {
                    Marshal.WriteInt32(count, 0);
                    source.Read(buffer, buffer.Length, count);
                    int read = Marshal.ReadInt32(count);
                    if (read == 0) break;
                    file.Write(buffer, 0, read);
                }
            }
        }
        finally { Marshal.FreeHGlobal(count); }
    }
}
'@

$image = New-Object -ComObject IMAPI2FS.MsftFileSystemImage
$image.FileSystemsToCreate = 7
$image.FreeMediaBlocks = 1500000
$image.VolumeName = 'WV_PHASE13_R8'
$image.Root.AddTree($layout, $false)
$isoName = 'WireVanta-Phase13-VM-r8-win-x64.iso'
$iso = Join-Path $destination $isoName
$result = $image.CreateResultImage()
[WireVantaAcceptanceIso]::Write($iso, $result.ImageStream)
$digest = (Get-FileHash -LiteralPath $iso -Algorithm SHA256).Hash
[IO.File]::WriteAllText((Join-Path $destination 'SHA256SUMS-r8.txt'),
    "$digest  $isoName" + [Environment]::NewLine)
Write-Output "Payload: $layout"
Write-Output "ISO: $iso"
Write-Output "SHA256: $digest"
