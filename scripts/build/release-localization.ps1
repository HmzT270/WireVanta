function Add-WireVantaMsiLanguages {
    param([string] $Msi, [string] $LocalizedBuilds, [string] $Wix, [string] $Work)

    $languages = [ordered]@{ '1031' = 'de-de'; '1055' = 'tr-tr' }
    foreach ($entry in $languages.GetEnumerator()) {
        $transform = Join-Path $Work ($entry.Key + '.mst')
        $localized = Join-Path $LocalizedBuilds ($entry.Value + '/' + (Split-Path -Leaf $Msi))
        & $Wix msi transform -acceptEula wix7 -t language $Msi $localized -o $transform
        if ($LASTEXITCODE -or !(Test-Path -LiteralPath $transform -PathType Leaf)) {
            throw "Could not generate MSI transform $($entry.Key)."
        }
    }

    $installer = New-Object -ComObject WindowsInstaller.Installer
    $db = $installer.OpenDatabase($Msi, 1)
    $view = $db.OpenView('SELECT `Name`, `Data` FROM `_Storages`')
    try {
        $view.Execute()
        foreach ($entry in $languages.GetEnumerator()) {
            $record = $installer.CreateRecord(2)
            try {
                $record.StringData(1) = $entry.Key
                $record.SetStream(2, (Join-Path $Work ($entry.Key + '.mst')))
                $view.Modify(3, $record)
            }
            finally {
                [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($record)
            }
        }
        $db.Commit()
        # The source database remains English. Each embedded storage carries the language delta.
        foreach ($language in $languages.Keys) {
            $copy = Join-Path $Work "verify-$language.msi"
            Copy-Item -LiteralPath $Msi -Destination $copy
            $check = $installer.OpenDatabase($copy, 1)
            try {
                # The automation API accepts a transform file. The MSI package resolution is tested in the VM.
                $check.ApplyTransform((Join-Path $Work "$language.mst"), 0)
                $localized = $check.OpenView('SELECT `Value` FROM `Property` WHERE `Property` = ''ProductLanguage''')
                try {
                    $localized.Execute()
                    $row = $localized.Fetch()
                    try {
                        if ($row.StringData(1) -ne $language) { throw "Applied transform language mismatch: $language." }
                    }
                    finally {
                        [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($row)
                    }
                }
                finally {
                    $localized.Close()
                    [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($localized)
                }
            }
            finally {
                [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($check)
            }
        }
    }
    finally {
        $view.Close()
        [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($view)
        [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($db)
        [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($installer)
    }
    & $Wix msi validate -acceptEula wix7 $Msi
    if ($LASTEXITCODE) { throw 'Final multilingual MSI validation failed.' }
}

function Test-WireVantaBundleLanguages {
    param([string] $Bootstrapper)

    [xml]$english = Get-Content -LiteralPath (Join-Path $Bootstrapper 'thm.wxl') -Raw -Encoding UTF8
    $englishKeys = @($english.WixLocalization.String | ForEach-Object { $_.Id } | Sort-Object)
    foreach ($language in '1031', '1055') {
        [xml]$localized = Get-Content -LiteralPath (Join-Path $Bootstrapper "$language/thm.wxl") -Raw -Encoding UTF8
        $localizedKeys = @($localized.WixLocalization.String | ForEach-Object { $_.Id } | Sort-Object)
        if ($localized.WixLocalization.Language -ne $language -or (Compare-Object $englishKeys $localizedKeys)) {
            throw "Missing or unexpected WixStdBA localization keys for $language."
        }
    }
}
