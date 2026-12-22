# Run the Issue #59 regional OCR regression using the shared OCR configuration.
$repoRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..') -ErrorAction Stop).Path
Push-Location -LiteralPath $repoRoot
try {
    $project = '.\OmniAppiumDemo\OmniAppiumDemo.csproj'
    $image = (Resolve-Path -LiteralPath '.\TestData\Issue59\01-baseline\original2.jpg' -ErrorAction Stop).Path
    $config = Get-Content -LiteralPath '.\OmniAppiumDemo\ocr.config.json5' -Raw -ErrorAction Stop | ConvertFrom-Json -ErrorAction Stop
    $environment = Get-Content -LiteralPath '.\OmniAppiumDemo\ocr.environment.config.json5' -Raw -ErrorAction Stop | ConvertFrom-Json -ErrorAction Stop

    if ($config.Provider -ne 'Python' -or $config.Python.EnableRegionRescan -isnot [bool] -or -not $config.Python.EnableRegionRescan) {
        throw 'Regional OCR regression requires Provider=Python and Python.EnableRegionRescan=true.'
    }
    if ([string]::IsNullOrWhiteSpace($environment.Python.BridgeScript) -or
        [System.IO.Path]::GetFileName($environment.Python.BridgeScript) -ne 'issue59_paddleocr_bridge_rescan.py' -or
        -not (Test-Path -LiteralPath $environment.Python.BridgeScript -PathType Leaf)) {
        throw 'Configure the existing Rescan Bridge in ocr.environment.config.json5 before running this regression.'
    }

    # Refresh the output configuration files before using --no-build.
    dotnet build $project -c Debug --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'Issue #59 regional OCR regression build failed.' }

    dotnet run -c Debug --no-build --project $project -- --issue59-ocr-smoke $image 645 904 846 953 '三國巔峰戰' 617 904 851 953
    $labelExit = $LASTEXITCODE
    dotnet run -c Debug --no-build --project $project -- --issue59-ocr-smoke $image 665 949 822 983 '00:22:08' 639 898 846 983
    $countdownExit = $LASTEXITCODE
    Write-Host "Label exit code: $labelExit | Countdown exit code: $countdownExit"
    if ($labelExit -ne 0 -or $countdownExit -ne 0) { throw 'Issue #59 區域 OCR 回歸失敗' }
    Write-Host 'Issue #59 區域 OCR 回歸通過（2/2）'
}
finally {
    Pop-Location
}
