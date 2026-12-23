# 需求與附件索引

先定位功能，再讀該段原文。下列摘要用來找依據，保留原文件中的狀態與例外。

- [需求書 v2.0.0](../Attachments/DeveloperGuide/Needs/1.0.1/OmniAppium.Engine-需求書-intro-v2.0.0.md) 的「鐵律」說明稽核及重大動作，遊戲範例提供情境。
- [MVP v1.0 驗收規格](../Attachments/DeveloperGuide/Needs/1.0.1/OmniAppium.Engine-MVP-v1.0-AcceptanceCriteria.md) 仍標示 Draft。逐條辨認 CONFIRMED、PROPOSED、OPEN。§12 查看「我的決策」及引用的 AC，勿把建議預設當成定案。
- [Workflows.docx](../Attachments/DeveloperGuide/Config/Workflows.docx) 描述點擊、等待（毫秒）、矩形截圖與目標定位。需要細節時再查原圖。

| 問題 | 查 MVP 哪裡 | 判讀重點 |
|---|---|---|
| 產品與交付 | §2、§8、DEC-06 | 通用 Android 引擎、NuGet、裝置與設定。完整 MVP 的多遊戲矩陣與單一 Issue 範圍分開。 |
| 稽核與取消 | §3 AC-GEN | 工作、觀察、規劃、動作、核准與結果以 ID 和時間關聯。截圖或持久化失敗應明示。動作前後各截一張仍列為提案。 |
| 模式 A | §4 AC-A、DEC-10 | 明確結構化組態且通過前置檢查的操作可依該授權執行。組態內的自然語言目標或 AI 補出的動作不適用豁免。 |
| 模式 B | §5 AC-B | 跨畫面觀察、規劃、執行、再觀察。最大步數、每步等待上限、重試上限需由組態設定且實際生效。 |
| Gmail 核准 | §6 AC-APP、DEC-01～05、09 | 重大動作先暫停。信內 Yes／No，期限必填，僅首筆有效決策可原子生效。預覽不能核准。 |
| 視覺與通知 | §7 AC-VIS | 分開驗證樣板、OCR、通知歸屬與遊戲隔離。先建立真實標註再訂辨識門檻。 |
| 驗收與發布 | §9～13 | 對照端到端劇本、品質規則與未決項目，區分架構決策與實測結果。 |

### 核准邊界

Yes 後重驗動作綁定及畫面，畫面改變就禁止原動作。No 使請求進入 Rejected，跳過該動作，僅在後續步驟仍安全且通過驗證時繼續。逾期為 Expired。服務不可用、身分或決策不明時禁止受控操作。獨立 .NET HTTPS 核准服務持久化決策，不直接操作裝置。AMP 實際相容性仍待證據。

產品對終端使用者的組態授權，不代表 Codex 已獲准在真機消費、寄信或呼叫付費服務。

### 精準查詢

```powershell
rg -n -A 6 '^\*\*AC-APP-004' Attachments/DeveloperGuide/Needs/1.0.1 -g '*Acceptance*.md'
```

遇到衝突時列出文件位置、Issue 條文與會改變的行為，只釐清受影響的決策。舊版需求、歷史回歸紀錄及程式快照只用來追溯。
