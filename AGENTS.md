# OmniAppium.Engine

以繁體中文回覆。先說結果、驗證範圍與阻礙；保留程式識別字和錯誤原文。使用者只問原因或要計畫時，先做唯讀分析。

## 按任務選讀

從相關程式、測試或 Issue 的驗收條件開始。只開需要的參考頁，查到依據即可停止。不要預先載入全部附件、Repomix、日誌或所有參考頁。

查 Utility 套件實作，優先讀 `D:\workspace\utility_packages\modules` 下對應專案的原始碼。Overview 與 Repomix 是不會自動更新的歷史快照。

| 工作 | 需要時讀 |
|---|---|
| 需求、工作流程、AI 核准、規格衝突 | [需求與附件索引](references/requirements.md) |
| 找程式、套件、建置、單元測試 | [開發與測試](references/development.md) |
| Worktree、提交、Tag、GitHub | [Git 規則](references/git-rules.md) |
| 正式驗收、回歸、證據與報告 | [驗收流程](references/acceptance.md) |
| Python OCR、Appium、遊戲實機 | [OCR 與裝置](references/ocr-device.md) |

## 跨任務原則

- 修改前確認目前 worktree 與既有差異。只改任務所需內容，保留使用者的變更。提交、推送、發文和實機操作各依已授權範圍執行。
- 核心引擎支援不同 Android 遊戲。遊戲文字、座標和路線留在設定、範例或專用測試。
- 每次裝置操作嘗試都要有可追溯截圖與日誌。AI／OCR 推導的重大動作須先暫停並取得有效的一次性核准。結果不明時停止，勿盲目重試。
- 區分已確認需求、提案、待決事項與現行實作。以實際結果回報，未執行的檢查明列原因。不要輸出密鑰或整份本機設定。
