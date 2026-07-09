param(
    [string[]] $Languages = @('eng', 'kor', 'chi_sim')
)

$ErrorActionPreference = 'Stop'

$root = Resolve-Path (Join-Path $PSScriptRoot '..')
$tessdata = Join-Path $root 'tessdata'
New-Item -ItemType Directory -Force -Path $tessdata | Out-Null

foreach ($language in $Languages) {
    $file = Join-Path $tessdata "$language.traineddata"
    if (Test-Path -LiteralPath $file) {
        Write-Host "Exists $language.traineddata"
        continue
    }

    $url = "https://github.com/tesseract-ocr/tessdata_fast/raw/main/$language.traineddata"
    Write-Host "Downloading $language.traineddata"
    Invoke-WebRequest -Uri $url -OutFile $file
}
