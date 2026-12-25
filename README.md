# OmniAppium

## Gemini setup on Windows / 設定 Gemini 金鑰

Gemini 功能需要 [API_KEY](OmniAppiumDemo/secure.config.example.json5)。從 [Google AI Studio](https://aistudio.google.com/api-keys) 建立金鑰後，在專案根目錄執行下列指令，等隱藏提示出現再貼入金鑰。純 OCR 回放不需要此設定。

```powershell
pwsh -NoProfile -File ./OmniAppiumDemo/Set-GeminiKey.ps1
```

以執行 Demo 的 Windows 帳號設定一次。金鑰用 DPAPI 加密保存在 `%LOCALAPPDATA%\OmniAppium\gemini.dpapi`，同帳號的各 worktree 共用。再次執行可更新。請勿將金鑰寫入範例、Git、命令列或日誌。舊版 `secure.config.json5` 已停止讀取。曾公開的金鑰仍需在 Google 端撤銷。

## Python OCR setup

Python Bridge 將截圖轉成包含文字、座標與來源的 OCR 結果。Windows x64 請使用 PowerShell 7.2+ 和 Python 3.11 x64。在 clone 根目錄執行以下指令，不需自行撰寫 Python、連接手機或設定 Gemini。

```powershell
./scripts/Install-OcrBridge.ps1
./scripts/Test-OcrEnvironment.ps1
./scripts/Test-OcrBridge.ps1
```

安裝器依 [版本清單](tools/OCR/bridge.manifest.json) 下載 [OCRUtilityServices 3.5.2 的兩支腳本](https://github.com/codeloverjay30/OCRUtilityServices/tree/ab94893fd6df65af9fcc0e500d0b8090f5b98839/python)，核對 SHA256，在 `.ocr/venv` 安裝 CPU 套件。若預設 Python 版本不同，首次安裝加上 `-Python (py -3.11 -c "import sys; print(sys.executable)")`。已有符合版本清單的環境，可指定 `-UseExistingPython -Python <python.exe 的完整路徑>`，不會修改該環境。已有兩支原始檔可加 `-SourceDirectory <資料夾>`，仍須通過雜湊檢查。

首次執行圖片測試需要網路下載 PaddleOCR 偵測與辨識模型，請預留磁碟空間與時間。測試使用 [範例圖片](TestData/Issue59/01-baseline/original.png) 的局部區域，成功顯示 `PASS OCR fixture and provenance`。模型快取完成後可執行 `./scripts/Test-OcrBridge.ps1 -Offline`，缺少模型時會先停止。此選項檢查本機快取，不提供網路隔離。

若已具備專案 .NET 10 SDK、共用建置設定與 NuGet 來源，可再驗證正式 DI、Grounding 及模擬授權點擊。

```powershell
dotnet build ./OmniAppium.EngineUtilityServices.Tests/OmniAppium.EngineUtilityServices.Tests.csproj -c Release
./scripts/Test-OcrBridge.ps1 -Grounding -Offline
```

共用設定 `OmniAppiumDemo/ocr.config.json5` 控制 Provider、TimeoutSeconds 及 EnableRegionRescan。安裝器寫入 Git 忽略的 `OmniAppiumDemo/ocr.environment.local.json5`。重新建置後，Demo 會將它複製為輸出目錄的 `ocr.environment.config.json5`。若沒有本機設定，仍使用原本的同名範本。請勿提交機器路徑或散布含本機路徑的建置目錄。

重跑安裝只驗證現有設定。若手動修改過範本，請先備份再還原範本。若有雜湊錯誤、環境搬移或需要切換版本，先檢查來源並將 `.ocr` 和本機設定移至備份位置，再重新安裝。下載失敗時不會啟用未通過檢查的腳本。

## Description
A utility package (classlib) that can let one scrawl the app (especially for game) using configuration files with its (classlib) integeration of AI.
