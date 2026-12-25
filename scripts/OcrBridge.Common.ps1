#Requires -Version 7.2
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$manifest = Get-Content "$root/tools/OCR/bridge.manifest.json" -Raw | ConvertFrom-Json -AsHashtable
$entry = 'issue59_paddleocr_bridge_rescan.py'
$helper = 'verify_issue59_adaptive_text_segmentation.py'
$local = "$root/OmniAppiumDemo/ocr.environment.local.json5"
$bridgeDir = Join-Path $root ".ocr/$($manifest.commit)"
if ($manifest.commit -notmatch '^[a-f0-9]{40}$') { throw 'Invalid Bridge commit.' }

function Assert-BridgeFiles([string]$Directory) {
    foreach ($name in $entry, $helper) {
        $path = Join-Path $Directory $name
        if (!(Test-Path -LiteralPath $path -PathType Leaf) -or
            (Get-FileHash -LiteralPath $path).Hash -ne $manifest.files[$name]) {
            throw "Missing file or SHA256 mismatch: $path"
        }
    }
}

function Assert-OcrPython([string]$Executable, [switch]$RuntimeOnly) {
    if (!$IsWindows) { throw 'Requires Windows x64.' }
    & $Executable -I -c "import sys,platform; print(sys.version); sys.exit(0 if sys.version_info[:2]==(3,11) and platform.machine()=='AMD64' and sys.maxsize>2**32 else 1)"
    if ($LASTEXITCODE) { throw 'Expected Python 3.11 x64.' }
    if ($RuntimeOnly) { return }
    $check = @"
import importlib.metadata as md, json, sys
packages = json.loads(open(sys.argv[1], encoding="utf-8").read())["packages"]
for package, expected in packages.items():
    actual = md.version(package)
    if actual != expected:
        sys.exit(f'{package}: expected {expected}, got {actual}')
    print(package, actual)
"@
    $manifestJson = Join-Path $root 'tools/OCR/bridge.manifest.json'
    & $Executable -I -c $check $manifestJson
    if ($LASTEXITCODE) { throw 'OCR dependency check failed. Check tools/OCR/bridge.manifest.json.' }
}

function Assert-OcrConfig {
    $options = (Get-Content -LiteralPath $local -Raw | ConvertFrom-Json).Python
    if (![IO.Path]::IsPathFullyQualified($options.Executable) -or
        !(Test-Path -LiteralPath $options.Executable -PathType Leaf) -or
        ![IO.Path]::IsPathFullyQualified($options.BridgeScript)) {
        throw "Unexpected local OCR configuration. Review $local before reinstalling."
    }
    Assert-BridgeFiles $bridgeDir
    Assert-OcrPython $options.Executable
    # Windows may spell the same directory using its 8.3 alias.
    & $options.Executable -I -c "import os,sys; sys.exit(0 if os.path.samefile(*sys.argv[1:]) else 1)" $options.BridgeScript (Join-Path $bridgeDir $entry)
    if ($LASTEXITCODE) { throw "Bridge path does not match the verified installation in $bridgeDir." }
    "PASS OCR Bridge $($manifest.version) and Python environment"
}
