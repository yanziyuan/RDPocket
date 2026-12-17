# Ensure unsigned powershell script execution is allowed: Set-ExecutionPolicy -ExecutionPolicy RemoteSigned

param (
  [Parameter(Mandatory=$false)][String]$runtime,
  [Parameter(Mandatory=$false)][String]$publishFolder
)

# Version is owned by Build/targets/version.props:
#   PublicVersion  - shown to users (e.g. 1.1.1), passed to MSI as ProductVersion
#   BuildNumber    - internal build, bump manually before every build; only the
#                    MSI ProductCode changes, so upgrades work without uninstalling.
. $PSScriptRoot/_core.ps1

Push-Location $PSScriptRoot/../..

$versionProps = Join-Path (Get-Location) "Build/targets/version.props"
[xml]$props = Get-Content $versionProps
$publicVersion = $props.Project.PropertyGroup.PublicVersion | Where-Object { $_ } | Select-Object -First 1
$buildNumber = $props.Project.PropertyGroup.BuildNumber | Where-Object { $_ } | Select-Object -First 1
if (-not $publicVersion -or -not $buildNumber) {
    Write-Host -ForegroundColor Red "Cannot read PublicVersion / BuildNumber from $versionProps"
    exit 1
}
$fullVersion = "$publicVersion.$buildNumber"

Write-Host -ForegroundColor Green "Building RDPocket $publicVersion (internal build $buildNumber)"

$framework = "net10.0-windows"

$publishArgs = @("FluentRDP", "--configuration", "Release", "--framework", $framework, "--nologo", "-v:q")
if ($runtime) {
    $publishArgs += @("--self-contained", "--runtime", $runtime)
}
if (-not $publishFolder) {
    $publishFolder = if ($runtime) { "out-msi-$runtime" } else { "out-msi-standard" }
}
$publishArgs += @("--output", $publishFolder)

& dotnet publish @publishArgs
if (-not $?) { exit $LASTEXITCODE }

& dotnet build FluentRDP.Installer --configuration Release -p:WixSharpBuild=false --nologo -v:q
if (-not $?) { exit $LASTEXITCODE }

$installerExe = Join-Path (Get-Location) "FluentRDP.Installer/bin/Release/net48/FluentRDP.Installer.exe"
$msiOutputPath = "$publishFolder.msi"
& $installerExe -version $fullVersion -publish-folder $publishFolder -output $msiOutputPath
if (-not $?) { exit $LASTEXITCODE }

Write-Host -ForegroundColor Green "MSI created: $msiOutputPath"

Pop-Location
