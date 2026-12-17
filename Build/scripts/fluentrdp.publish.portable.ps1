# Build a self-contained, extract-and-run RDPocket package.
# The portable.txt marker makes the app keep all generated files in RDPocketData
# next to RDPocket.exe instead of %AppData%.

param (
  [string]$publishFolder = "out-portable",
  [string]$output
)

$root = (Resolve-Path (Join-Path $PSScriptRoot "../..")).Path
Push-Location $root

$versionProps = Join-Path $root "Build/targets/version.props"
[xml]$props = Get-Content $versionProps
$publicVersion = $props.Project.PropertyGroup.PublicVersion | Where-Object { $_ } | Select-Object -First 1
$buildNumber = $props.Project.PropertyGroup.BuildNumber | Where-Object { $_ } | Select-Object -First 1
if (-not $publicVersion -or -not $buildNumber) {
  Write-Host -ForegroundColor Red "Cannot read PublicVersion / BuildNumber from $versionProps"
  exit 1
}
$fullVersion = "$publicVersion.$buildNumber"

if (-not $output) { $output = "RDPocket-$publicVersion-Portable.zip" }

$publishPath = if ([IO.Path]::IsPathRooted($publishFolder)) { $publishFolder } else { Join-Path $root $publishFolder }
$outputPath = if ([IO.Path]::IsPathRooted($output)) { $output } else { Join-Path $root $output }

Write-Host -ForegroundColor Green "Building portable RDPocket $publicVersion (internal build $buildNumber)"

& dotnet publish FluentRDP --configuration Release --framework net10.0-windows --self-contained --runtime win-x64 --output $publishPath --nologo -v:q
if (-not $?) { exit $LASTEXITCODE }

$marker = Join-Path $publishPath "portable.txt"
Set-Content -Path $marker -Encoding ASCII -Value @(
  "RDPocket portable mode marker. Do not delete this file.",
  "All connections, passwords, window state and language settings are stored",
  "in the RDPocketData folder next to this file."
)

Compress-Archive -Path (Join-Path $publishPath "*") -DestinationPath $outputPath -Force
if (-not $?) { exit 1 }

Write-Host -ForegroundColor Green "Portable package created: $outputPath"
Pop-Location
