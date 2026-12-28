# NuGet NU1109 調查紀錄

-   調查日期：2026-12-14
-   範圍：OmniAppium.Engine 與 `utility_packages` 中的自製 NuGet 套件
-   狀態：**主要還原問題已獲得暫時性解決；根因證據與所有受影響專案的完整驗證仍需保留追蹤**
-   相關套件：`AiUtility.GeminiKits`、`AiUtility.ToolKits`

## 1. 問題摘要

曾在 NuGet restore 過程遇到 NU1109 套件降級錯誤。錯誤指出：

-   `AiUtility.GeminiKits 6.0.0-preview-1.0.0` 要求
    `AiUtility.ToolKits >= 8.0.0-preview-1.0.0`。
-   專案透過中央套件管理指定 `AiUtility.ToolKits 6.0.0-preview-1.0.0`。
-   因此 NuGet 偵測到套件降級。

錯誤訊息涉及的專案包括： - `OmniAppium.LogServices` - `OmniAppiumDemo` -
`OmniAppium.EngineUtilityServices` -
`OCRUtilityServices.IntegrationTests` -
`OmniAppium.EngineUtilityServices.Tests` -
`OmniAppium.AiAgentUtilityServices`

## 2. 環境與套件來源

### NuGet 套件來源

`dotnet nuget list source` 顯示：

-   `MyLocalNuget`（啟用）：`D:\workspace\MyLocalNuget\ClassLibrary`
-   `nuget.org`（啟用）：`https://api.nuget.org/v3/index.json`

`OmniAppium.Engine\NuGet.Config` 使用 `<clear/>`，再明確加入上述本機
Feed 與 nuget.org。

### NuGet 快取位置

已透過 `dotnet nuget locals` 確認：

-   Global packages：`D:\DevTools\nuget_cache`
-   HTTP cache：`D:\nuget\Local\http-cache`

不要假設全域套件快取位於 `%USERPROFILE%\.nuget\packages`。

## 3. 已取得的證據

### 3.1 舊快取中的 GeminiKits 相依資訊

舊快取位置：

`D:\DevTools\nuget_cache\aiutility.geminikits\6.0.0-preview-1.0.0`

其中快取的 `.nuspec` 宣告：

`AiUtility.ToolKits 8.0.0-preview-1.0.0`

`.nupkg.metadata` 記錄來源為：

`D:\workspace\MyLocalNuget\ClassLibrary`

### 3.2 本機 Feed 中的 GeminiKits 相依資訊

本機 Feed 套件：

`D:\workspace\MyLocalNuget\ClassLibrary\AiUtility.GeminiKits.6.0.0-preview-1.0.0.nupkg`

其 `.nuspec` 宣告：

`AiUtility.ToolKits 6.0.0-preview-1.0.0`

### 3.3 Feed 與快取套件內容不同

曾比較 Feed 與快取中的同 ID、同版本 `.nupkg` SHA512：

-   FeedHash：`823BC0BF497B1A7D1501F28F3E52290B1C793E54E5D9768BE5E840201696626FB99E72F56C367711C74444DAC26C89587A8636514546949F5F7DF653FCFEEF`
-   CacheHash：`CB44DEB973E091D01A617CEA7FE5AD34A0D4A5AD24F91A0B73C12D6D6C105DD6A3CCC630AB184E496612C86FD6706A36C2444DED6078FEA9BEA760C5279F8A1A`
-   `Identical=False`

這證明兩份 `.nupkg`
的位元組內容不同；但單憑雜湊差異，不能判定是哪一次建置或發布造成差異。

### 3.4 全新快取還原測試

使用暫存的全新 global packages 目錄，並加上 `--no-cache`，執行：

``` powershell
$testCache = Join-Path $env:TEMP (
    "OmniAppium-NuGet-Test-" + [guid]::NewGuid()
)
$env:NUGET_PACKAGES = $testCache

dotnet restore .\OmniAppium.LogServices\OmniAppium.LogServices.csproj `
    --no-cache `
    --verbosity minimal
```

結果：

``` text
Restore complete (36.7s)
Build succeeded in 38.3s
```

新快取中的 GeminiKits `.nuspec` 宣告 ToolKits `6.0.0-preview-1.0.0`。

此測試支持「舊快取與本機 Feed
的同版本套件內容不一致，與原問題有關」的判斷；但不能單憑此測試斷言原失敗還原一定選用了哪一份套件。

## 4. 已確認的專案設定

### GeminiKits 專案檔

路徑：

`modules\AiModels\AiUtilityServices\AiUtility.GeminiKits\AiUtility.GeminiKits.csproj`

原本版本：

``` xml
<Version>6.0.0-preview-1.0.0</Version>
```

專案參考：

``` xml
<ProjectReference Include="..\AiUtility.ToolKits\AiUtility.ToolKits.csproj" />
```

因此 GeminiKits 對 ToolKits 是 `ProjectReference`，不是直接的
`PackageReference`。

### 中央套件版本設定

路徑：`Directory.Packages.props`

修改前：

``` xml
<PackageVersion Include="AiUtility.ToolKits" Version="[6.0.0-preview-1.0.0]" />
<PackageVersion Include="AiUtility.GeminiKits" Version="[6.0.0-preview-1.0.0]" />
```

## 5. 本次採取的修正

依照「同一個 Package ID + Version
不重新發布不同內容」的版本管理原則，保留舊版
GeminiKits，發布新版本，而不是覆蓋舊版。

版本決策：

  套件                     修正後版本
  ------------------------ -------------------------------
  `AiUtility.ToolKits`     `6.0.0-preview-1.0.0`（維持）
  `AiUtility.GeminiKits`   `6.0.0-preview-1.0.1`（提升）

已修改：

1.  `AiUtility.GeminiKits.csproj` 的 `<Version>` 改為
    `6.0.0-preview-1.0.1`。
2.  `Directory.Packages.props` 中 `AiUtility.GeminiKits` 的中央版本改為
    `[6.0.0-preview-1.0.1]`。
3.  `AiUtility.ToolKits` 的中央版本維持 `[6.0.0-preview-1.0.0]`。

## 6. 修正後的驗證結果

在以下工作目錄：

`D:\workspace\utility_packages\experiments\Scrawler\Phone\AndroidApp\GamesScrawler\OmniAppium.Engine`

執行：

``` powershell
dotnet restore . --no-cache
```

使用者回報結果：

``` text
Restore complete (119.0s)
Build succeeded in 119.2s
```

這是目前已確認的驗證結果：**OmniAppium.Engine 目錄的 restore/build
流程成功。**

## 7. 尚未確認／不可過度宣稱的事項

以下項目尚無足夠證據，不應標記為已完成：

-   尚未在本調查紀錄中附上新版
    `AiUtility.GeminiKits 6.0.0-preview-1.0.1` `.nupkg`
    的實際路徑、SHA512 與 `.nuspec` 檢查輸出。
-   尚未逐一驗證原先所有受影響專案的獨立 restore/build。
-   尚未證明最初 NU1109 的失敗還原確切選用了哪一份同版本 `.nupkg`。
-   尚未完成 Local Feed 舊版 `.nupkg`
    的依賴盤點與清理；不得只因版本較舊或時間較早就刪除。
-   `dotnet restore` 輸出中的 `Build succeeded` 不等同於完整功能測試或
    Appium 端到端測試通過。

## 8. 後續建議

1.  檢查新版 `.nupkg` 的 `.nuspec`，確認其依賴
    `AiUtility.ToolKits 6.0.0-preview-1.0.0`。
2.  記錄新版套件實際 SHA512 與 Feed 路徑。
3.  對原先列出的受影響專案逐一執行 restore/build，記錄每個專案的結果。
4.  在確認所有必要專案仍可還原後，再盤點 Local Feed
    舊版套件是否有專案引用；不要直接刪除整個 Feed 或所有舊版本。
5.  完成必要的 NuGet 收尾後，回到 OmniAppium/Appium 功能開發。

## 9. NuGet 版本管理規則

**同一個 Package ID + Version 不得重新發布不同內容的
`.nupkg`。若依賴資訊或套件內容有變更，必須提高套件版本號。**

理由：版本號應穩定識別固定的套件內容。替換相同版本的套件會讓本機快取、不同開發環境與
CI/CD 可能取得不同內容，降低還原結果的可重現性。

每次調查 NuGet 快取時，先執行：

``` powershell
dotnet nuget locals global-packages --list
dotnet nuget locals http-cache --list
```

不要直接假設快取路徑。

------------------------------------------------------------------------

**紀錄狀態說明：** 本次修正後的 OmniAppium.Engine restore/build
已成功；NuGet
問題可暫時解除對目前開發工作的阻塞，但完整套件驗證與其他受影響專案的驗證仍列為待辦。
