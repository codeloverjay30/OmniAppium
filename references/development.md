# 開發與測試

## 找最小修改範圍

先找型別定義、呼叫端、DI 註冊與對應測試，再追間接依賴。用 `rg -n '符號名稱' -g '*.cs' <相關目錄>`，先看命中行，必要時加 `-C 4`。避免輸出完整 Program.cs、bin、obj 或設定檔。

| 位置 | 用途 |
|---|---|
| [方案](../OmniAppium.Engine.slnx) | 看專案邊界，再從 .csproj 找 ProjectReference 和 PackageReference |
| [BaseUtilityServices](../OmniAppium.BaseUtilityServices/) | Models、Validators、Factories 與裝置設定 |
| [EngineUtilityServices](../OmniAppium.EngineUtilityServices/) | 工作執行、探索、OCR、Grounding、點擊和授權 |
| [Demo](../OmniAppiumDemo/) | Program.cs 組裝執行路徑，Configuration、DependencyInjection、SmokeTests 負責專用邏輯 |
| [引擎測試](../OmniAppium.EngineUtilityServices.Tests/) | Configuration、Services 與跨元件回歸 |
| [OCR 整合測試](../OCRUtilityServices.IntegrationTests/) | 先確認實際 provider、圖片及作業系統需求 |

## Utility 套件查詢

1. 從呼叫端的型別、命名空間與 `.csproj` 確認套件 ID 或專案引用。先找對應專案，再只讀相關型別、方法及測試。
2. 正式發布供本工作區使用的 Utility 專案，依專案規範放在 `D:\workspace\utility_packages\modules` 下。查目前實作以該專案原始碼為準。排除備份、範例及同名測試專案。
3. 查 OmniAppium 實際使用的行為時，再比對 `Directory.Packages.props` 宣告、目標框架對應的 `project.assets.json` 解析版本及產物。若與 modules 最新原始碼不同，定位相符的提交、Tag 或套件 API。無法對應時說明缺口，不推定最新版已生效。

例如查 Python OCR 的 Rescan，只搜尋已定位的 OCR 子專案：

```powershell
$root = 'D:\workspace\utility_packages'
$ocr = Join-Path $root 'modules\OCR\OCRUtilityServices\OCRUtilityServices'
rg -n 'EnableRegionRescan' "$ocr/Paddle/Python" -g '*.cs'
```

套件目錄未知時，先用 `rg --files "$root/modules" -g 'OCRUtilityServices.csproj'` 尋找專案，將檔名換成實際名稱。套件 ID 與專案名可能不同，可再查 `PackageId`。若無法存取 modules，改查可用的版本化套件並註明限制。

**建置規則**　在上述根目錄，`Directory.Build.props` 判定 `IsModule`。`Directory.Build.targets` 的 `ValidateRepositoryArtifactsOutputPolicy` 在 `UseArtifactsOutput=true` 時檢查模組身分（ARCH003）及允許清單等條件。移入 modules 本身不保證啟用集中產物輸出。

**歷史附件**　[Overview](../Attachments/DeveloperGuide/Utility-Packages/Overview/) 是從 Repomix 手動按功能分類貼上的內容。修改、重新打包或發布套件都不會同步更新這些文件。只在需要歷史背景或功能分類時查閱，勿用來判定現行 API、版本或行為。

## 本機驗證範例

從根目錄執行 PowerShell。專案使用 .NET 10 與 Windows 目標，見 [global.json](../global.json) 及 [測試專案](../OmniAppium.EngineUtilityServices.Tests/OmniAppium.EngineUtilityServices.Tests.csproj)。global.json 選擇測試平台，未鎖定 SDK 版本。先檢查上層 Directory.Build.props、Directory.Packages.props 與 NuGet 來源。獨立 clone 可能缺少這些外部檔案，不要猜測套件版本。

以下為僅測設定載入的 Release 範例。先建置成功才用該產物。正式驗收使用已確認的範圍和組態。

```powershell
$project = 'OmniAppium.EngineUtilityServices.Tests'
dotnet build "$project/$project.csproj" -c Release
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
$runner = "./$project/bin/Release/net10.0-windows10.0.19041.0/$project.exe"
& $runner -class "$project.Configuration.OcrConfigLoadingTests"
```

直接呼叫 xUnit v3 執行檔可用 `-list tests` 查方法。Theory 展開後以實際執行的 XML 計數。與 `dotnet test` 的參數分開。先確認整合測試需要的外部環境，勿用無參數 Demo 當成單元測試。

新增測試依 MVP §10 使用 FluentAssertions。例外驗證真實訊息，同步用 Action、非同步用 Func<Task>。IO 採 System.IO.Abstractions，Moq 明確設定巢狀屬性。修改共用介面或 DI 時，補驗證相依的實際解析路徑。
