# 開發紀錄

## v1.1.0 — 2026-03-21

### 背景
Steam Workshop 玩家回報模組有閃退問題，進行完整的程式碼審查與架構分析，並修復所有發現的崩潰原因與相關 bug。

---

### Agent Teams 架構

本專案使用 Claude Code agent-teams 進行協作開發，配置位於 `CCC/.claude/agents/`：

| Agent | 職責 |
|-------|------|
| `reviewer.md` | 程式碼審查 + 架構分析（對照 ONI PLib 主流做法評估合規性） |
| `developer.md` | 根據審查報告實作修復，最小化修改範圍 |
| `tester.md` | 靜態分析驗證 + 手動測試腳本設計（參考 ONI 社群測試做法） |

---

### 本次修復的問題

#### 🔴 CRITICAL — 崩潰修復

**C1：Harmony Postfix 缺少 try/catch**
- 位置：`CycleBuildingPatches.cs` L41, L60
- 問題：任何例外直接傳播至遊戲主迴圈導致崩潰
- 修復：兩個 Postfix 加上 `try/catch`，例外改為 `Debug.LogWarning`

**C2：SelectTool.Instance 無 null check**
- 位置：`BuildingCycler.cs` L168
- 問題：場景載入期間 `SelectTool.Instance` 可能為 null
- 修復：呼叫前加 null check，為 null 時直接 return

**C3：無限遞迴風險**
- 位置：`BuildingCycler.cs` + `CycleBuildingPatches.cs`
- 問題：`SelectItem()` → `SelectTool.Select()` → Postfix → `RefreshItemList()` 形成遞迴迴圈
- 修復：加入 `_isSelecting` 旗標，搭配 `try/finally` 確保旗標正確重置

**C4：Count == 0 時模運算除零**
- 位置：`BuildingCycler.cs` L117, L136
- 問題：`Count <= 1` 的防護允許 Count == 0 通過，造成 DivisionByZero
- 修復：改為 `Count < 2`

#### 🟡 效能改善

**H3：LINQ 每次重建三個暫存集合**
- 位置：`BuildingCycler.cs` L57-60
- 問題：`.Where().OrderBy().ToList()` 大量 GC 分配
- 修復：改用 `List.RemoveAll()` + `Sort()` in-place 操作，移除 `using System.Linq`

#### 🐛 Bug 修復

**Bug 1：選取原油等元素後按 `[` `]` 跳回前一個建築**
- 原因：`currentIndex = -1`（selectedItem 不在新列表中）時，`(-1+1) % count = 0` 跳到舊列表第 0 項
- 修復：`RefreshItemList` 中若 `currentIndex == -1` 則清空 `currentItemList`

**Bug 2：植物/掉落物被誤識別為建築類型**
- 原因：`GetItemTypeIdentifier` 將 `Building` 排在第一位，農田作物帶有 Building component 被錯誤分類
- 修復：識別順序改為 `MinionIdentity → CreatureBrain → Building → KPrefabID → fallback`

**Bug 3：SelectItem 遇無效物件時狀態不一致**
- 原因：item 無效時呼叫 `RefreshCurrentList()`，但此時 `SelectTool.Instance.selected` 不可靠
- 修復：改為直接清空 `currentItemList`、重置 `currentIndex = -1`、`currentItemType = ""`

---

### 架構分析摘要（Reviewer）

對照 Peter Han PLib 主流做法的評估結果：

| 面向 | 現況 | 主流做法 | 狀態 |
|------|------|----------|------|
| 按鍵綁定 | 硬編碼 `Input.GetKeyDown()` | PLib Actions（可重綁定） | ⚠️ TODO |
| 物件搜尋 | `FindObjectsOfType` 每次選取全掃 | 快取或事件驅動 | ⚠️ 已知限制 |
| Postfix 防護 | 加上 try/catch | ✅ 符合 |
| Null 安全 | 使用 `==` 而非 `?.`/`??` | ✅ 符合 |

---

### TODO（下一版本）

- [ ] **PLib Actions 整合**：將按鍵改用 `PActionManager.CreateAction()`，讓玩家可在遊戲選項中重新綁定
  - 需更新 `CycleItemsSelection.csproj` 加入 PLibActions 參考
  - 需更新 `Directory.Build.props` 設定 `<UsesPLib>true</UsesPLib>`
  - 在 `OnLoad()` 加入 `PUtil.InitLibrary()` 和 `new PActionManager().CreateAction(...)`
  - 參考：`ONIMods/BulkSettingsChange/BulkChangePatches.cs` L70-78

---

### 版本號管理

- 版本號在 `CycleItemsSelection.csproj` 的 `<FileVersion>` 和 `<AssemblyVersion>` 維護
- `mod_info.yaml` 由 build 系統自動生成，不需手動編輯
- Steam Workshop 版本號在重新上傳後才更新

### 測試腳本（Tester 提供）

遊戲內手動驗證清單：
1. 只有一個同類物件時按 `[` `]` — 不崩潰、無反應
2. 選取農田作物後按 `]` — 不跳到農田建築
3. 選取掉落礦石後按 `]` — 不跳到建築
4. 拆除建築 B 後按 `]` — 不崩潰，列表正確更新
5. 載入存檔後立刻按 `]` — 不崩潰
6. 選取原油後按 `]` — 不跳回前一個建築（回歸測試）
7. 查看 `%USERPROFILE%\Documents\Klei\OxygenNotIncluded\Player.log` 確認無 NullReferenceException
