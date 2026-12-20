[CmdletBinding()]
param(
    [string] $Release = 'artifacts/releases/1.0.0',
    [ValidatePattern('^\d+\.\d+\.\d+$')][string] $ProductVersion = '1.0.0',
    [switch] $RequireStartMenuIcon
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath $Release).Path
$expected = @("WireVanta-$ProductVersion-win-x64.msi", "WireVanta-Setup-$ProductVersion-win-x64.exe",
    'WireVanta.Desktop.exe', 'WireVanta.Service.exe', 'release-notes.md', 'THIRD-PARTY-NOTICES.md', 'sbom/wirevanta.cdx.json')
$seen = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach ($line in Get-Content -LiteralPath (Join-Path $root 'SHA256SUMS.txt')) {
    if ($line -cnotmatch '^([A-F0-9]{64})  (.+)$') { throw 'Malformed release hash manifest.' }
    $hash, $name = $Matches[1], $Matches[2]
    if ($name -cnotin $expected -or !$seen.Add($name)) { throw 'Unexpected entry in release hash manifest.' }
    if ((Get-FileHash -LiteralPath (Join-Path $root $name)).Hash -ne $hash) { throw "SHA-256 mismatch for $name." }
}
if ($seen.Count -ne $expected.Count) { throw 'Incomplete release hash manifest.' }

$installer = New-Object -ComObject WindowsInstaller.Installer
$database = $installer.OpenDatabase((Join-Path $root $expected[0]), 0)

function Read-WireVantaMsiRows {
    param([string] $Query, [int] $Count)

    $view = $database.OpenView($Query)
    try {
        [void]$view.Execute()
        while ($record = $view.Fetch()) {
            try {
                (1..$Count | ForEach-Object { $record.StringData($_) }) -join '|'
            }
            finally {
                [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($record)
            }
        }
    }
    finally {
        [void]$view.Close()
        [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($view)
    }
}

try {
    $identities = Read-WireVantaMsiRows 'SELECT `Property`, `Value` FROM `Property`' 2
    $productCodes = @{ '1.0.0' = '{E0AFDF75-96FC-4960-8C1B-0B56EB77CFC6}'; '1.1.0' = '{A186B0AC-0BB2-4233-8A18-F846F64AA431}'; '1.1.1' = '{DA9508D6-97CF-4BD2-B51C-6227FAE72FCA}' }
    $productCode = $productCodes[$ProductVersion]
    if (!$productCode) { throw 'The release requires a registered product identity.' }
    foreach ($required in @("ProductVersion|$ProductVersion", 'ProductLanguage|1033',
            "ProductCode|$productCode", 'UpgradeCode|{92BC3E60-871B-467B-8774-E70762310A2E}', 'ALLUSERS|1')) {
        if ($required -notin $identities) { throw "MSI identity missing: $required" }
    }
    $service = Read-WireVantaMsiRows 'SELECT `Name`, `StartName` FROM `ServiceInstall`' 2
    if ($service -cne 'WireVanta|NT AUTHORITY\LocalService') { throw 'Unexpected SCM service identity.' }
    $streams = @(Read-WireVantaMsiRows 'SELECT `Name` FROM `_Storages`' 1)
    if ('1031' -notin $streams -or '1055' -notin $streams) { throw 'Missing embedded MSI locale.' }
    $files = Read-WireVantaMsiRows 'SELECT `File` FROM `File`' 1
    if ('DesktopExe' -notin $files -or 'ServiceExe' -notin $files) { throw 'Missing installed executable.' }
    if ($RequireStartMenuIcon) {
        $shortcut = Read-WireVantaMsiRows 'SELECT `Directory_`, `Component_`, `Target`, `Icon_`, `IconIndex` FROM `Shortcut` WHERE `Shortcut` = ''StartWireVanta''' 5
        $icon = Read-WireVantaMsiRows 'SELECT `Name` FROM `Icon` WHERE `Name` = ''WireVantaStart.exe''' 1
        if ($shortcut -cne 'ProgramMenuFolder|DesktopExecutable|WireVanta|WireVantaStart.exe|0' -or $icon -cne 'WireVantaStart.exe') {
            throw 'The advertised Start menu shortcut must select the embedded WireVanta EXE icon at index 0.'
        }
    }
    if ($files -match '(?i)(rollback.test|wirevanta.acceptance|wirevanta.uninstall)') {
        throw 'Found a lab fixture or temporary cleanup tool in the installed file table.'
    }
    $versions = Read-WireVantaMsiRows 'SELECT `File`, `Version` FROM `File`' 2
    if ("DesktopExe|$ProductVersion.1" -notin $versions -or "ServiceExe|$ProductVersion.1" -notin $versions) {
        throw 'The installed executable version must supersede the RC shared component file version.'
    }
    $binaryKeys = Read-WireVantaMsiRows 'SELECT `Name` FROM `Binary`' 1
    if ('OwnedResourceCleanup' -notin $binaryKeys) { throw 'Missing embedded uninstall helper.' }
    $custom = Read-WireVantaMsiRows 'SELECT `Action`, `Type`, `Source`, `Target` FROM `CustomAction`' 4
    if ($custom -match '(?i)(FixtureFail|fixture-reject|ROLLBACK-TEST)' -or
        'CommitKeepData|3586|OwnedResourceCleanup|keep' -notin $custom -or
        'CommitPurgeData|3586|OwnedResourceCleanup|purge' -notin $custom) {
        throw 'Unexpected uninstall custom action or acceptance fixture in the release MSI.'
    }
    if ('SetWireVantaServiceRecovery|3106|System64Folder|"[System64Folder]sc.exe" failure WireVanta reset= 86400 actions= restart/5000/restart/30000/restart/60000' -notin $custom) {
        throw 'The service must be restarted by SCM after a crash.'
    }

    $actions = @{}
    $conditions = @{}
    foreach ($row in Read-WireVantaMsiRows 'SELECT `Action`, `Sequence`, `Condition` FROM `InstallExecuteSequence`' 3) {
        $action, $order, $condition = $row.Split('|', 3)
        $actions[$action] = [int]$order
        $conditions[$action] = $condition
    }
    $previous = 0
    foreach ($action in @('InstallInitialize', 'StopServices', 'InstallFiles', 'InstallServices',
            'CheckServiceStorage', 'RestoreUpgradeDatabase', 'CaptureUpgradeDatabase', 'SetWireVantaServiceSid',
            'SetWireVantaServiceRecovery', 'StartServices', 'CheckServiceHealth', 'CommitUpgradeDatabase', 'InstallExecute', 'RemoveExistingProducts', 'InstallFinalize')) {
        $order = $actions[$action]
        if ($null -eq $order -or $order -le $previous) { throw "Unsafe MSI action order at $action." }
        $previous = $order
    }
    if ($actions['CheckOwnedService'] -ge $actions['StopServices'] -or
        $actions['CommitKeepData'] -le $actions['RemoveFiles'] -or $actions['CommitPurgeData'] -le $actions['RemoveFiles'] -or
        $conditions['CommitKeepData'] -cne 'Installed AND REMOVE = "ALL" AND NOT UPGRADINGPRODUCTCODE AND WVPURGE <> "1"' -or
        $conditions['CommitPurgeData'] -cne 'Installed AND REMOVE = "ALL" AND NOT UPGRADINGPRODUCTCODE AND WVPURGE = "1"') {
        throw 'Unexpected ownership verification or data removal condition.'
    }
}
finally {
    [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($database)
    [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($installer)
}

$sbom = Get-Content -LiteralPath (Join-Path $root 'sbom/wirevanta.cdx.json') -Raw | ConvertFrom-Json
$refs = @($sbom.metadata.component.'bom-ref') + @($sbom.components | ForEach-Object { $_.'bom-ref' })
if ($sbom.bomFormat -ne 'CycloneDX' -or $sbom.metadata.component.version -ne $ProductVersion -or
    @($refs | Sort-Object -Unique).Count -ne $refs.Count) { throw 'Invalid release SBOM identity.' }
foreach ($relation in $sbom.dependencies) {
    if ($relation.ref -notin $refs -or @($relation.dependsOn | Where-Object { $_ -notin $refs }).Count) {
        throw 'Unresolved SBOM dependency reference.'
    }
}
Write-Output "Release package metadata PASS ($($seen.Count) files, $($sbom.components.Count) SBOM components)."
