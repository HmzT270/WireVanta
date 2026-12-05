[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../setup/toolchain.ps1')

Push-Location -LiteralPath $WireVantaRoot
try {
    $commit = git rev-parse --verify HEAD
    if ($LASTEXITCODE -or $commit -cnotmatch '^[a-f0-9]{40}$') { throw 'Could not identify the candidate commit.' }
    $pending = git status --porcelain=v1 --untracked-files=all
    if ($LASTEXITCODE -or $pending) { throw 'Build the candidate from a clean tracked source tree.' }
    [xml]$props = Get-Content -LiteralPath 'Version.props' -Raw
    $version = [string]$props.Project.PropertyGroup.WireVantaProductVersion
    if ($version -cnotmatch '^\d+\.\d+\.\d+$') { throw 'Invalid source version.' }

    $root = Join-Path $WireVantaRoot "artifacts/candidates/$version/$commit"
    if (Test-Path -LiteralPath $root) { throw 'The candidate already exists. Verify its manifest before any further work.' }
    $package = Join-Path $root 'package'
    & (Join-Path $PSScriptRoot 'build-release.ps1') -OutputDirectory $package

    $packages = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { Join-Path $env:USERPROFILE '.nuget/packages' }
    $wix = Join-Path $packages 'wixtoolset.sdk/7.0.1/tools/net472/x64/wix.exe'
    $msiName = "WireVanta-$version-win-x64.msi"
    $bundleName = "WireVanta-Setup-$version-win-x64.exe"
    $msi = Join-Path $package $msiName
    $bundle = Join-Path $package $bundleName
    $contents = Join-Path $root 'msi-content'
    $burn = Join-Path $root 'burn-content'
    & $wix msi decompile -acceptEula wix7 -x $contents -o (Join-Path $root 'package.wxs') $msi
    if ($LASTEXITCODE) { throw 'The MSI payload could not be verified without installing.' }
    & $wix burn extract -acceptEula wix7 $bundle -o $burn
    if ($LASTEXITCODE) { throw 'The sealed Burn payload could not be inspected.' }
    $embedded = @(Get-ChildItem -LiteralPath $burn -File -Recurse -Filter $msiName)
    $runtime = @(Get-ChildItem -LiteralPath $burn -File -Recurse -Filter 'MicrosoftEdgeWebView2RuntimeInstallerX64.exe')
    if ($embedded.Count -ne 1 -or $runtime.Count -ne 1) { throw 'Unexpected Burn chain.' }
    $embeddedHash = (Get-FileHash -LiteralPath $embedded[0].FullName).Hash
    if ($embeddedHash -cne (Get-FileHash -LiteralPath $msi).Hash) { throw 'Standalone and embedded MSI hashes differ.' }
    $runtimeSignature = Get-AuthenticodeSignature -LiteralPath $runtime[0].FullName
    if ($runtimeSignature.Status -ne 'Valid') { throw 'The embedded WebView2 signature does not validate.' }

    $members = [ordered]@{ 'DesktopExe' = 'WireVanta.Desktop.exe'; 'ServiceExe' = 'WireVanta.Service.exe' }
    $expectedInstalled = foreach ($id in $members.Keys) {
        $exe = Join-Path $contents "File/$id"
        $hash = (Get-FileHash -LiteralPath $exe).Hash
        $name = $members[$id]
        if ($hash -cne (Get-FileHash -LiteralPath (Join-Path $package $name)).Hash) {
            throw "MSI payload differs from the standalone executable for $name."
        }
        [ordered]@{ name = $name; msiFile = $id; sha256 = $hash }
    }
    $fileSet = Get-ChildItem -LiteralPath $package -File -Recurse | Sort-Object FullName
    $files = foreach ($file in $fileSet) {
        $signature = if ($file.Extension -in '.msi', '.exe') { [string](Get-AuthenticodeSignature -LiteralPath $file.FullName).Status } else { $null }
        [ordered]@{ name = $file.FullName.Substring($package.Length + 1).Replace('\', '/'); bytes = $file.Length;
            sha256 = (Get-FileHash -LiteralPath $file.FullName).Hash; authenticode = $signature }
    }
    $lockFiles = git ls-files '*packages.lock.json' 'frontend/package-lock.json' 'global.json' 'Directory.Packages.props'
    if ($LASTEXITCODE -or !$lockFiles) { throw 'Could not identify the package locks.' }
    $locks = foreach ($item in $lockFiles) { [ordered]@{ path = $item; sha256 = (Get-FileHash -LiteralPath $item).Hash } }
    $health = Get-Content -LiteralPath 'backend/src/Communication/WireVanta.IPC.Server/HealthEndpoint.cs' -Raw
    $protocol = [regex]::Match($health, 'ProtocolMajor = (\d+),\s*ProtocolMinor = (\d+),')
    if (!$protocol.Success) { throw 'Could not identify the IPC version.' }
    if ((git rev-parse HEAD) -cne $commit -or (git status --porcelain=v1 --untracked-files=all)) { throw 'Candidate source changed during the build.' }
    $receipt = [ordered]@{
        version = $version; commit = $commit; ipc = "$($protocol.Groups[1].Value).$($protocol.Groups[2].Value)"
        configuration = 'Release win-x64 self-contained'; toolsRevision = $commit
        builtUtc = [DateTimeOffset]::UtcNow.ToString('O')
        buildEnvironment = [Runtime.InteropServices.RuntimeInformation]::OSDescription
        candidateFiles = @($files); lockedInputs = @($locks); expectedInstalledExecutables = @($expectedInstalled)
        embeddedMsi = $embeddedHash
        webView2 = [ordered]@{ version = $runtime[0].VersionInfo.FileVersion; sha256 = (Get-FileHash -LiteralPath $runtime[0].FullName).Hash;
            authenticode = [string]$runtimeSignature.Status }
        installedValidation = 'NOT RUN'; promotion = 'BLOCKED'; qualificationRuns = @()
    }
    $receiptPath = Join-Path $root 'candidate.json'
    [IO.File]::WriteAllText($receiptPath, ($receipt | ConvertTo-Json -Depth 6), [Text.UTF8Encoding]::new($false))
    $hashReceipt = (Get-FileHash -LiteralPath $receiptPath).Hash
    "$hashReceipt  candidate.json" | Set-Content -LiteralPath (Join-Path $root 'candidate.sha256') -Encoding ascii
    Write-Output "Sealed candidate $version at $root"
    Write-Output "Seal SHA-256 $hashReceipt"
}
finally { Pop-Location }
