# ONI Mod 開發指南

這是 CycleBuildingSelection 外掛的開發維護指南，記錄了完整的開發流程和常見問題解決方案。

## 🚀 快速開始

### 環境需求
- **.NET Framework 4.7.1** 或更高版本
- **Visual Studio** 或 **dotnet CLI**
- **ONI 遊戲本體** 和相關 DLL 檔案

### 專案結構
```
CycleBuildingSelection/
├── DEVELOPMENT.md              # 本開發指南
├── README.md                   # 使用者說明文件
├── CycleBuildingSelection.csproj  # 專案檔案
├── Directory.Build.props       # 建置屬性配置
├── Directory.Build.targets     # 建置目標配置
├── src/                        # 原始碼資料夾
│   ├── CycleBuildingPatches.cs    # Harmony 補丁
│   ├── BuildingCycler.cs          # 核心邏輯
│   └── CycleBuildingStrings.cs    # 字串資源
└── bin/Debug/net471/           # 建置輸出（包含 mod_info.yaml）
```

## 🔧 完整開發流程

### 1. 初始問題診斷

當遇到 "不相容的 DLC 配置" 或其他錯誤時：

```bash
# 檢查專案配置檔案
- CycleBuildingSelection.csproj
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

<!-- CycleBuildingSelection.csproj -->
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

#### DLL 參考路徑配置
```xml
<!-- Directory.Build.props 中的正確格式 -->
<Reference Include="Assembly-CSharp" HintPath="C:\Users\...\ONIMods\Lib\Assembly-CSharp.dll" />
<Reference Include="0Harmony" HintPath="C:\Users\...\ONIMods\Lib\0Harmony.dll" />
<!-- 其他必要的 DLL 參考... -->
```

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
ls bin/Debug/net471/
```

#### 預期輸出檔案
- `CycleBuildingSelection.dll` - 主要外掛檔案
- `mod_info.yaml` - 遊戲相容性配置
- 其他相依 DLL 檔案

#### mod_info.yaml 驗證
```yaml
minimumSupportedBuild: 663500
version: 1.0.0.0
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
1. 檢查 `Directory.Build.props` 中的 DLL 參考路徑
2. 確認路徑指向的檔案存在
3. 更新為絕對路徑：`C:\Users\...\ONIMods\Lib\Assembly-CSharp.dll`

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
2. 檢查 `mod_info.yaml` 和 `CycleBuildingSelection.dll` 在同一目錄
3. 重新啟動遊戲

## 📁 檔案配置範本

### CycleBuildingSelection.csproj
```xml
<?xml version="1.0" encoding="utf-8"?>
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <AssemblyTitle>Cycle Building Selection</AssemblyTitle>
    <FileVersion>1.0.0.0</FileVersion>
    <RootNamespace>PeterHan.CycleBuildingSelection</RootNamespace>
    <Description>Allows cycling through similar buildings using [ and ] keys.</Description>
    <AssemblyVersion>1.0.0.0</AssemblyVersion>
    <LastWorkingBuild>663500</LastWorkingBuild>
    <Platforms>Vanilla;Mergedown</Platforms>
  </PropertyGroup>
</Project>
```

### Directory.Build.props（關鍵部分）
```xml
<PropertyGroup>
  <SupportedContent>VANILLA_ID, EXPANSION1_ID</SupportedContent>
  <LastWorkingBuild>663500</LastWorkingBuild>
  <DistributeMod>true</DistributeMod>
  <APIVersion>2</APIVersion>
</PropertyGroup>

<ItemGroup>
  <Reference Include="Assembly-CSharp" HintPath="C:\...\ONIMods\Lib\Assembly-CSharp.dll" />
  <!-- 其他 DLL 參考 -->
</ItemGroup>
```

## 🔄 版本更新流程

1. **更新程式碼** - 修改 `.cs` 檔案
2. **更新版本號** - 修改 `CycleItemsSelection.csproj` 的 `<FileVersion>` 和 `<AssemblyVersion>`
3. **更新建置編號** - 必要時更新 `<LastWorkingBuild>`
4. **建置** - 執行 `dotnet build`，`mod_info.yaml` 會自動更新版本號
5. **遊戲測試** - 複製 `bin/Debug/net471/` 下的檔案到 Local Mods 資料夾驗證
6. **文檔更新** - 更新 CHANGELOG.md（和 README.md 如有必要）
7. **上傳 Steam** - 見下方流程

## 🚀 Steam Workshop 上傳流程

### 工具
- **WorkshopUploader.exe**：位於遊戲安裝目錄
  ```
  Steam\steamapps\common\OxygenNotIncluded\WorkshopUploader.exe
  ```

### 上傳步驟
1. 確認已執行 `dotnet build` 且編譯成功
2. 確認 `bin/Debug/net471/mod_info.yaml` 版本號正確
3. 執行 `WorkshopUploader.exe`
4. 選擇上傳資料夾：`bin/Debug/net471/`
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

*最後更新：2025-07-20*
*適用版本：ONI U55-663500+*