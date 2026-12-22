param(
    [string]$Output = (Join-Path $PSScriptRoot '..\artifacts')
)

$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '..'
$version = ([xml](Get-Content (Join-Path $root 'Directory.Build.props'))).SelectSingleNode('//Version').InnerText
$build = Join-Path $Output 'win-x64'
$zip = Join-Path $Output "SmartSwitchRepair-$version-win-x64.zip"
$files = 'SmartSwitchRepair.exe', 'ssrepair.exe', 'LICENSE.txt', 'THIRD-PARTY-NOTICES.txt'

if (Test-Path $build) { Remove-Item $build -Recurse }

foreach ($name in 'App', 'Cli') {
    $project = Join-Path $root "src\SmartSwitchRepair.$name\SmartSwitchRepair.$name.csproj"
    dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -p:ContinuousIntegrationBuild=true -o $build
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

Copy-Item (Join-Path $root 'LICENSE') (Join-Path $build 'LICENSE.txt')
& (Join-Path $PSScriptRoot 'write-notices.ps1') -Destination (Join-Path $build 'THIRD-PARTY-NOTICES.txt')

& "$env:SystemRoot\System32\tar.exe" -a -c -f $zip -C $build $files
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText("$(Resolve-Path $zip).sha256", "$hash  $(Split-Path $zip -Leaf)`n")
Write-Output $zip
