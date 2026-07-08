$ErrorActionPreference = 'Stop'

$root = Resolve-Path (Join-Path $PSScriptRoot '..')
$env:DOTNET_ROOT = Join-Path $root '.dotnet'
$env:DOTNET_CLI_HOME = Join-Path $root '.dotnet-cli-home'
$env:NUGET_PACKAGES = Join-Path $root '.nuget\packages'
$env:APPDATA = Join-Path $root '.appdata'
$env:LOCALAPPDATA = Join-Path $root '.localappdata'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
$env:DOTNET_NOLOGO = '1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"

& (Join-Path $env:DOTNET_ROOT 'dotnet.exe') run --project (Join-Path $root 'src\ScreenTranslator.App\ScreenTranslator.App.csproj') --configfile (Join-Path $root 'NuGet.Config')
