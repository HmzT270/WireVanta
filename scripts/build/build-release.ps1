[CmdletBinding()]
param([string] $OutputDirectory)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../setup/toolchain.ps1')
[xml]$versionProps = Get-Content -LiteralPath (Join-Path $WireVantaRoot 'Version.props') -Raw
$version = [string]$versionProps.Project.PropertyGroup.WireVantaProductVersion
if ($version -cnotmatch '^\d+\.\d+\.\d+$') { throw 'Invalid WireVanta product version.' }
# Windows Installer compares the four-part file version when replacing a shared RC component.
$fileVersion = "$version.1"
if (!$OutputDirectory) { $OutputDirectory = "artifacts/releases/$version" }
if (![IO.Path]::IsPathRooted($OutputDirectory)) { $OutputDirectory = Join-Path $WireVantaRoot $OutputDirectory }
$release = [IO.Path]::GetFullPath($OutputDirectory)
$artifactRoot = (Join-Path $WireVantaRoot 'artifacts') + [IO.Path]::DirectorySeparatorChar
if (!$release.StartsWith($artifactRoot, [StringComparison]::OrdinalIgnoreCase) -or (Test-Path -LiteralPath $release)) {
    throw 'The release output must be a new directory within the repository artifacts directory.'
}
$work = Join-Path $WireVantaRoot ('artifacts/phase14-build/' + [guid]::NewGuid().ToString('N'))
$output = New-Item -ItemType Directory -Path (Join-Path $work 'release') -Force
$payload = New-Item -ItemType Directory -Path (Join-Path $work 'payload')
$offline = Get-Item -LiteralPath (Join-Path $WireVantaRoot 'artifacts/feasibility/MicrosoftEdgeWebView2RuntimeInstallerX64.exe')
$offlineSignature = Get-AuthenticodeSignature -LiteralPath $offline.FullName
if ((Get-FileHash -LiteralPath $offline.FullName -Algorithm SHA256).Hash -ne
    '45769D66809A9652050F8A91AB5329881B65CC4123FE7C733841DEEFBEF91BF6' -or
    $offlineSignature.Status -ne 'Valid' -or
    $offlineSignature.SignerCertificate.GetNameInfo('SimpleName', $false) -ne 'Microsoft Corporation') {
    throw 'Approved offline WebView2 payload verification failed.'
}

Push-Location -LiteralPath $WireVantaRoot
try {
    & (Join-Path $PSScriptRoot 'build-desktop.ps1') -FrontendOnly
    $runtimeLock = '-p:NuGetLockFilePath=obj\release-win-x64.packages.lock.json'
    $apps = [ordered]@{
        Desktop = 'desktop/src/WireVanta.Desktop/WireVanta.Desktop.csproj'
        Service = 'backend/src/Hosts/WireVanta.Service/WireVanta.Service.csproj'
    }
    foreach ($name in $apps.Keys) {
        $project = $apps[$name]
        $rid = @('-r', 'win-x64', '-p:SelfContained=true', $runtimeLock)
        $lockPath = Join-Path (Split-Path $project) 'obj\release-win-x64.packages.lock.json'
        if (!(Test-Path -LiteralPath $lockPath)) {
            Invoke-WireVantaDotNet -Arguments (@('restore', $project) + $rid)
        }
        Invoke-WireVantaDotNet -Arguments (@('restore', $project, '--locked-mode') + $rid)
        $directory = Join-Path $payload.FullName $name
        Invoke-WireVantaDotNet -Arguments (@('publish', $project, '-c', 'Release', '--no-restore', '-o', $directory,
            "-p:Version=$version", "-p:FileVersion=$fileVersion", "-p:InformationalVersion=$version",
            '-p:DebugType=None', '-p:DebugSymbols=false', '-p:WireVantaDistribution=true') + $rid)
        $published = Get-Item -LiteralPath (Join-Path $directory "WireVanta.$name.dll")
        if (($published.VersionInfo.ProductVersion -split '\+', 2)[0] -ne $version) { throw "Unexpected $name build version." }
        foreach ($ownedAssembly in Get-ChildItem -LiteralPath $directory -File -Filter 'WireVanta.*.dll') {
            if ($ownedAssembly.VersionInfo.FileVersion -ne $fileVersion) { throw "Unexpected file version for $($ownedAssembly.Name)." }
        }
        [void](Get-Item -LiteralPath (Join-Path $directory 'coreclr.dll'))
        Copy-Item -LiteralPath (Join-Path $directory "WireVanta.$name.exe") -Destination $output.FullName
    }
    [void](Get-Item -LiteralPath (Join-Path $payload.FullName 'Desktop/Assets/index.html'))
    $desktopAssembly = [IO.File]::ReadAllBytes((Join-Path $payload.FullName 'Desktop/WireVanta.Desktop.dll'))
    $desktopMetadata = [Text.Encoding]::ASCII.GetString($desktopAssembly)
    $desktopArguments = [Text.Encoding]::Unicode.GetString($desktopAssembly)
    $desktopArgumentsUnaligned = [Text.Encoding]::Unicode.GetString($desktopAssembly, 1, $desktopAssembly.Length - 1)
    if ($desktopMetadata.Contains('DesktopAcceptanceEvidence') -or $desktopArguments.Contains('--phase13-shell-report') -or
        $desktopArgumentsUnaligned.Contains('--phase13-shell-report') -or $desktopArguments.Contains('--smoke-telemetry') -or
        $desktopArgumentsUnaligned.Contains('--smoke-telemetry')) { throw 'Acceptance instrumentation was included in the distributed desktop assembly.' }

    $cleanupProject = 'installer/WireVanta.Uninstall/WireVanta.Uninstall.csproj'
    $cleanup = Join-Path $payload.FullName 'Uninstall'
    $cleanupRid = @('-r', 'win-x64', '-p:SelfContained=true', $runtimeLock)
    if (!(Test-Path -LiteralPath (Join-Path (Split-Path $cleanupProject) 'obj/release-win-x64.packages.lock.json'))) {
        Invoke-WireVantaDotNet -Arguments (@('restore', $cleanupProject) + $cleanupRid)
    }
    Invoke-WireVantaDotNet -Arguments (@('restore', $cleanupProject, '--locked-mode') + $cleanupRid)
    $cleanupBuild = @('-c', 'Release', '--no-restore', "-p:Version=$version", '-p:DebugType=None', '-p:DebugSymbols=false') + $cleanupRid
    Invoke-WireVantaDotNet -Arguments (@('build', $cleanupProject) + $cleanupBuild)
    $cleanupDependencies = Join-Path (Split-Path $cleanupProject) 'bin/Release/net10.0-windows/win-x64/WireVanta.Uninstall.deps.json'
    Invoke-WireVantaDotNet -Arguments (@('publish', $cleanupProject, '-o', $cleanup, '-p:PublishSingleFile=true',
        '-p:IncludeNativeLibrariesForSelfExtract=true', '-p:EnableCompressionInSingleFile=true') + $cleanupBuild)
    Copy-Item -LiteralPath $cleanupDependencies -Destination $cleanup
    $cleanupExe = (Get-Item -LiteralPath (Join-Path $cleanup 'WireVanta.Uninstall.exe')).FullName

    $msi = 'installer/WireVanta.Msi/WireVanta.Msi.wixproj'
    $bundle = 'installer/WireVanta.Bundle/WireVanta.Bundle.wixproj'
    $msiName = "WireVanta-$version-win-x64.msi"
    $bundleName = "WireVanta-Setup-$version-win-x64.exe"
    $msiBin = Join-Path (Split-Path $msi) 'bin/Release'
    $properties = @("-p:ReleaseVersion=$version", "-p:InstallerVersion=$version")
    $msiProperties = $properties + "-p:PayloadRoot=$($payload.FullName)" + "-p:CleanupExe=$cleanupExe"
    Invoke-WireVantaDotNet -Arguments (@('restore', $msi, '--locked-mode') + $msiProperties)
    Invoke-WireVantaDotNet -Arguments (@('build', $msi, '-c', 'Release', '--no-restore', '-t:Rebuild') + $msiProperties)
    $baseMsi = Join-Path $output.FullName $msiName
    Copy-Item -LiteralPath (Join-Path $msiBin "en-us/$msiName") -Destination $baseMsi
    $wix = Join-Path $env:USERPROFILE '.nuget/packages/wixtoolset.sdk/7.0.1/tools/net472/x64/wix.exe'
    if ($env:NUGET_PACKAGES) {
        $wix = Join-Path $env:NUGET_PACKAGES 'wixtoolset.sdk/7.0.1/tools/net472/x64/wix.exe'
    }
    . (Join-Path $PSScriptRoot 'release-localization.ps1')
    Add-WireVantaMsiLanguages -Msi $baseMsi -LocalizedBuilds $msiBin -Wix $wix -Work $work

    $bundleProperties = $properties + @("-p:ProductMsi=$baseMsi", "-p:WebView2Installer=$($offline.FullName)")
    Invoke-WireVantaDotNet -Arguments (@('restore', $bundle, '--locked-mode') + $bundleProperties)
    Invoke-WireVantaDotNet -Arguments (@('build', $bundle, '-c', 'Release', '--no-restore', '-t:Rebuild') + $bundleProperties)
    $finalBundle = Join-Path $output.FullName $bundleName
    Copy-Item -LiteralPath (Join-Path (Split-Path $bundle) "bin/Release/$bundleName") -Destination $finalBundle

    $attached = Join-Path $work 'burn-packages'
    $bootstrapper = Join-Path $work 'burn-bootstrapper'
    & $wix burn extract -acceptEula wix7 $finalBundle -o $attached -oba $bootstrapper
    if ($LASTEXITCODE) { throw 'Could not extract the Burn chain.' }
    foreach ($expected in @($baseMsi, $offline.FullName)) {
        $name = Split-Path -Leaf $expected
        $member = @(Get-ChildItem -LiteralPath $attached -File -Recurse -Filter $name)
        if ($member.Count -ne 1 -or (Get-FileHash -LiteralPath $member[0].FullName).Hash -ne
            (Get-FileHash -LiteralPath $expected).Hash) { throw "Burn chain payload mismatch: $name" }
    }
    Test-WireVantaBundleLanguages -Bootstrapper $bootstrapper

    $node = Resolve-WireVantaTool -Name 'node.exe' -LocalPath '.tools/node/node.exe'
    & $node 'scripts/build/write-release-inventory.mjs' $payload.FullName $output.FullName $offline.FullName $version $offline.VersionInfo.FileVersion
    if ($LASTEXITCODE) { throw 'Release inventory generation failed.' }
    Copy-Item -LiteralPath "docs/release/release-notes-$version.md" -Destination (Join-Path $output.FullName 'release-notes.md')
    Get-ChildItem -LiteralPath $output.FullName -File -Recurse | Sort-Object FullName | ForEach-Object {
        $relative = $_.FullName.Substring($output.FullName.Length + 1).Replace('\', '/')
        "$((Get-FileHash -LiteralPath $_.FullName).Hash)  $relative"
    } | Set-Content -LiteralPath (Join-Path $output.FullName 'SHA256SUMS.txt') -Encoding ascii

    & (Join-Path $PSScriptRoot '../test/test-release-package.ps1') -Release $output.FullName -ProductVersion $version -RequireStartMenuIcon
    if (Test-Path -LiteralPath $release) { throw 'The candidate destination already exists.' }
    [void][IO.Directory]::CreateDirectory((Split-Path -Parent $release))
    Move-Item -LiteralPath $output.FullName -Destination $release
    foreach ($name in @($msiName, $bundleName, 'WireVanta.Desktop.exe', 'WireVanta.Service.exe')) {
        $file = Get-Item -LiteralPath (Join-Path $release $name)
        Write-Output "$name $($file.Length) bytes Authenticode=$((Get-AuthenticodeSignature -LiteralPath $file.FullName).Status)"
    }
    Write-Output "Release candidate: $release"
}
finally {
    Pop-Location
}
