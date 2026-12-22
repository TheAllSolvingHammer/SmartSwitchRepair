param(
    [Parameter(Mandatory)][string]$Destination
)

$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '..'
$assets = [IO.File]::ReadAllText((Resolve-Path (Join-Path $root 'src\SmartSwitchRepair.App\obj\project.assets.json'))) | ConvertFrom-Json
$mit = [IO.File]::ReadAllText((Resolve-Path (Join-Path $root 'LICENSE')))
$notices = [ordered]@{}
$extraFiles = New-Object Collections.ArrayList
$extraFiles.AddRange(@(Get-ChildItem (Join-Path $PSScriptRoot 'notices') -File))

function Get-PackageFolder([string]$path) {
    foreach ($folder in $assets.packageFolders.PSObject.Properties.Name) {
        $found = Join-Path $folder $path
        if (Test-Path $found) { return $found }
    }

    throw "Package folder not found: $path"
}

function Add-Notice([string]$name, [string]$text) {
    $key = $text.Replace("`r`n", "`n").Trim()
    if (-not $notices.Contains($key)) { $notices[$key] = @() }
    $notices[$key] += $name
}

function Add-Package([string]$name, [string]$path) {
    $folder = Get-PackageFolder $path
    $files = @(Get-ChildItem $folder -File | Where-Object Name -Match 'licen[sc]e|notice')

    foreach ($file in @($extraFiles | Where-Object BaseName -EQ $name.Replace(' ', '-'))) {
        Add-Notice $name ([IO.File]::ReadAllText($file.FullName))
        $extraFiles.Remove($file)
    }

    foreach ($file in $files) {
        Add-Notice $name ([IO.File]::ReadAllText($file.FullName))
    }

    if ($files.Name -match 'licen[sc]e') { return }

    $nuspec = New-Object Xml.XmlDocument
    $nuspec.Load((Get-ChildItem $folder -Filter *.nuspec).FullName)
    $details = $nuspec.package.metadata

    if ($details.license.InnerText -ne 'MIT') { throw "No licence text for $name" }

    $copyright = "$($details.copyright)"
    if ($copyright -notmatch '^Copyright') { $copyright = "Copyright (c) $copyright" }
    Add-Notice $name ($mit -replace '(?m)^Copyright.*?(?=\r?$)', $copyright.Replace('$', '$$'))
}

$target = $assets.targets.PSObject.Properties['net10.0/win-x64'].Value

foreach ($package in $target.PSObject.Properties) {
    $parts = @($package.Value.runtime, $package.Value.native) | Where-Object { $_ } | ForEach-Object { $_.PSObject.Properties.Name }

    if ($package.Value.type -eq 'package' -and ($parts -notmatch '_\._$')) {
        Add-Package $package.Name.Replace('/', ' ') $assets.libraries.PSObject.Properties[$package.Name].Value.path
    }
}

$runtime = $assets.project.frameworks.'net10.0'.downloadDependencies | Where-Object name -EQ 'Microsoft.NETCore.App.Runtime.win-x64'
$runtimeVersion = $runtime.version.Trim('[', ']').Split(',')[0]
Add-Package ".NET runtime $runtimeVersion" "$($runtime.name.ToLowerInvariant())/$runtimeVersion"

if ($extraFiles.Count -gt 0) { throw "No bundled package matches: $($extraFiles.Name -join ', ')" }

$line = '=' * 78
$sections = foreach ($text in $notices.Keys) { "$line`n$($notices[$text] -join "`n")`n$line`n`n$text`n" }
$intro = "SmartSwitchRepair includes the software listed below, under these licences.`n"
[IO.File]::WriteAllText($Destination, "$intro`n$($sections -join "`n")", (New-Object Text.UTF8Encoding $true))
