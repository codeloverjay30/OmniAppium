# NuGet 套件相依性追查：學習成果與技術清單

-   整理日期：2026-12-14
-   範圍：依據目前找回的 OmniAppium / NuGet 對話紀錄與命令輸出整理
-   目的：保存已實際操作或已從輸出中辨識的技術，方便日後追查相依性還原問題

## 1. 本次問題背景

在 `OmniAppium.LogServices` 執行 NuGet restore 時，診斷輸出出現
`NU1109`：

``` text
OmniAppium.LogServices
  -> AiUtility.GeminiKits 6.0.0-preview-1.0.0
      -> AiUtility.ToolKits (>= 8.0.0-preview-1.0.0)

OmniAppium.LogServices
  -> AiUtility.ToolKits (= 6.0.0-preview-1.0.0)
```

這表示依賴鏈中，`AiUtility.GeminiKits` 要求 `AiUtility.ToolKits` 至少為
`8.0.0-preview-1.0.0`，但 `OmniAppium.LogServices`
的中央套件版本設定又固定要求
`6.0.0-preview-1.0.0`，因此產生版本降級衝突。

## 2. 已有操作紀錄支持的技術

### 2.1 使用 dotnet restore 產生診斷紀錄

曾執行：

``` powershell
$log = Join-Path $env:TEMP "OmniAppium-Restore-Diagnostic.log"

dotnet restore .\OmniAppium.LogServices\OmniAppium.LogServices.csproj `
    --no-cache `
    --verbosity diagnostic *> $log
```

學習重點：

-   `dotnet restore`：還原指定專案的 NuGet 相依套件。
-   `--no-cache`：要求還原流程不要使用快取中的套件內容。
-   `--verbosity diagnostic`：輸出詳細診斷資訊，協助追查還原過程。
-   `*> $log`：將 PowerShell 的輸出與錯誤串流重新導向至指定紀錄檔。
-   將診斷紀錄保存到 `$env:TEMP`，避免只依賴終端機畫面。

### 2.2 使用 Select-String 篩選大型診斷紀錄

曾執行：

``` powershell
Select-String -Path $log `
    -Pattern "NU1109|AiUtility.GeminiKits|AiUtility.ToolKits" `
    -Context 2,2
```

學習重點：

-   `Select-String` 可在大型文字檔中搜尋指定關鍵字。
-   `-Pattern` 可使用多個以 `|` 分隔的搜尋條件。
-   `-Context 2,2` 可顯示匹配行前後各兩行，保留錯誤上下文。
-   可同時追蹤錯誤代碼及依賴鏈中的套件名稱，減少閱讀整份診斷紀錄的成本。

### 2.3 從 NU1109 錯誤追蹤依賴鏈

已從診斷輸出辨識：

``` text
Detected package downgrade: AiUtility.ToolKits
from 8.0.0-preview-1.0.0 to centrally defined
6.0.0-preview-1.0.0
```

學習重點：

-   不只查看錯誤涉及的最末端套件，也要沿依賴鏈往上追蹤。
-   區分直接相依性與間接相依性。
-   對照不同來源提出的版本要求。
-   本例的衝突是 `GeminiKits`
    的最低版本要求與專案中央管理的精確版本要求不一致。

### 2.4 從 project.assets.json 檢查還原結果

曾從 `OmniAppium.LogServices/obj/project.assets.json`
找到套件項目，例如：

``` text
AiUtility.ToolKits/6.0.0-preview-1.0.0
```

也找到套件檔案清單：

``` text
.nupkg.metadata
README.md
aiutility.toolkits.6.0.0-preview-1.0.0.nupkg.sha512
aiutility.toolkits.nuspec
lib/net10.0/AiUtility.ToolKits.dll
```

學習重點：

-   `project.assets.json` 可用來檢查 NuGet restore 產生的依賴解析結果。
-   可查看實際解析到的套件版本、套件類型與檔案清單。
-   `lib/net10.0` 表示該套件包含面向 `net10.0` 的組件。
-   檔案清單中出現 `.nuspec`，代表套件快取內容包含套件中繼資料檔案。

### 2.5 辨識中央套件版本管理資訊

曾在 `project.assets.json` 找到：

``` json
"centralPackageVersions": {
  "AiUtility.GeminiKits": "[6.0.0-preview-1.0.0]",
  "AiUtility.ToolKits": "[6.0.0-preview-1.0.0]"
}
```

學習重點：

-   專案使用中央套件版本管理時，不能只檢查單一 `.csproj`。
-   應一併確認中央套件版本設定，以及 restore 結果中記錄的版本。
-   `[6.0.0-preview-1.0.0]` 表示精確版本範圍，而不是任意可升級的版本。

### 2.6 認識 NuGet 套件快取中的 SHA512 欄位

曾在 `project.assets.json` 中看到：

``` text
aiutility.toolkits.6.0.0-preview-1.0.0.nupkg.sha512
```

並找到對應套件項目的 `sha512` 值。

學習重點：

-   NuGet 套件快取會保存套件的 SHA512 資訊。
-   SHA512 可用於辨識套件內容。
-   本次找到的紀錄證明曾查看 SHA512 欄位；但尚不足以證明已完成兩個不同
    `.nupkg` 的雜湊比對。

## 3. 技術清單與證據狀態

    \# 技術／知識                                    目前證據狀態
  ---- --------------------------------------------- --------------
     1 使用 `dotnet restore` 還原指定專案            有命令紀錄
     2 使用 `--no-cache` 執行還原                    有命令紀錄
     3 使用 `--verbosity diagnostic` 產生診斷輸出    有命令紀錄
     4 使用 PowerShell `*>` 將輸出保存到檔案         有命令紀錄
     5 使用 `Select-String` 搜尋大型診斷紀錄         有命令紀錄
     6 使用 `-Pattern` 搜尋多個關鍵字                有命令紀錄
     7 使用 `-Context` 保留錯誤上下文                有命令紀錄
     8 從 `NU1109` 追蹤套件版本降級                  有診斷輸出
     9 區分直接與間接套件相依性                      有依賴鏈輸出
    10 比對最低版本要求與精確版本要求                有依賴鏈輸出
    11 檢查 `project.assets.json`                    有檔案內容
    12 從 assets 檢查實際解析套件版本                有檔案內容
    13 辨識 `.nuspec` 在快取套件檔案清單中的位置     有檔案清單
    14 辨識 `.nupkg.sha512` 檔案                     有檔案清單
    15 辨識 `project.assets.json` 中的 SHA512 欄位   有檔案內容
    16 檢查 `centralPackageVersions`                 有檔案內容
    17 辨識 NuGet 套件中的 `lib/net10.0` 組件路徑    有檔案清單

## 4. 尚未有證據確認的項目

以下項目不能因為看過檔名或相關欄位，就記成已經完成操作：

1.  **直接開啟並閱讀 `.nuspec` XML**：目前沒有找到實際讀取 `.nuspec`
    dependency 節點的命令或輸出。使用者已確認當時沒有直接解壓縮並查看
    XML dependency。
2.  **比較兩個 `.nupkg` 的 SHA512**：目前找到 SHA512
    欄位，但沒有找到兩份套件雜湊比較結果。
3.  **完整證明快取中存在同一 Package ID + Version
    的不同內容**：需要對照實際 `.nupkg`、雜湊與來源，不能只憑 restore
    錯誤推定。
4.  **所有受影響專案都已完成版本更新**：目前的診斷輸出只支持特定專案及當時的版本狀態，不能推廣成整個
    solution 都已完成修正。

## 5. NuGet 版本發布鐵律

**同一個 Package ID + Version 不得重新發布不同內容的 `.nupkg`。**

若套件的依賴資訊或套件內容有變更，必須提高套件版本號，使用新的版本發布。

遇到套件相依性錯誤而還原失敗時，先檢查是否曾以相同 Package ID + Version
打包不同內容。若確認依賴資訊或套件內容已變更，請先提升依賴套件的版本，再重新打包及驗證；不要直接重用舊版本號。

## 6. 下次追查的建議檢查順序

1.  記錄失敗的專案、命令、錯誤代碼及完整錯誤訊息。
2.  產生診斷紀錄，保留原始輸出。
3.  以 `Select-String` 篩選錯誤代碼及相關套件名稱。
4.  從錯誤訊息整理直接與間接依賴鏈。
5.  檢查 `Directory.Packages.props` 或其他中央版本設定。
6.  檢查 `obj/project.assets.json` 中的實際解析版本與錯誤紀錄。
7.  必要時再檢查快取中的 `.nuspec`、`.nupkg` 與 SHA512，並明確比對來源。
8.  若依賴資訊或套件內容有變更，先提升依賴套件的版本。
9.  在乾淨且隔離的套件快取環境重新還原，確認結果。
10. 將「已觀察到的事實」、「推論」及「尚未驗證」分開記錄。

## 7. 本文件的整理原則

-   「有命令紀錄」表示找到了實際執行命令的對話內容。
-   「有檔案內容」表示找到了當時輸出的具體欄位或內容。
-   「有檔案清單」不代表已閱讀該檔案內部內容。
-   尚未找到證據的操作，不列為已完成學習成果。
-   本文件是依目前可取回的對話紀錄整理；若日後找到新的命令輸出，可再補充證據與技術項目。
