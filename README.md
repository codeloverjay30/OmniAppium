# OmniAppium

## Gemini setup on Windows / 設定 Gemini 金鑰

Gemini 功能需要 [API_KEY](OmniAppiumDemo/secure.config.example.json5)。從 [Google AI Studio](https://aistudio.google.com/api-keys) 建立金鑰後，在專案根目錄執行下列指令，等隱藏提示出現再貼入金鑰。純 OCR 回放不需要此設定。

```powershell
pwsh -NoProfile -File ./OmniAppiumDemo/Set-GeminiKey.ps1
```

以執行 Demo 的 Windows 帳號設定一次。金鑰用 DPAPI 加密保存在 `%LOCALAPPDATA%\OmniAppium\gemini.dpapi`，同帳號的各 worktree 共用。再次執行可更新。請勿將金鑰寫入範例、Git、命令列或日誌。舊版 `secure.config.json5` 已停止讀取。曾公開的金鑰仍需在 Google 端撤銷。

## Description
A utility package (classlib) that can let one scrawl the app (especially for game) using configuration files with its (classlib) integeration of AI.
