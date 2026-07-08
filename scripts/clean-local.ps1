param(
    [switch] $RemoveSdk
)

$ErrorActionPreference = 'Stop'

$root = Resolve-Path (Join-Path $PSScriptRoot '..')

$targets = @(
    '.artifacts',
    '.appdata',
    '.localappdata',
    '.nuget',
    'src\ScreenTranslator.App\obj'
)

if ($RemoveSdk) {
    $targets += @('.dotnet', '.dotnet-cli-home')
}

foreach ($relativePath in $targets) {
    $target = Join-Path $root $relativePath
    $resolved = Resolve-Path -LiteralPath $target -ErrorAction SilentlyContinue
    if ($null -eq $resolved) {
        continue
    }

    if (-not $resolved.Path.StartsWith($root.Path, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to remove path outside repository: $($resolved.Path)"
    }

    Remove-Item -LiteralPath $resolved.Path -Recurse -Force
    Write-Host "Removed $relativePath"
}
