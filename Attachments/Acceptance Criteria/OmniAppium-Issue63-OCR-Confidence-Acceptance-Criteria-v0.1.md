# OmniAppium Issue #63 — OCR Confidence 驗收條件書

- 文件版本：0.1
- 文件狀態：草案
- 範圍：既有 OCR Confidence Threshold 與預期文字比對機制，如何整合至 PromptNavigation Guard
- 注意：本文件不代表已完成實際整合測試，也不把尚未確認的全域 OCR 過濾行為寫成既定事實。

---

## 1. 目的

確認 OCR 目標文字在進入點擊授權流程前，必須符合預期文字，且 OCR Confidence 必須高於既有門檻，否則不得授權點擊。

本項以沿用既有機制為原則，不另行建立第二套 Confidence Threshold。

## 2. 已有程式碼依據

### 2.1 點擊授權驗證

`GroundedClickValidator.Validate()` 已包含以下條件：

```csharp
if (!float.IsFinite(confidence) || confidence <= 0.99f)
{
    throw new InvalidOperationException(
        "OCR confidence is below the required threshold.");
}
```

因此，這個驗證點的既有規則是：

- Confidence 必須是有限數值。
- Confidence 必須嚴格大於 `0.99`。
- Confidence 等於或低於 `0.99` 時拒絕授權。
- Confidence 為 `NaN`、正無限大或負無限大時拒絕授權。

### 2.2 預期文字比對

同一驗證流程會檢查：

```csharp
if (string.IsNullOrWhiteSpace(expectedText) ||
    !string.Equals(
        recognizedText,
        expectedText,
        StringComparison.Ordinal))
{
    throw new InvalidOperationException(
        "OCR text does not match the expected target.");
}
```

因此，文字必須與預期目標完全相同，使用 `StringComparison.Ordinal` 比對；空白或不相符的預期文字不得授權。

### 2.3 OCR 整合測試中的候選比對

既有整合測試也有使用以下條件加入符合目標的比對結果：

```csharp
if (string.Equals(
        text,
        targetText,
        StringComparison.Ordinal) &&
    score > minimumConfidence)
{
    matches.Add((line, text, score));
}
```

這可支持「目標文字相符且 Confidence 高於門檻才加入該測試的 matches」這項行為。

**範圍限制：**目前可見程式碼證據不足以證明所有原始 OCR 偵測框在進入每一個 `OcrResult.Lines` 前，都已經經過同一個 Confidence Threshold 的全域過濾。因此，本文件不把「所有 OCR Lines 已全域過濾」列為既定事實。

## 3. 驗收規則

| ID | 驗收規則 | 預期結果 |
|---|---|---|
| OCR-CF-01 | `expectedText` 為 null、空字串或空白 | 拒絕授權，拋出 `InvalidOperationException` |
| OCR-CF-02 | `recognizedText` 與 `expectedText` 完全相同，且 Confidence 有限並大於 0.99 | Confidence 與文字檢查通過，可進入後續授權檢查 |
| OCR-CF-03 | Confidence 恰好等於 0.99 | 拒絕授權，拋出 `InvalidOperationException` |
| OCR-CF-04 | Confidence 小於 0.99 | 拒絕授權，拋出 `InvalidOperationException` |
| OCR-CF-05 | Confidence 為 `NaN` | 拒絕授權，拋出 `InvalidOperationException` |
| OCR-CF-06 | Confidence 為 `PositiveInfinity` 或 `NegativeInfinity` | 拒絕授權，拋出 `InvalidOperationException` |
| OCR-CF-07 | 辨識文字與預期文字只有部分相同、包含額外字元、缺字或錯字 | 拒絕授權，拋出 `InvalidOperationException` |
| OCR-CF-08 | 文字與 Confidence 都符合，但後續幾何或其他 Guard 條件不符合 | 不得因 Confidence 通過而直接授權點擊；應由後續驗證拒絕 |
| OCR-CF-09 | 同一張畫面出現多個目標文字候選 | 必須由唯一性規則處理；不得只因其中一個候選 Confidence 合格，就忽略其他可能的重複目標 |

## 4. Confidence 邊界測試

既有門檻為 `0.99`，採嚴格大於：

| 測試值 | 預期結果 |
|---:|---|
| `0.9899` | 拒絕 |
| `0.9900` | 拒絕 |
| `0.9901` | 通過 Confidence 檢查 |
| `1.0000` | 通過 Confidence 檢查 |
| `NaN` | 拒絕 |
| `PositiveInfinity` | 拒絕 |
| `NegativeInfinity` | 拒絕 |

注意：表中的「通過 Confidence 檢查」只代表此項條件通過，不代表整個 Guard 或點擊授權流程必然通過。

## 5. 建議測試情境

1. 使用相同的預期文字，分別測試 Confidence 為 0.9899、0.99、0.9901。
2. 使用正確 Confidence，測試文字完全相同、缺字、多字、錯字及字元差異。
3. 測試 `NaN`、正無限大與負無限大，確認不會進入授權流程。
4. 確認 Confidence 通過後仍會執行既有的目標唯一性、OCR 框有效性、幾何及其他 Guard 檢查。
5. 確認重複目標不會因低 Confidence 候選被過早丟棄，而使系統錯誤認定只剩一個目標。若生產流程有先行 Confidence 過濾，需以測試證明該順序不會隱藏重複目標。

## 6. 記錄與測試證據

每個測試案例至少保留：

- 預期文字與實際辨識文字。
- Confidence 原始值。
- Threshold 值（目前既有程式碼為 `0.99`）。
- 文字比對結果。
- Confidence 比對結果。
- 是否進入後續授權驗證。
- 最終是否授權點擊。
- 拒絕時的例外類型與原因。

## 7. 不在本次範圍內

- 重新訓練或更換 OCR 模型。
- 調整 Confidence Threshold。
- 宣稱 Confidence 高代表 OCR Bounding Box 一定準確。
- 宣稱 Confidence 通過即可證明點擊位置安全。
- 宣稱所有 `OcrResult.Lines` 已在全域自動套用 Confidence 過濾，除非另有生產程式碼與測試證據。
- 將 Confidence 通過視為整個 Guard 通過。

## 8. 尚待確認事項

1. PromptNavigationRunner 實際取得的 `OcrGroundedTarget` 是否保留並傳遞同一個 OCR Confidence 值至 `GroundedClickValidator` 或等效授權流程。
2. 生產流程是否在唯一性判斷之前就過濾低 Confidence 候選；若是，需確認不會隱藏重複目標。
3. `minimumConfidence` 是否由設定注入，或目前生產授權路徑固定使用 `0.99`。
4. 若不同 OCR Engine 的 Confidence 定義或校準方式不同，是否仍可共用 `0.99` 門檻。

## 9. 完成條件

- [ ] 生產授權路徑已確認使用既有 Confidence 驗證，不重複實作另一套門檻。
- [ ] Confidence 必須有限且嚴格大於 `0.99`。
- [ ] 預期文字使用 Ordinal 完全比對。
- [ ] 門檻邊界與非有限數值測試全部符合預期。
- [ ] Confidence 通過後仍執行其他 Guard 檢查。
- [ ] 已確認 Confidence 過濾順序不會掩蓋重複目標。
- [ ] 已保留測試輸出與例外證據。
- [ ] 已釐清第 8 節所有會影響本次整合的待確認事項。
