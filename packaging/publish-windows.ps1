param(
    [string]$Output = (Join-Path $PSScriptRoot '..\artifacts')
)

$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '..'
$project = Join-Path $root 'src\SmartSwitchRepair.App\SmartSwitchRepair.App.csproj'
$version = ([xml](Get-Content (Join-Path $root 'Directory.Build.props'))).SelectSingleNode('//Version').InnerText
$build = Join-Path $Output 'win-x64'
$zip = Join-Path $Output "SmartSwitchRepair-$version-win-x64.zip"

dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o $build
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

& "$env:SystemRoot\System32\tar.exe" -a -c -f $zip -C $build SmartSwitchRepair.exe
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
Set-Content -Path "$zip.sha256" -Value "$hash  $(Split-Path $zip -Leaf)" -Encoding ascii
Write-Output $zip
