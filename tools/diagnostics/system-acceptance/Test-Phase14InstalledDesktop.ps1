[CmdletBinding()]
param([Parameter(Mandatory)][string] $Work)

$ErrorActionPreference = 'Stop'
if ($env:COMPUTERNAME -ne 'WireVanta-Test' -or [Diagnostics.Process]::GetCurrentProcess().SessionId -eq 0) {
    throw 'Installed Desktop acceptance requires the interactive WireVanta-Test guest.'
}
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$scope = [Windows.Automation.TreeScope]::Descendants
$nameProperty = [Windows.Automation.AutomationElement]::NameProperty
$typeProperty = [Windows.Automation.AutomationElement]::ControlTypeProperty
$desktop = Join-Path ([Environment]::GetFolderPath('ProgramFiles')) 'WireVanta/Desktop/WireVanta.Desktop.exe'
$shell = Join-Path $Work 'desktop-shell.txt'
$app = Start-Process -FilePath $desktop -ArgumentList "--phase13-shell-report `"$shell`" 0" -PassThru

function Wait-ForElement($Root, [string] $Name, $Type) {
    $condition = [Windows.Automation.PropertyCondition]::new($nameProperty, $Name)
    if ($Type) {
        $condition = [Windows.Automation.AndCondition]::new($condition,
            [Windows.Automation.PropertyCondition]::new($typeProperty, $Type))
    }
    $deadline = [Diagnostics.Stopwatch]::StartNew()
    do {
        $item = $Root.FindFirst($scope, $condition)
        if ($item) { return $item }
        Start-Sleep -Milliseconds 200
    } while ($deadline.Elapsed.TotalSeconds -lt 20)
    throw "Installed Desktop element unavailable: $Name"
}

function Select-Option([string] $Label, [string] $Option) {
    $combo = Wait-ForElement $window $Label ([Windows.Automation.ControlType]::ComboBox)
    $expand = $combo.GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern)
    $expand.Expand()
    $matchName = [Windows.Automation.PropertyCondition]::new($nameProperty, $Option)
    $sameRenderer = [Windows.Automation.PropertyCondition]::new(
        [Windows.Automation.AutomationElement]::ProcessIdProperty, $combo.Current.ProcessId)
    $popupOption = [Windows.Automation.AndCondition]::new($matchName, $sameRenderer)
    $timer = [Diagnostics.Stopwatch]::StartNew()
    do {
        $items = @($combo.FindAll($scope, $matchName)) +
            @([Windows.Automation.AutomationElement]::RootElement.FindAll($scope, $popupOption))
        foreach ($item in $items) {
            $selector = $null
            if ($item.TryGetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern, [ref]$selector)) {
                $selector.Select()
                if ($expand.Current.ExpandCollapseState -eq [Windows.Automation.ExpandCollapseState]::Expanded) { $expand.Collapse() }
                return
            }
        }
        Start-Sleep -Milliseconds 200
    } while ($timer.Elapsed.TotalSeconds -lt 10)
    if ($expand.Current.ExpandCollapseState -eq [Windows.Automation.ExpandCollapseState]::Expanded) { $expand.Collapse() }
    throw "Installed Desktop option is unavailable through Windows accessibility: $Label/$Option"
}

try {
    $timer = [Diagnostics.Stopwatch]::StartNew()
    do {
        $app.Refresh()
        if ($app.HasExited) { throw 'The installed Desktop process exited during startup.' }
        if ($app.MainWindowHandle -ne [IntPtr]::Zero -and (Test-Path -LiteralPath $shell) -and
            (Select-String -LiteralPath $shell -SimpleMatch ' WebViewReady initialized=True')) { break }
        Start-Sleep -Milliseconds 250
    } while ($timer.Elapsed.TotalSeconds -lt 30)
    if ($app.MainWindowHandle -eq [IntPtr]::Zero -or !(Select-String -LiteralPath $shell -SimpleMatch ' WebViewReady initialized=True')) {
        throw 'The installed Desktop did not initialize WebView2.'
    }
    Write-Output 'PASS installed Desktop started with WebView2 and an isolated profile'
    $window = [Windows.Automation.AutomationElement]::FromHandle($app.MainWindowHandle)
    $settings = Wait-ForElement $window 'Settings' ([Windows.Automation.ControlType]::Hyperlink)
    $settings.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
    [void](Wait-ForElement $window 'Appearance')
    foreach ($theme in 'Light', 'System', 'Dark') {
        Select-Option 'Theme' $theme
        $choice = Wait-ForElement $window 'Theme' ([Windows.Automation.ControlType]::ComboBox)
        $selected = $choice.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).Current.Value
        if ($selected -cne $theme) { throw "Installed Desktop did not select theme $theme." }
        Write-Output "PASS installed Desktop theme selection $theme"
    }
    Select-Option 'Language' 'Deutsch'
    [void](Wait-ForElement $window 'Darstellung')
    Write-Output 'PASS installed Desktop displayed German settings'
    Select-Option 'Sprache' ('T' + [char]0xfc + 'rk' + [char]0xe7 + 'e')
    [void](Wait-ForElement $window ('G' + [char]0xf6 + 'r' + [char]0xfc + 'n' + [char]0xfc + 'm'))
    Write-Output 'PASS installed Desktop displayed Turkish settings'
    Select-Option 'Dil' 'English'
    [void](Wait-ForElement $window 'Appearance')
    Write-Output 'PASS installed Desktop displayed English settings'
    if (!$app.CloseMainWindow() -or !$app.WaitForExit(15000) -or $app.ExitCode -ne 0) {
        throw 'The installed Desktop did not exit cleanly.'
    }
    Write-Output 'PASS installed Desktop closed normally'
} finally {
    if (!$app.HasExited) {
        [void]$app.CloseMainWindow()
        if (!$app.WaitForExit(5000)) { $app.Kill() }
    }
    $app.Dispose()
}
