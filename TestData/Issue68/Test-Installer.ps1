#Requires -Version 7.2
# Uses local, verified Bridge files and an existing Python environment. No device or download.
param([Parameter(Mandatory)][string]$Python, [Parameter(Mandatory)][string]$SourceDirectory)
$ErrorActionPreference = 'Stop'
$repo = Split-Path (Split-Path $PSScriptRoot)
$work = Join-Path ([IO.Path]::GetTempPath()) "ocr install $([guid]::NewGuid())"
function Expect-Rejection([scriptblock]$Action, [string]$Pattern) {
    try { & $Action } catch {
        if ($_.Exception.Message -notmatch $Pattern) { throw }
        "PASS rejected $Pattern"
        return
    }
    throw "Expected failure: $Pattern"
}
foreach ($file in 'scripts/Install-OcrBridge.ps1','scripts/OcrBridge.Common.ps1',
        'scripts/Test-OcrEnvironment.ps1','tools/OCR/bridge.manifest.json',
        'OmniAppiumDemo/ocr.environment.config.json5') {
    $dest = Join-Path $work $file
    [IO.Directory]::CreateDirectory((Split-Path $dest)) | Out-Null
    Copy-Item -LiteralPath "$repo/$file" -Destination $dest
}
$install = "$work/scripts/Install-OcrBridge.ps1"
$config = "$work/OmniAppiumDemo/ocr.environment.local.json5"
$manifestFile = "$work/tools/OCR/bridge.manifest.json"
$spec = Get-Content $manifestFile -Raw | ConvertFrom-Json -AsHashtable
$arguments = @{ Python=$Python; SourceDirectory=$SourceDirectory; UseExistingPython=$true }
$spec.files['issue59_paddleocr_bridge_rescan.py'] = '0' * 64
$spec | ConvertTo-Json | Set-Content $manifestFile
Expect-Rejection { & $install @arguments } 'SHA256 mismatch'
if (Test-Path $config) { throw 'Failed installation wrote a configuration' }
Copy-Item "$repo/tools/OCR/bridge.manifest.json" $manifestFile
& $install @arguments
$before = Get-FileHash $config
& $install @arguments
if ((Get-FileHash $config).Hash -ne $before.Hash) { throw 'Reinstall changed local settings' }
'PASS preserved settings'
$spec = Get-Content $manifestFile -Raw | ConvertFrom-Json -AsHashtable
$spec.packages.numpy = '0.0.0'
$spec | ConvertTo-Json | Set-Content $manifestFile
Expect-Rejection { & "$work/scripts/Test-OcrEnvironment.ps1" } 'dependency check failed'
Copy-Item "$repo/tools/OCR/bridge.manifest.json" $manifestFile
Add-Content "$work/.ocr/$($spec.commit)/verify_issue59_adaptive_text_segmentation.py" '# modified'
Expect-Rejection { & $install @arguments } 'SHA256 mismatch'
"PASS installer regression. Evidence: $work"
