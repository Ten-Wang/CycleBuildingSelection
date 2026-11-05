# 開發紀錄

## v1.2.0 — 2026-11-05

### 背景
- 2025 年 7 月有玩家回報模組造成卡頓（大型基地中每次點選都會重建物件列表）。
- 2025 年 9 月 Steam 留言回報「容易閃退」，但無法重現，且留言者沒有附上日誌，因此無法定位原因。v1.2 只處理已確認的問題，不針對這份回報做推測性修改。
- 作者決定將 CycleBuildingSelection 視為已完成的工具，進入維護模式：只修 bug、處理效能與遊戲更新相容性；除非玩家提出需求，否則不加新功能。
- PLib 按鍵綁定（v1.1 的 TODO）延後，直到有玩家提出需求再處理。

---

### 本次變更
- **效能**：移除 `SelectTool.Select` 的 Postfix，點選時不再重建列表。只有按下 `[` / `]` 且目前選取的物件不是模組上次選取的物件時才掃描；重複按鍵使用快取。`_isSelecting` 旗標一併移除。
- **新增**：循環只包含與目前選取物件位於同一顆星球的物件（Spaced Out!）。原版不受影響。
- **穩定性**：按鍵時略過已銷毀或無效的項目，不再整批重設。
- **API**：改用 Unity 6 的 `FindObjectsByType(FindObjectsSortMode.None)`，取代已棄用的 `FindObjectsOfType`。
- **新增**：長按 `[` / `]` 加速連續切換（0.5 秒後開始，間隔 0.3 秒起每次縮短 15%，最快 0.1 秒）。作者實際遊玩時提出的需求；曾試過等加速度公式版本，手感上不需要，維持此版。
- **建置**：目標框架改為 `net48`，遊戲 DLL 改由 `GameFolder` 屬性指定，輸出目錄精簡為 `bin/Debug/net48/`（僅含 dll、pdb、mod_info.yaml），`minimumSupportedBuild` 更新為 744825，命名空間改為 `CycleItemsSelection`。Debug 建置會產生標題帶 `[DEV]` 的 `mod.yaml` 並自動部署到 Local mods 資料夾。
- 版本號 1.2.0.0。

### 遊戲內測試結果（2026-11-05，U59-744825）
- ✅ 載入 `Cycle Items Selection [DEV]`，日誌出現 `Found 25 items of type prefab:PrickleFlower on world 0`，無錯誤或警告
- ✅ 輕點只切換一個、長按加速切換、一般點選不卡、不會跳到其他星球
- ❌ **長按放開後仍會多播幾次音效**（切換本身已停止）。推測原因：每次切換播兩次音效（`SelectTool.Select` 本身一次 + 手動 `HUD_Click` 一次），長按最快每秒 20 個音效造成排隊。預計在下一步重構時修正，**修正前不上傳 Steam**。

### 重構後遊戲內測試結果（2026-11-05，U59-744825）
- 反編譯遊戲確認實際是**三個**音效：`Select` 的 `Select_full`（只在滑鼠懸停可選物件時播）、手動 `HUD_Click`、`SetTargetPos` 的 `Click_Notification`。改為只播一個自己控制的 `HUD_Click`
- ❌ 第一版節流（0.15 秒）讓部分切換沒有聲音，**節奏與切換對不上** → 改成每次切換都播一聲（節流只作為 0.09 秒的安全網）
- ✅ 音效節奏與切換一致、**放開後沒有尾音**（原本考慮的「放開時停止音效」不需要）
- ✅ PrefabTag 類型識別：牧場站、氧氣面罩櫃、磚塊、洗手台、空氣過濾器、黏土（掉落物）、蘑菇（植物，10 株）分類正確，無錯誤
- ⏳ 尚待驗證：施工中建築與完成建築分開循環；一般與仿生複製人一起循環
- 備註：出現 `gameobject:WorldSelectionCollider`（無 `KPrefabID` 的物件，走備援命名），舊版同樣如此，非重構造成

設計理由與架構說明請見 [ARCHITECTURE.md](./ARCHITECTURE.md)。

---

### 測試清單
- 沿用 v1.1 的 7 項測試清單
- 大型基地中連續按 `]` — 不卡頓
- Spaced Out 存檔中有 2 個以上小行星 — 循環只停留在目前所在的小行星
- 一般遊戲中大量點選各種物件 — 模組不造成卡頓
- 查看 `%USERPROFILE%\AppData\LocalLow\Klei\Oxygen Not Included\Player.log`，應能找到 `[CycleItemsSelection] Found N items of type X on world W`

> 註：v1.1 測試清單第 7 項的日誌路徑已更正為上述路徑（原寫為 `Documents\Klei\OxygenNotIncluded\Player.log`，有誤）。

---

### 待辦
- [ ] 回覆 2025 年 9 月的 Steam 閃退留言，請玩家附上 `Player.log`
- [ ] 在 Steam 頁面說明中加入「回報問題請附 Player.log」
- [ ] 開啟 Steam Workshop 留言的 email 通知

---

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
7. 查看 `%USERPROFILE%\AppData\LocalLow\Klei\Oxygen Not Included\Player.log` 確認無 NullReferenceException
