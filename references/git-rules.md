# Git 與 GitHub

## 先確認範圍

在使用者指定的 worktree 執行。只需查某個檔案時，將差異限定到該路徑。

```powershell
git rev-parse --show-toplevel
git rev-parse HEAD
git --no-optional-locks status --short --branch --untracked-files=all
git diff --stat
git diff --cached --stat
```

- 分開檢查已暫存、未暫存、未追蹤內容。`git diff` 不列出未追蹤檔案。需要比較版本時，使用已確認的基準與目標 SHA。
- 日常開發可保留無關修改。若會覆蓋既有工作，先釐清。不要自行 stash、reset、clean、切換分支或變更 worktree。
- 候選測試的隔離規則見 MVP §10。正式驗收另依[驗收流程](acceptance.md)核對版本與產物。

## 提交與標籤

1. 先按可獨立理解與驗證的變更分組。新增型別與必要呼叫端一起交付。檢查本機路徑、裝置識別碼、憑證、截圖與診斷輸出。已追蹤設定檔依實際差異判斷。
2. 依授權逐檔暫存。混合修改可選取區塊。若已有無關暫存內容，保留原狀並隔離本次提交。不要使用全域暫存收進其他工作。
3. 核對 `git diff --cached --check`、`git diff --cached --name-status` 和必要的區塊。確認測試與提交邊界後才提交。完成後用 `git show -1 --stat` 和狀態清單核對。
4. 近期慣例為英文 `type(scope): summary (#N)`。例如 `test(ocr): cover invalid timeout handling (#67)`。內文交代原因與行為，未跑的測試勿寫成已通過。
5. 需要 Tag 時先查 `git tag --merged HEAD --sort=-version:refname` 和目標名稱是否已存在。近期採無 v 前綴的輕量標籤，同一 Issue 曾遞增 patch。依使用者指定版本與分組建立，核對指向的完整 SHA，不移動既有標籤。

本機提交、建立 Tag、推送、發布留言、修改或關閉 Issue 是不同操作。只執行已授權的項目，不重複詢問已明確授權的範圍。發布前查重，完成後提供永久連結。新提交不自動取代指定驗收版本。
