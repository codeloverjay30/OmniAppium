#Requires -Version 7.2
[CmdletBinding()]
param(
    [string]$Python = 'python',
    [switch]$UseExistingPython,
    [string]$SourceDirectory
)
. "$PSScriptRoot/OcrBridge.Common.ps1"

if (Test-Path -LiteralPath $local) {
    Assert-OcrConfig
    return
}
$template = Get-Content "$root/OmniAppiumDemo/ocr.environment.config.json5" -Raw | ConvertFrom-Json
if ($template.Python.Executable -ne 'C:/path/to/python.exe' -or
    $template.Python.BridgeScript -ne "C:/path/to/$entry") {
    throw 'Existing manual OCR configuration detected. Back it up and restore the template before installing.'
}
$exe = (Get-Command $Python -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
Assert-OcrPython $exe -RuntimeOnly

if (!(Test-Path -LiteralPath $bridgeDir)) {
    $stage = Join-Path $root ".ocr/stage-$([guid]::NewGuid())"
    [IO.Directory]::CreateDirectory($stage) | Out-Null
    foreach ($name in $entry, $helper) {
        $dest = Join-Path $stage $name
        if ($SourceDirectory) {
            Copy-Item -LiteralPath (Join-Path $SourceDirectory $name) -Destination $dest
        } else {
            $url = "https://raw.githubusercontent.com/codeloverjay30/OCRUtilityServices/$($manifest.commit)/python/$name"
            Invoke-WebRequest -Uri $url -OutFile $dest -TimeoutSec 60 -MaximumRedirection 0
        }
    }
    Assert-BridgeFiles $stage
    [IO.Directory]::Move($stage, $bridgeDir)
}
Assert-BridgeFiles $bridgeDir
if (!$UseExistingPython) {
    $venv = Join-Path $root '.ocr/venv'
    $venvPython = Join-Path $venv 'Scripts/python.exe'
    if (!(Test-Path -LiteralPath $venvPython)) {
        & $exe -I -m venv $venv
        if ($LASTEXITCODE) { throw 'Cannot create .ocr/venv.' }
    }
    $exe = $venvPython
    Assert-OcrPython $exe -RuntimeOnly
    $deps = foreach ($pkg in $manifest.packages.Keys) { "$pkg==$($manifest.packages[$pkg])" }
    & $exe -I -m pip install --only-binary=:all: @deps
    if ($LASTEXITCODE) { throw 'OCR package installation failed.' }
}
Assert-OcrPython $exe
$config = @{ Python = @{ Executable = $exe; BridgeScript = (Join-Path $bridgeDir $entry) } }
$config | ConvertTo-Json | Out-File -LiteralPath $local -Encoding utf8NoBOM -NoClobber
"PASS installed OCR Bridge $($manifest.version). Rebuild the Demo to copy local settings."
