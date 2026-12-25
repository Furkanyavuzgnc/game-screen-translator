# Builds the single-file program: yayin\EkranCeviri.exe
# Uses the portable SDK in .tools if present, otherwise the installed .NET 10 SDK.
$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$dotnet = "$PSScriptRoot\.tools\dotnet\dotnet.exe"
if (Test-Path $dotnet) { $env:NUGET_PACKAGES = "$PSScriptRoot\.tools\nuget" } else { $dotnet = 'dotnet' }
& $dotnet publish "$PSScriptRoot\EkranCeviri" -c Release -o "$PSScriptRoot\yayin"
exit $LASTEXITCODE
