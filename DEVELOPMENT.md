# ONI Mod 開發指南

這是 CycleBuildingSelection 外掛的開發維護指南，記錄了完整的開發流程和常見問題解決方案。

> 架構與設計理由請見 [ARCHITECTURE.md](./ARCHITECTURE.md)。

## 🚀 快速開始

### 環境需求
- **.NET Framework 4.8**（專案目標框架為 `net48`）
- **Visual Studio** 或 **dotnet CLI**
- **ONI 遊戲本體**（已安裝於 Steam；建置時直接參考其 `OxygenNotIncluded_Data\Managed` 資料夾中的 DLL）

### 專案結構
```
CycleBuildingSelection/
├── ARCHITECTURE.md                # 架構與設計理由
├── CHANGELOG.md                   # 版本變更記錄
├── DEVELOPMENT.md                 # 本開發指南
├── DEVLOG.md                      # 開發紀錄
├── README.md                      # 使用者說明文件
├── CycleItemsSelection.csproj     # 專案檔案
├── Directory.Build.props          # 建置屬性配置（含 GameFolder 設定）
├── Directory.Build.targets        # 建置目標配置
├── docs/
│   └── architecture.html          # 視覺化架構圖
├── src/                           # 原始碼資料夾
│   ├── ModEntry.cs                # 進入點與 Harmony 補丁
│   ├── ItemCycler.cs              # 核心邏輯（掃描、選取、鏡頭、音效）
│   ├── ItemTypeIdentifier.cs      # 類型識別
│   ├── KeyRepeater.cs             # 長按重複計時（純邏輯）
│   ├── SoundThrottle.cs           # 音效節流（純邏輯）
│   └── CycleMath.cs               # 索引與排序運算（純邏輯）
├── tests/
│   └── CycleItemsSelection.Tests/ # xunit 單元測試
└── bin/Debug/net48/               # 建置輸出（CycleItemsSelection.dll、.pdb、mod_info.yaml）
```

## 🔧 完整開發流程

### 1. 初始問題診斷

當遇到 "不相容的 DLC 配置" 或其他錯誤時：

```bash
# 檢查專案配置檔案
- CycleItemsSelection.csproj
- Directory.Build.props
- Directory.Build.targets
```

**關鍵檢查點：**
- SupportedContent 格式是否正確
- DLL 參考路徑是否存在
- 建置目標是否正確配置

### 2. DLC 相容性配置

#### 支援所有版本（推薦）
```xml
<!-- Directory.Build.props -->
<SupportedContent>VANILLA_ID, EXPANSION1_ID</SupportedContent>

<!-- CycleItemsSelection.csproj -->
<Platforms>Vanilla;Mergedown</Platforms>
```

#### 其他常見配置
```xml
<!-- 僅支援原版 -->
<SupportedContent>VANILLA_ID</SupportedContent>

<!-- 僅支援 DLC -->
<SupportedContent>EXPANSION1_ID</SupportedContent>
<RequiredDLCs>EXPANSION1_ID</RequiredDLCs>

<!-- 支援所有內容 -->
<SupportedContent></SupportedContent>
```

### 3. 建置系統配置

#### DLL 參考路徑配置（GameFolder）
遊戲 DLL 直接從已安裝的遊戲參考，因此建置時永遠對應目前的遊戲版本。路徑由 `Directory.Build.props` 中的 `GameFolder` 屬性決定：
```xml
<!-- Directory.Build.props -->
<GameFolder Condition="'$(GameFolder)' == ''">C:\Program Files (x86)\Steam\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed</GameFolder>

<Reference Include="Assembly-CSharp" HintPath="$(GameFolder)\Assembly-CSharp.dll" />
<Reference Include="0Harmony" HintPath="$(GameFolder)\0Harmony.dll" />
<!-- 其他必要的 DLL 參考... -->
```
- 預設使用 Steam 預設安裝路徑；若遊戲安裝在其他位置，建置時可覆寫：`dotnet build -p:GameFolder="D:\...\OxygenNotIncluded_Data\Managed"`
- 參考的遊戲 DLL 設定為 `Private=false`，不會複製到輸出目錄

#### mod_info.yaml 自動生成
```xml
<!-- Directory.Build.targets -->
<Target Name="WriteModInfoFile" AfterTargets="Build">
  <PropertyGroup>
    <ModInfoFile>$(OutputPath)\mod_info.yaml</ModInfoFile>
  </PropertyGroup>
  <ItemGroup>
    <ModInfoFileContent Include="minimumSupportedBuild: $(LastWorkingBuild)"/>
    <ModInfoFileContent Include="version: $(FileVersion)"/>
    <ModInfoFileContent Include="APIVersion: $(APIVersion)"/>
    <ModInfoFileContent Include="supportedContent: $(SupportedContent)" Condition="'$(SupportedContent)' != ''"/>
  </ItemGroup>
  <WriteLinesToFile File="$(ModInfoFile)" Overwrite="true" Lines="@(ModInfoFileContent)"/>
</Target>
```

### 4. 建置與測試

#### 標準建置流程
```bash
# 清理舊建置
dotnet clean

# 重新建置
dotnet build

# 檢查輸出檔案
ls bin/Debug/net48/
```

#### 預期輸出檔案
- `CycleItemsSelection.dll` - 主要外掛檔案
- `CycleItemsSelection.pdb` - 偵錯符號
- `mod_info.yaml` - 遊戲相容性配置
- 輸出目錄不應包含遊戲 DLL（若出現表示 `Private=false` 設定失效）

#### mod_info.yaml 驗證
```yaml
minimumSupportedBuild: 744825
version: "1.2.0.0"
APIVersion: 2
supportedContent: VANILLA_ID, EXPANSION1_ID
```

### 5. 程式碼維護

#### 註解標準
- **中文註解** - 所有程式碼包含完整中文說明
- **XML 文檔** - 使用 `<summary>` 標籤說明類別和方法
- **inline 註解** - 複雜邏輯包含逐行說明

#### 程式碼結構
```csharp
/// <summary>
/// 類別或方法的簡要說明
/// 詳細的功能描述和使用方式
/// </summary>
/// <param name="parameter">參數說明</param>
public static void ExampleMethod(Type parameter) {
    // 具體實現的註解說明
}
```

## 🐛 常見問題排解

### 問題 1：DLC 不相容錯誤

**症狀：** 遊戲顯示 "不相容的 DLC 配置"

**解決方案：**
1. 檢查 `Directory.Build.props` 中的 `SupportedContent`
2. 確保格式為：`VANILLA_ID, EXPANSION1_ID`（注意空格）
3. 重新建置並檢查 `mod_info.yaml` 是否正確生成

### 問題 2：建置失敗 - 找不到組件

**症狀：** `error CS0246: 找不到類型或命名空間名稱`

**解決方案：**
1. 確認遊戲已安裝，且 `GameFolder` 指向的 `OxygenNotIncluded_Data\Managed` 資料夾中存在 `Assembly-CSharp.dll`
2. 若遊戲安裝在非預設路徑，建置時加上 `-p:GameFolder="..."` 覆寫
3. 若 Harmony 出現 .NET 4.8 相關警告，確認專案目標框架為 `net48`

### 問題 3：mod_info.yaml 未生成

**症狀：** 輸出目錄中沒有 `mod_info.yaml` 檔案

**解決方案：**
1. 檢查 `Directory.Build.targets` 中的 `WriteModInfoFile` 目標
2. 確認使用 `$(OutputPath)` 而非 `$(IntermediateOutputPath)`
3. 使用 `AfterTargets="Build"` 確保在建置後執行

### 問題 4：遊戲中 Mod 不顯示

**症狀：** Mod 選單中看不到外掛

**解決方案：**
1. 確認檔案已複製到正確的 Local Mods 資料夾
2. 檢查 `mod_info.yaml` 和 `CycleItemsSelection.dll` 在同一目錄
3. 重新啟動遊戲

### 問題 5：上傳後 Steam 版在自己的遊戲裡還是舊版

**症狀：** 工作坊已更新，但 `Player.log` 仍是舊版的訊息格式（v1.2 起為 `Found N items of type X on world W`）

**原因與解決方案（2026-11-05 v1.2.0 發佈時遇到）：**
1. Steam 用戶端還沒抓到更新：從系統匣完全結束 Steam 再重開，確認「管理下載」有下載缺氧工作坊項目
2. 遊戲在 Steam 下載完成前啟動過：遊戲會把新版本號寫進 `mods.json`，卻保留舊的檔案副本，之後不再重新複製。**關閉遊戲**後刪除 `%USERPROFILE%\Documents\Klei\OxygenNotIncluded\mods\Steam\3530422557\`，再開遊戲即會從 Steam 重新複製
3. 確認方式：Steam 下載的檔案在 `Steam\steamapps\workshop\content\457140\3530422557\*_legacy.bin`（zip 格式），可用 `unzip -p <檔案> mod_info.yaml` 查看版本

### 問題 6：上傳後工作坊介紹被改掉

**原因：** 上傳工具的 **Description 欄位就是工作坊頁面的介紹**，不是更新註記；勾選「Update Details」就會覆蓋介紹。

**解決方案：** 只更新檔案時不要勾「Update Details」。更新註記要在上傳後到工作坊網頁「更新註記」分頁編輯。可用 Steam API 確認目前的介紹內容：
```
curl -s -X POST -d "itemcount=1&publishedfileids[0]=3530422557" https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/
```

## 📁 檔案配置範本

### CycleItemsSelection.csproj
```xml
<?xml version="1.0" encoding="utf-8"?>
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <AssemblyTitle>Cycle Building Selection</AssemblyTitle>
    <FileVersion>1.2.0.0</FileVersion>
    <RootNamespace>CycleItemsSelection</RootNamespace>
    <Description>Allows cycling through similar buildings using [ and ] keys.</Description>
    <AssemblyVersion>1.2.0.0</AssemblyVersion>
    <LastWorkingBuild>744825</LastWorkingBuild>
    <Platforms>Vanilla;Mergedown</Platforms>
  </PropertyGroup>
</Project>
```

### Directory.Build.props（關鍵部分）
```xml
<PropertyGroup>
  <SupportedContent>VANILLA_ID, EXPANSION1_ID</SupportedContent>
  <LastWorkingBuild>744825</LastWorkingBuild>
  <DistributeMod>true</DistributeMod>
  <APIVersion>2</APIVersion>
</PropertyGroup>

<ItemGroup>
  <Reference Include="Assembly-CSharp" HintPath="$(GameFolder)\Assembly-CSharp.dll" />
  <!-- 其他 DLL 參考 -->
</ItemGroup>
```

## 🔄 版本更新流程

1. **更新程式碼** - 修改 `.cs` 檔案
2. **更新版本號** - 修改 `CycleItemsSelection.csproj` 的 `<FileVersion>` 和 `<AssemblyVersion>`
3. **更新建置編號** - 每次遊戲大改版後：更新 `<LastWorkingBuild>` 並重新建置
3.5. **單元測試** - 執行 `dotnet test tests/CycleItemsSelection.Tests`，必須全部通過才進行遊戲內測試（不需要安裝遊戲）
4. **建置** - 執行 `dotnet build`（Debug），`mod_info.yaml` 會自動更新版本號，並**自動部署**到 `%USERPROFILE%\Documents\Klei\OxygenNotIncluded\mods\Local\CycleItemsSelection\`（可用 `-p:LocalModFolder="..."` 覆寫）
5. **遊戲測試** - 在 mod 選單啟用標題帶 **`[DEV]`** 的 `Cycle Items Selection [DEV]`、停用 Steam 版 `CycleItemsSelection / 相同物品切換選擇`，重新啟動遊戲。確認 `Player.log` 出現 `on world` 字樣的 `Found ...` 訊息，代表跑的是新版
6. **文檔更新** - 更新 CHANGELOG.md（和 README.md 如有必要）
7. **上傳 Steam** - 見下方流程

## 🚀 Steam Workshop 上傳流程

### 工具
- **Oxygen Not Included Mod Uploader**：Steam 上的獨立工具（App ID 636750，在 Steam 收藏庫的「工具」中），不在遊戲資料夾內。安裝位置在 Steam 遊戲庫底下：
  ```
  <Steam 遊戲庫>\steamapps\common\OxygenNotIncludedUploader\OniUploader64.exe
  ```

### 上傳步驟
1. 執行 `dotnet build -c Release`（Release 不會加 `[DEV]` 標題，也不會部署到 Local 資料夾）
2. 在 repo 外建立乾淨的上傳資料夾（例如 `CCC\upload\CycleItemsSelection_v<版本>\`），只放 `bin/Release/net48/` 的 `CycleItemsSelection.dll`、`mod_info.yaml`，以及專案根目錄的 `preview.png`；確認 `mod_info.yaml` 版本號正確。**不要放 `mod.yaml`**：Steam 上的版本從未包含它，避免上傳工具或遊戲改用其中的標題
3. 執行 `OniUploader64.exe`，選擇現有物品（ID 3530422557）更新，不要建立新物品
4. 選擇上一步的上傳資料夾。**不要**上傳 Local mod 資料夾（裡面的 `mod.yaml` 標題帶 `[DEV]`），也不要上傳 `bin/Debug/`
5. 填寫更新說明（建議貼上 CHANGELOG.md 的對應條目）
6. 上傳完成後至 Steam Workshop 頁面確認版本號已更新

### 注意事項
- Steam Workshop 顯示的版本號來自 `mod_info.yaml`，只有重新上傳後才會更新
- `mod_info.yaml` 由 build 系統自動生成，**不需手動編輯**

## 📋 發佈檢查清單

- [ ] 程式碼編譯無錯誤無警告
- [ ] 所有 `.cs` 檔案包含完整註解
- [ ] `mod_info.yaml` 正確生成且格式正確
- [ ] DLC 相容性設定正確
- [ ] 在遊戲中測試功能正常
- [ ] README.md 資訊更新
- [ ] 版本號正確標記

## 🆘 需要協助時

如果遇到無法解決的問題，請提供以下資訊：

1. **錯誤截圖** - 遊戲中的錯誤訊息
2. **建置日誌** - `dotnet build` 的完整輸出
3. **遊戲日誌** - `Player.log` 中相關的錯誤訊息
4. **檔案內容** - 相關配置檔案的完整內容

## 📚 相關資源

- [ONI Modding Wiki](https://github.com/aki-art/ONI-Mods/wiki) - 官方 Mod 開發指南
- [Harmony Documentation](https://harmony.pardeike.net/) - Harmony 補丁框架文檔
- [Unity Scripting API](https://docs.unity3d.com/ScriptReference/) - Unity 引擎 API 參考

---

*最後更新：2026-11-05*
*適用版本：ONI U59-744825+*