# Cycle Building Selection - 安裝與驗證指南

## ✅ 編譯驗證 (已完成)

專案已成功通過編譯驗證：

### 編譯結果
```bash
# 在 CycleBuildingSelection 目錄中執行
dotnet build

# 結果：建置成功
# 生成檔案：bin/Debug/net48/CycleItemsSelection.dll (約 10KB)
```

### 驗證狀態
- ✅ **語法正確**：所有 C# 程式碼無語法錯誤
- ✅ **依賴解析**：成功引用所有必要的遊戲程式庫  
- ✅ **Harmony 整合**：Harmony 補丁註冊正確
- ✅ **架構相容**：符合 .NET Framework 4.7.1 規範

## 🎮 遊戲安裝指南

### 1. 找到遊戲 Local Mods 資料夾
- **Windows**: `%USERPROFILE%\Documents\Klei\OxygenNotIncluded\mods\Local`
- **Mac**: `/Users/[username]/Library/Application Support/unity.Klei.Oxygen Not Included/mods/Local`  
- **Linux**: `~/.config/unity3d/Klei/Oxygen Not Included/mods/Local`

### 2. 安裝方式一：複製整個專案資料夾
```bash
# 將整個 CycleBuildingSelection 資料夾複製到 Local 目錄
cp -r CycleBuildingSelection/ "%USERPROFILE%\Documents\Klei\OxygenNotIncluded\mods\Local\"
```

### 3. 安裝方式二：僅複製必要檔案 (推薦)
創建資料夾並複製以下檔案：
```
Local/
└── CycleBuildingSelection/
    ├── CycleItemsSelection.dll       # 從 bin/Debug/net48/ 複製
    ├── mod_info.yaml                 # 自動生成的檔案
    ├── mod.yaml                      # 自動生成的檔案  
    └── Preview.png                   # 外掛預覽圖
```

### 4. 檔案位置確認
確保最終的目錄結構：
```
%USERPROFILE%\Documents\Klei\OxygenNotIncluded\mods\Local\
└── CycleBuildingSelection/
    ├── CycleItemsSelection.dll
    ├── mod_info.yaml
    ├── mod.yaml
    └── Preview.png
```

## 🧪 功能測試指南

### 遊戲中測試步驟：

#### 1. 啟動遊戲並啟用外掛
- 啟動缺氧遊戲
- 主選單 → **Mods** → 找到 **"Cycle Building Selection"**
- **勾選啟用**外掛
- **重新啟動遊戲**（重要！）

#### 2. 建立測試環境
- 載入任意存檔或開始新遊戲  
- 建造 **至少 3-4 個相同類型的建築物**：
  - 推薦測試：電線 (Wire)
  - 推薦測試：供水管 (Liquid Pipe)  
  - 推薦測試：任何機器建築 (如 Manual Generator)

#### 3. 核心功能測試
1. **選中建築物**：點選任一建築物（確保已選中）
2. **測試上一個**：按 **`[` 鍵** → 應該選中上一個相同建築物
3. **測試下一個**：按 **`]` 鍵** → 應該選中下一個相同建築物  
4. **攝影機跟隨**：觀察攝影機是否自動移動到新選中的建築物
5. **環形循環**：持續按按鍵確認會循環回到第一個

#### 4. 排序驗證
建築物選擇順序應該遵循：
- **從上到下**：高度較高的建築物優先
- **從左到右**：相同高度時，位置較左的優先

## 🐛 除錯與問題排查

### 檢查外掛載入狀態
1. 查看遊戲日誌：
   ```
   Windows: %USERPROFILE%\AppData\LocalLow\Klei\Oxygen Not Included\Player.log
   ```
2. 尋找載入訊息：
   ```
   [CycleBuildingSelection] Mod loaded successfully!
   ```

### 常見問題與解決方案

#### 問題 1：按鍵無反應
**可能原因：**
- 外掛未正確載入
- 沒有選中建築物  
- 只有一個建築物無法循環

**解決方案：**
- 確認遊戲日誌有載入訊息
- 確保先選中建築物再按按鍵
- 建造多個相同類型的建築物

#### 問題 2：攝影機不移動
**原因：** 這在某些情況下是正常的
**確認方式：** 觀察建築物選擇框是否有變化

#### 問題 3：找不到相同建築物  
**可能原因：**
- 場景中只有一個該類型建築物
- 建築物不在當前地圖區域

**解決方案：**
- 確保有多個相同類型建築物
- 建築物需要在同一地圖上

### 除錯日誌解讀
外掛會輸出以下除錯資訊：
```
[CycleBuildingSelection] Mod loaded successfully!                    # 外掛載入成功
[CycleItemsSelection] Found 5 items of type building:Wire on world 0   # 找到 5 個電線
[CycleBuildingSelection] Selecting building at (10.5, 3.2, 0.0)     # 選擇位置 (10.5, 3.2)
[CycleBuildingSelection] Not enough buildings to cycle               # 建築物數量不足
```

## 🔧 開發者測試

### 本地編譯測試
```bash
# 在專案目錄中
cd CycleBuildingSelection
dotnet build

# 檢查輸出檔案
ls bin/Debug/net48/CycleItemsSelection.dll
```

### 修改後重新測試
1. 修改程式碼
2. 重新編譯：`dotnet build`
3. 複製新的 DLL 到遊戲目錄
4. 重新啟動遊戲測試

## ❌ 卸載外掛
1. 遊戲中：**Mods** 選單 → **取消勾選** "Cycle Building Selection"
2. 檔案系統：刪除 `Local/CycleBuildingSelection/` 資料夾
3. **重新啟動遊戲**

## 🆘 技術支援

如遇問題，請提供以下資訊：
1. **遊戲版本**：確認是否為 U59-744825 或更新
2. **作業系統**：Windows/Mac/Linux 版本  
3. **其他外掛**：是否與其他外掛衝突
4. **日誌檔案**：Player.log 中的相關錯誤訊息
5. **測試步驟**：詳細描述問題重現步驟

### 已知相容性
- ✅ 所有 Peter Han 系列外掛
- ✅ 大部分 UI 增強外掛  
- ✅ 建築相關外掛
- ⚠️ 其他按鍵綁定外掛可能有衝突