# OCR、遊戲回放與 USB

## Python OCR

- [共用設定](../OmniAppiumDemo/ocr.config.json5) 控制 Provider、TimeoutSeconds 和 EnableRegionRescan。[環境設定](../OmniAppiumDemo/ocr.environment.config.json5) 提供 Executable、BridgeScript。兩份都隨 Git 提供，clone 後直接編輯。不要自動忽略環境檔或提交個人路徑。
- 從 [PythonOcrOptionsLoader](../OmniAppiumDemo/Configuration/PythonOcrOptionsLoader.cs) 追到 Production DI、診斷、Local Gemini 和整合測試。核對設定來源與輸出目錄的副本，另確認外部 Python、套件、模型和 Bridge。舊指令只作歷史參考。
- 追查 OCR 套件內部行為時，依[套件查詢流程](development.md#utility-套件查詢)核對版本。在 `modules/OCR/OCRUtilityServices` 內分別查 `OCRUtilityServices/Paddle/Python` 的 Options、Runner，以及環境設定實際指向的 Python Bridge。不要從 Overview 推定子程序參數。
- [#67](https://github.com/codeloverjay30/OmniAppium/issues/67) 的 52 項既有設定與 DI 測試，和 #65 的 9 項零跳過測試分開核對。Loader 新案例另計。辨識核對文字與來源，點擊核對當次畫面、目標唯一性、信心值、授權與執行次數。

## 遊戲專屬條件

| 情境 | 檢查要點 |
|---|---|
| #59 通知 | 依 [通知範例](../Attachments/Examples/胸懷三國美人計/NotificationRecognitionSpecification.md) 與 AC-VIS-003，紅色標記內有白色驚嘆號、位於圖示上且歸屬唯一。純紅點或鄰近文字不足以確認。 |
| #59 區域 OCR | [回歸腳本](../TestData/Issue59/Invoke-RegionalOcrRegression.ps1) 會建置 Debug，檢查 Rescan Bridge 與設定。分別核對「三國巔峰戰」「00:22:08」與退出碼。見[歷史證據與操作說明](../TestData/Issue59/acceptance.md)。 |
| #62 回放 | 確認「千變萬化」「隨心錦囊」各自唯一、同列且順序正確。拒絕錯圖只能證明負向路徑。 |
| #63 導航 | 先比對[路線](../OmniAppiumDemo/SmokeTests/Issue63/issue63.route.json)與[驗證邏輯](../OmniAppiumDemo/SmokeTests/Issue63/Issue63Navigation.cs)，用[四張圖](../Attachments/Screenshots/胸懷三國美人計/)離線回放，再依授權實機驗證。 |

## #63 真機停止條件

1. 先核對 USB 裝置、Appium、遊戲前景、畫面尺寸與主城頁面 2。實機入口需 Debug 自動化建置，會向 Gemini 傳送裁圖與座標。先確認截圖外送、費用與允許的動作。過去某一次授權不延伸至新任務。
2. [四國每日輪替](https://github.com/codeloverjay30/OmniAppium/issues/67#issuecomment-7944918479)。核對版本，6.81.4 僅支援蜀國。新版第二步的 `TrialTitles` 是允許進入的名稱清單。舊設定需依新版範例擴大 `TargetRegion` 並補齊四個等大、互不重疊的 `TrialRegions`，每區包含同張卡片的狀態與國名。只測單一國家時仍須掃描四區。
3. 點「試練塔」→ 驗證「武將試練」。依同一次截圖辨識四區，僅接受唯一「今日開啟」或「今日開放」。Gemini 檢查同卡狀態與名稱，點擊前再核對四區及位置。點擊後驗證同國左上標題，再點「挑戰」→ 驗證「戰前準備」。卡片可帶樓層，標題必須精確匹配。每步只點一次，使用點擊後新截圖。若指定 [#63 蜀國路線](https://github.com/codeloverjay30/OmniAppium/issues/63)，其他國家的結果不可替代。已確認維護或指定國家未開放時記錄 BLOCKED，OCR 漏讀本身不足以證明未開放。
4. 找不到唯一目標、畫面改變、確認失敗或目的地未驗證就停止。保存實際派送次數。抵達戰前準備即結束，「開始挑戰」必須為零次。
