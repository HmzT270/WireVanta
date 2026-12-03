[CmdletBinding()]
param([Parameter(Mandatory)][string] $PayloadRoot)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../setup/toolchain.ps1')
$payload = (Resolve-Path -LiteralPath $PayloadRoot).Path
foreach ($file in @('Desktop\WireVanta.Desktop.exe', 'Desktop\Assets\index.html', 'Desktop\coreclr.dll',
        'Service\WireVanta.Service.exe', 'Service\coreclr.dll')) {
    if (-not (Test-Path -LiteralPath (Join-Path $payload $file) -PathType Leaf)) { throw "Missing publish payload: $file" }
}

$offline = Get-Item -LiteralPath 'artifacts/feasibility/MicrosoftEdgeWebView2RuntimeInstallerX64.exe'
$offlineHash = (Get-FileHash -LiteralPath $offline.FullName -Algorithm SHA256).Hash
$signature = Get-AuthenticodeSignature -LiteralPath $offline.FullName
if ($offlineHash -ne '45769D66809A9652050F8A91AB5329881B65CC4123FE7C733841DEEFBEF91BF6' -or
    $signature.Status -ne 'Valid' -or $signature.SignerCertificate.GetNameInfo('SimpleName', $false) -ne 'Microsoft Corporation') {
    throw 'The offline WebView2 installer did not match the approved Microsoft-signed payload.'
}

$release = '1.0.0-rc.1'
# Windows Installer compares three numeric fields. A later 1.0.0 can upgrade this RC.
$version = '0.99.1'
$msi = 'installer/WireVanta.Msi/WireVanta.Msi.wixproj'
$bundle = 'installer/WireVanta.Bundle/WireVanta.Bundle.wixproj'
$msiName = "WireVanta-$release-win-x64.msi"
$bundleName = "WireVanta-Setup-$release-win-x64.exe"
$baseMsi = Join-Path (Split-Path $msi) "bin/Release/en-us/$msiName"
$properties = @("-p:ReleaseVersion=$release", "-p:InstallerVersion=$version")

Invoke-WireVantaDotNet -Arguments (@('restore', $msi, '--locked-mode') + $properties + "-p:PayloadRoot=$payload")
# WiX can reuse the old cabinets when only the absolute bind path changes.
Invoke-WireVantaDotNet -Arguments (@('build', $msi, '-c', 'Release', '--no-restore', '-t:Rebuild') + $properties + "-p:PayloadRoot=$payload")
$bundleProperties = $properties + @("-p:ProductMsi=$((Resolve-Path -LiteralPath $baseMsi).Path)", "-p:WebView2Installer=$($offline.FullName)")
Invoke-WireVantaDotNet -Arguments (@('restore', $bundle, '--locked-mode') + $bundleProperties)
Invoke-WireVantaDotNet -Arguments (@('build', $bundle, '-c', 'Release', '--no-restore', '-t:Rebuild') + $bundleProperties)

$output = (New-Item -ItemType Directory -Force -Path "artifacts/releases/$release").FullName
Copy-Item -LiteralPath $baseMsi -Destination $output
foreach ($culture in @('de-de', 'tr-tr')) {
    $localizedMsi = Join-Path (Split-Path $msi) "bin/Release/$culture/$msiName"
    Copy-Item -LiteralPath $localizedMsi -Destination (Join-Path $output "WireVanta-$release-win-x64-$culture.msi")
}
Copy-Item -LiteralPath (Join-Path (Split-Path $bundle) "bin/Release/$bundleName") -Destination $output

$artifacts = @($msiName, "WireVanta-$release-win-x64-de-de.msi", "WireVanta-$release-win-x64-tr-tr.msi", $bundleName)
$artifacts | ForEach-Object {
    $file = Get-Item -LiteralPath (Join-Path $output $_)
    $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    $status = (Get-AuthenticodeSignature -LiteralPath $file.FullName).Status
    Write-Host "$($file.Name) $($file.Length) bytes Authenticode=$status"
    "$hash  $($file.Name)"
} | Set-Content -LiteralPath (Join-Path $output 'SHA256SUMS.txt') -Encoding ascii
Write-Host "Offline WebView2 installer FileVersion=$($offline.VersionInfo.FileVersion) SHA256=$offlineHash Authenticode=Valid"
Write-Host "RC output: $output"
