[CmdletBinding()]
param([string] $Release = 'artifacts/releases/1.0.0', [ValidateSet('1.0.0','1.1.0','1.1.1')][string] $ProductVersion = '1.0.0')

$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'test-release-package.ps1') -Release $Release -ProductVersion $ProductVersion
$root = (Resolve-Path -LiteralPath $Release).Path
$msi = Join-Path $root "WireVanta-$ProductVersion-win-x64.msi"
$sourceHash = (Get-FileHash -LiteralPath $msi).Hash
$fixture = New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot ('../../artifacts/phase14-acceptance/rollback-' + [guid]::NewGuid().ToString('N'))) -Force
$testPackage = Join-Path $fixture.FullName "WireVanta-$ProductVersion-win-x64-ROLLBACK-TEST.msi"
Copy-Item -LiteralPath $msi -Destination $testPackage
$installer = New-Object -ComObject WindowsInstaller.Installer
$database = $installer.OpenDatabase($testPackage, 1)

function Invoke-FixtureMsiStatement([string] $Statement) {
    $view = $database.OpenView($Statement)
    try { [void]$view.Execute() }
    finally {
        [void]$view.Close()
        [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($view)
    }
}

try {
    $view = $database.OpenView('SELECT `Sequence` FROM `InstallExecuteSequence` WHERE `Action` = ''CommitUpgradeDatabase''')
    try {
        [void]$view.Execute()
        $record = $view.Fetch()
        try { $oldCommit = $record.IntegerData(1) }
        finally { [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($record) }
    }
    finally {
        [void]$view.Close()
        [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($view)
    }

    $newCommit = $oldCommit + 1
    Invoke-FixtureMsiStatement ('UPDATE `InstallExecuteSequence` SET `Sequence` = {0} WHERE `Action` = ''CommitUpgradeDatabase''' -f $newCommit)
    # Deferred type 18 runs after the actual service health action. An unknown operation is rejected by the installed allowlist.
    Invoke-FixtureMsiStatement ('INSERT INTO `CustomAction` (`Action`, `Type`, `Source`, `Target`) VALUES (''WireVantaVmFixtureFail'', 3090, ''ServiceExe'', ''--installer fixture-reject'')')
    Invoke-FixtureMsiStatement ('INSERT INTO `InstallExecuteSequence` (`Action`, `Condition`, `Sequence`) VALUES (''WireVantaVmFixtureFail'', ''WIX_UPGRADE_DETECTED AND NOT Installed'', {0})' -f $oldCommit)

    $summary = $database.SummaryInformation(1)
    try {
        $summary.Property(9) = '{' + [guid]::NewGuid().ToString('D').ToUpperInvariant() + '}'
        [void]$summary.Persist()
    }
    finally {
        [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($summary)
    }
    [void]$database.Commit()
}
finally {
    [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($database)
    [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($installer)
}

$hash = (Get-FileHash -LiteralPath $testPackage).Hash
if ($hash -ceq $sourceHash -or (Get-FileHash -LiteralPath $msi).Hash -cne $sourceHash) { throw 'The isolated rollback fixture or original candidate is inconsistent.' }
"$hash  $(Split-Path -Leaf $testPackage)" | Set-Content -LiteralPath (Join-Path $fixture.FullName 'SHA256SUMS.txt') -Encoding Ascii
"$sourceHash  $(Split-Path -Leaf $msi)" | Set-Content -LiteralPath (Join-Path $fixture.FullName 'SOURCE-SHA256.txt') -Encoding Ascii
Write-Output "Rollback fixture: $testPackage"
