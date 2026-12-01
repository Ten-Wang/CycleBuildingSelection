# Cycle Items Selection

[![Subscribers](https://img.shields.io/steam/subscriptions/3530422557?label=Subscribers)](https://steamcommunity.com/sharedfiles/filedetails/?id=3530422557) [![Favorites](https://img.shields.io/steam/favorites/3530422557?label=Favorites)](https://steamcommunity.com/sharedfiles/filedetails/?id=3530422557) [![Updated](https://img.shields.io/steam/update-date/3530422557?label=Updated)](https://steamcommunity.com/sharedfiles/filedetails/?id=3530422557) [![Downloads](https://img.shields.io/steam/downloads/3530422557?label=Downloads)](https://steamcommunity.com/sharedfiles/filedetails/?id=3530422557) [![Game](https://img.shields.io/badge/ONI-U59--744825%2B-blue)](https://steamcommunity.com/sharedfiles/filedetails/?id=3530422557) [![Spaced Out!](https://img.shields.io/badge/Spaced%20Out!-compatible-brightgreen)](https://steamcommunity.com/sharedfiles/filedetails/?id=3530422557) [![tests](https://github.com/Ten-Wang/CycleBuildingSelection/actions/workflows/tests.yml/badge.svg)](https://github.com/Ten-Wang/CycleBuildingSelection/actions/workflows/tests.yml) [![License](https://img.shields.io/github/license/Ten-Wang/CycleBuildingSelection)](https://github.com/Ten-Wang/CycleBuildingSelection/blob/master/LICENSE)

**缺氧（Oxygen Not Included）物品循環選擇外掛**

*中文 | [English](README_EN.md)*

## 功能描述

這個外掛允許玩家使用方括號按鍵 `[` 和 `]` 來快速循環選擇當前地圖上相同類型的所有可選擇物件，包括建築物、複製人、動物、植物等。

### 主要功能
- **`[` 鍵**：選擇上一個相同類型的物品
- **`]` 鍵**：選擇下一個相同類型的物品
- **智能排序**：物品按照螢幕位置從左到右、從上到下排序
- **環形循環**：到達最後一個物品時會循環回到第一個
- 只在目前所在的星球內循環（Spaced Out）
- **視覺回饋**：自動將攝影機移動到新選中的物品位置
- **偵錯支援**：包含詳細的日誌輸出便於問題排查

## 技術實現方案

### 核心架構
1. **按鍵監聽系統**
   - 使用 Unity Input 系統直接監聽按鍵
   - 在 Game.Update 中檢測 `[` 和 `]` 按鍵事件
   - 無需額外的按鍵綁定框架

2. **建築物檢索系統**
   ```csharp
   // 核心邏輯：獲取相同類型物件列表（僅在按下 [ 或 ] 且目前選取的物件不是模組上次選取的物件時執行）
   private static void RebuildList(KSelectable selectedItem)
   {
       // 1. 獲取當前物件的類型識別碼（支援建築物、複製人、動物等）
       // 2. 搜尋場景中所有相同類型、且位於同一星球（Spaced Out）的物件
       // 3. 按位置排序（從上到下，從左到右）
       // 4. 更新內部物件列表
   }
   ```

3. **選擇切換系統**
   ```csharp
   // 切換到下一個/上一個物件
   private static void SelectItem(KSelectable item)
   {
       // 1. 驗證物件有效性
       // 2. 使用 SelectTool.Instance.Select 選擇物件
       // 3. 移動攝影機到目標位置
       // 4. 播放選擇音效（如果可用）
   }
   ```

### 實現細節

#### 1. 主要補丁類 (CycleBuildingPatches.cs)
```csharp
public sealed class CycleItemsPatches : KMod.UserMod2
{
    public override void OnLoad(Harmony harmony)
    {
        base.OnLoad(harmony);
        Debug.Log("[CycleItemsSelection] Mod loaded successfully!");
    }

    // 監聽遊戲更新循環中的按鍵輸入
    [HarmonyPatch(typeof(Game), "Update")]
    public static class Game_Update_Patch
    {
        static void Postfix()
        {
            if (UnityEngine.Input.GetKeyDown(KeyCode.LeftBracket))
                ItemCycler.CyclePrevious();
            else if (UnityEngine.Input.GetKeyDown(KeyCode.RightBracket))
                ItemCycler.CycleNext();
        }
    }
}
```

#### 2. 物品循環管理器 (BuildingCycler.cs)
```csharp
public static class ItemCycler
{
    private static List<KSelectable> currentBuildingList = new List<KSelectable>();
    private static int currentIndex = -1;
    private static string currentBuildingType = "";

    // 重新整理建築物列表並排序
    public static void RefreshBuildingList(KSelectable selectedBuilding)
    {
        // 搜尋所有相同類型的物品
        var building = selectedBuilding.GetComponent<Building>();
        var prefabTag = building.Def.PrefabID;
        var allBuildings = Object.FindObjectsByType<Building>(FindObjectsSortMode.None);
        
        // 篩選並排序
        currentBuildingList = allBuildings
            .Where(b => b.Def.PrefabID == prefabTag && 
                       b.GetComponent<KSelectable>() != null &&
                       b.gameObject.activeInHierarchy)
            .Select(b => b.GetComponent<KSelectable>())
            .OrderBy(b => b.transform.position, new PositionComparer())
            .ToList();
    }

    // 位置比較器：先上下，後左右
    private class PositionComparer : IComparer<Vector3>
    {
        public int Compare(Vector3 a, Vector3 b)
        {
            int yCompare = b.y.CompareTo(a.y); // 從上到下
            return yCompare != 0 ? yCompare : a.x.CompareTo(b.x); // 從左到右
        }
    }
}
```

### 觸發時機與效能
- **單一 Harmony 補丁**：只有一個 `Game.Update` 的 Postfix 負責偵測 `[` / `]`。模組不再修補 `SelectTool.Select`，點選物件時不做任何額外工作。
- **按需建立列表**：只有在按下 `[` / `]`，且目前選取的物件不是模組上次選取的物件時，才會掃描場景重建列表；重複按鍵沿用快取的列表。
- **同一星球限定**：只納入與目前選取物件位於同一顆星球（小行星）的物件（Spaced Out!）；原版遊戲不受影響。
- **略過無效項目**：按鍵時會略過已銷毀或無效的物件。

設計理由請見 [ARCHITECTURE.md](./ARCHITECTURE.md)。

### 排序算法
物件按以下規則排序：
1. **Y 座標**（從上到下）：高度較高的物件排在前面
2. **X 座標**（從左到右）：Y 座標相同時，位置較左的物件排在前面

### 支援的物件類型
- **建築物**：電線、管線、機器、裝飾等
- **複製人**：所有複製人都會被視為同一類型
- **動物**：按物種分類（如哈奇、小鼠等）
- **植物**：按植物種類分類
- **其他物件**：所有具有 KSelectable 組件的物件

## 相容性

### 支援版本
- **遊戲版本**：U59-744825+
- **平台支援**：Steam、Epic Games Store
- **DLC 相容**：✅ 原版（Vanilla）、✅ Spaced Out! DLC
- **配置狀態**：已修正 DLC 相容性設定，支援所有版本

### 依賴項目
- **.NET Framework 4.8**：遊戲要求的運行時版本
- **Harmony**：用於遊戲邏輯注入
- **Unity Engine**：使用 Unity 的 Input 系統

### 技術特點
- **輕量化設計**：不依賴 PLib 等第三方框架
- **直接整合**：使用 Unity 原生 Input 系統
- **高相容性**：與大部分外掛相容
- **詳細註解**：程式碼包含完整的中文註解，便於理解和維護

## 使用方式

1. **安裝外掛**：將 `CycleItemsSelection.dll` 放置到 Local mods 資料夾
2. **啟動遊戲**：在 Mod 選單中啟用 "Cycle Items Selection"
3. **使用功能**：
   - 選擇任意可選擇物件（如建築物、複製人、動物、植物等）
   - 按 `[` 鍵選擇上一個相同物品
   - 按 `]` 鍵選擇下一個相同物品
   - 觀察攝影機自動移動到新選中的物品

## 開發狀態

### ✅ 已完成功能
- [x] 專案架構設計
- [x] 按鍵監聽實現
- [x] 建築物檢索系統
- [x] 基本循環功能
- [x] 攝影機跟隨
- [x] 排序算法
- [x] 編譯驗證

## 參考資源

本外掛開發參考了以下優秀的開源專案：

- **[KleiWork](https://github.com/DolphinWing/KleiWork)** - Klei 遊戲相關的 Mod 開發參考
- **[ONIMods](https://github.com/peterhaneve/ONIMods)** - 缺氧遊戲 Mod 開發的最佳實踐範例

## 檔案結構

```
CycleItemsSelection/
├── README.md                      # 專案說明文件（中文）
├── README_EN.md                   # 專案說明文件（英文）
├── DEVELOPMENT.md                 # 開發維護指南
├── INSTALLATION.md                # 安裝與驗證指南
├── CHANGELOG.md                   # 版本變更記錄
├── CycleItemsSelection.csproj     # 專案檔案
├── Directory.Build.props          # 建置屬性
├── Directory.Build.targets        # 建置目標
├── Preview.png                    # 外掛預覽圖
├── src/
│   ├── CycleBuildingPatches.cs    # 主要 Harmony 補丁
│   ├── BuildingCycler.cs          # 物品循環管理器
│   └── CycleItemsStrings.cs       # 字串資源
└── bin/Debug/net48/
    ├── CycleItemsSelection.dll    # 編譯後的外掛檔案
    └── mod_info.yaml              # 遊戲相容性配置
```

## 除錯資訊

外掛包含詳細的除錯日誌，可在遊戲日誌中查看：
- `[CycleItemsSelection] Mod loaded successfully!` - 外掛載入成功
- `[CycleItemsSelection] Found X items of type Y on world W` - 找到的物品數量
- `[CycleItemsSelection] Selecting building at (x,y,z)` - 選擇物品位置
- `[CycleItemsSelection] Not enough buildings to cycle` - 物品數量不足

## 📖 相關文檔

- **[DEVELOPMENT.md](./DEVELOPMENT.md)** - 開發維護指南，包含完整的開發流程和問題排解
- **[INSTALLATION.md](./INSTALLATION.md)** - 安裝指南和常見問題
- **[CHANGELOG.md](./CHANGELOG.md)** - 版本變更記錄

## 🔧 開發者資訊

如果你想要修改或維護這個外掛，請參閱 **[DEVELOPMENT.md](./DEVELOPMENT.md)**，其中包含：
- 完整的開發環境設定
- DLC 相容性配置指南
- 建置系統說明
- 常見問題排解方案
- 程式碼結構解析

## 授權

MIT License - 允許自由使用、修改和分發

## 貢獻

歡迎提交 Issue 和 Pull Request 來改進這個外掛！

開發相關問題請參考 [DEVELOPMENT.md](./DEVELOPMENT.md) 中的指南。
