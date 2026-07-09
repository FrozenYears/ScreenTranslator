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

$project = Join-Path $root 'src\ScreenTranslator.App\ScreenTranslator.App.csproj'
$output = Join-Path $root 'dist\ScreenTranslator-win-x64'

if (Test-Path -LiteralPath $output) {
    $resolvedOutput = Resolve-Path -LiteralPath $output
    if (-not $resolvedOutput.Path.StartsWith($root.Path, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to clean publish directory outside repository: $($resolvedOutput.Path)"
    }

    Remove-Item -LiteralPath $resolvedOutput.Path -Recurse -Force
}

New-Item -ItemType Directory -Force -Path $output | Out-Null

& (Join-Path $env:DOTNET_ROOT 'dotnet.exe') publish $project `
  --configuration Release `
  --runtime win-x64 `
  --self-contained true `
  --configfile (Join-Path $root 'NuGet.Config') `
  --output $output `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -p:DebugType=None `
  -p:DebugSymbols=false

$publishedAssets = Join-Path $output 'assets'
New-Item -ItemType Directory -Force -Path $publishedAssets | Out-Null
Copy-Item -Path (Join-Path $root 'src\ScreenTranslator.App\assets\*') -Destination $publishedAssets -Force

Write-Host "Packaged executable:"
Write-Host (Join-Path $output 'ScreenTranslator.exe')
