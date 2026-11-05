# 變更日誌

本文件記錄了 CycleBuildingSelection 外掛的所有重要變更。

格式基於 [Keep a Changelog](https://keepachangelog.com/zh-TW/1.0.0/)，
並且遵循 [語意化版本](https://semver.org/lang/zh-TW/)。

## [1.2.0] - 2026-11-05

### 改善
- 不再於每次點選物件時重建列表：移除 `SelectTool.Select` 的 Harmony Postfix
- 只有在按下 `[` 或 `]` 且目前選取的物件不是模組上次選取的物件時才掃描場景；重複按鍵沿用快取的列表
- 移除 `_isSelecting` 遞迴防護旗標（已無遞迴路徑）
- 循環時略過已銷毀或無效的項目，不再因此重設整個狀態
- 改用 Unity 6 的 `FindObjectsByType(FindObjectsSortMode.None)` 取代已棄用的 `FindObjectsOfType`
- 拆出純邏輯（`KeyRepeater`、`SoundThrottle`、`CycleMath`），並加入 24 個單元測試
- 物件類型識別簡化為 `KPrefabID.PrefabTag`（施工中的建築現在會與已完成的建築分開循環）

### 修復
- 每次切換最多播 3 個音效，長按時堆積並在放開後持續播放 — 現在每次切換只播 1 個音效，與切換節奏一致

### 新增
- 循環只包含與目前選取物件位於同一顆星球（小行星）上的物件（Spaced Out!）；原版遊戲行為不變
- 長按 `[` 或 `]` 會加速連續切換：按住 0.5 秒後開始，間隔從 0.3 秒逐次縮短 15%，最快每 0.1 秒一個（不受遊戲速度與暫停影響）

### 建置
- 目標框架由 .NET Framework 4.7.1（`net471`）改為 4.8（`net48`），對應目前遊戲版本 U59-744825（Unity 6000.3、Harmony 2.4.2）
- 遊戲 DLL 參考改由 MSBuild 屬性 `GameFolder` 指定，預設為 Steam 安裝路徑下的 `OxygenNotIncluded_Data\Managed`，可用 `dotnet build -p:GameFolder="..."` 覆寫；取代已失效的 OneDrive 路徑
- 遊戲 DLL 不再複製到輸出目錄（`Private=false`），輸出目錄為 `bin/Debug/net48/`，僅包含 `CycleItemsSelection.dll`、`.pdb` 與 `mod_info.yaml`
- `minimumSupportedBuild` 由 672191 更新為 744825
- 命名空間由 `PeterHan.CycleItemsSelection` 改為 `CycleItemsSelection`
- 版本號更新為 1.2.0.0

設計理由請見 [ARCHITECTURE.md](./ARCHITECTURE.md)。

---

## [1.1.0] - 2026-03-21

### 修復
- 修復 Harmony Postfix 未捕捉例外，導致遊戲主迴圈崩潰的問題
- 修復 `SelectTool.Instance` 在場景切換期間為 null 時發生的 NullReferenceException
- 修復循環選取觸發無限遞迴導致 StackOverflowException 的問題（`SelectItem` → `SelectTool.Select` → Postfix → `RefreshItemList` 迴圈）
- 修復 `currentItemList` 為空時模運算除零崩潰的邊界條件

### 改善
- 物件列表排序改用 in-place `Sort()` 取代 LINQ `OrderBy().ToList()`，減少 GC 分配壓力
- 列表建立時提前過濾無效與已銷毀的物件

### 已知限制
- 按鍵仍無法自定義（將於下一版本透過 PLib Actions 支援）

### Bug 修復（補丁）
- 修復選取原油、液體等元素後按 `[` `]` 會跳回前一個建築物的問題
- 修復農田作物被誤識別為建築物類型，導致與農田建築混入同一循環列表的問題
- 修復掉落物（礦石等）被誤識別導致與建築物混淆的問題
- 調整物件類型識別優先順序：複製人 → 生物 → 建築 → 其他物品，避免多 component 物件誤分類
- 修復無效物件（已拆除/銷毀）處理時狀態不一致的問題，現在會完整重置內部狀態

---

## [1.0.0] - 2025-07-20

### 新增
- 建築物循環選擇功能
  - 使用 `[` 鍵選擇上一個相同類型建築物
  - 使用 `]` 鍵選擇下一個相同類型建築物
- 智能建築物排序系統
  - 按螢幕位置從左到右、從上到下排序
  - 環形循環，到達最後一個時回到第一個
- 視覺回饋系統
  - 自動將攝影機移動到選中的建築物
  - 播放選擇音效（如果可用）
- 完整的 DLC 相容性支援
  - 支援原版（Vanilla）遊戲
  - 支援 Spaced Out! DLC
- 詳細的除錯日誌系統
  - 外掛載入狀態記錄
  - 建築物搜尋結果記錄
  - 選擇操作記錄

### 技術實現
- 使用 Harmony 框架進行遊戲程式碼修補
- 直接整合 Unity Input 系統
- 不依賴 PLib 等第三方框架
- 輕量化設計，高相容性

### 文檔
- 完整的中文程式碼註解
- 詳細的 README.md 使用說明
- 開發維護指南 (DEVELOPMENT.md)
- 安裝指南 (INSTALLATION.md)

### 建置系統
- 自動生成 mod_info.yaml 配置檔案
- 正確的 DLL 參考配置
- 支援 .NET Framework 4.7.1

### 已知限制
- 僅支援遊戲版本 U55-663500+
- 按鍵無法自定義（固定為 [ 和 ] 鍵）
- 在大型基地中可能有輕微的性能影響

---

## 版本號說明

- **主版本號**：不向後相容的 API 變更
- **次版本號**：向後相容的功能新增
- **修訂版本號**：向後相容的問題修正

## 回報問題

如果發現任何問題或有功能建議，請：
1. 查看 [DEVELOPMENT.md](./DEVELOPMENT.md) 中的常見問題排解
2. 檢查是否為已知限制
3. 提供詳細的錯誤資訊和遊戲日誌

---

*版本歷史從 v1.0.0 開始記錄*
