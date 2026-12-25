#Requires -Version 7.2
param([switch]$Grounding, [switch]$Offline)
. "$PSScriptRoot/OcrBridge.Common.ps1"
Assert-OcrConfig
$exePath = (Get-Content -LiteralPath $local -Raw | ConvertFrom-Json).Python.Executable
if ($Offline) {
    $cache = $env:PADDLE_PDX_CACHE_HOME ?? (Join-Path $HOME '.paddlex')
    foreach ($model in ($env:ISSUE59_DET_MODEL ?? 'PP-OCRv6_medium_det'), ($env:ISSUE59_REC_MODEL ?? 'PP-OCRv6_medium_rec')) {
        foreach ($file in 'inference.yml','inference.pdiparams','inference.json') {
            if (!(Test-Path -LiteralPath "$cache/official_models/$model/$file" -PathType Leaf)) {
                throw "Missing cached model file $model/$file. Run once online without -Offline."
            }
        }
    }
}
if (!$Grounding) {
    & $exePath -I "$root/tools/OCR/check_bridge.py" $local "$root/TestData/Issue59/01-baseline/original.png"
    if ($LASTEXITCODE) { throw 'OCR image check failed.' }
    return
}
$project = 'OmniAppium.EngineUtilityServices.Tests'
$exe = "$root/$project/bin/Release/net10.0-windows10.0.19041.0/$project.exe"
$method = "$project.Services.Grounding.Issue65TrustedClickConfidenceTests.Existing_image_runs_python_provenance_through_json_provider_and_trusted_click"
$result = Join-Path $root ".ocr/test-$([guid]::NewGuid()).xml"
$old = $env:PADDLE_PDX_DISABLE_MODEL_SOURCE_CHECK
try {
    $env:PADDLE_PDX_DISABLE_MODEL_SOURCE_CHECK = 'True'
    & $exe -method $method -xml $result -noColor
    if ($LASTEXITCODE) { throw "OCR test failed. See $result" }
    $tests = @(([xml](Get-Content -LiteralPath $result -Raw)).assemblies.assembly.collection.test)
    if ($tests.Count -ne 1 -or $tests[0].result -ne 'Pass') { throw "Expected one passing test. See $result" }
} finally {
    $env:PADDLE_PDX_DISABLE_MODEL_SOURCE_CHECK = $old
}
"PASS OCR, provenance and grounding. See $result"
