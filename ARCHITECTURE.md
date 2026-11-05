# CycleItemsSelection 架構說明

Steam Workshop ID：3530422557。本文件寫給作者本人（日後回頭維護時用）以及第一次接觸這個專案的新人。

視覺化架構圖：[docs/architecture.html](./docs/architecture.html)

## 1. 這個 mod 做什麼

CycleItemsSelection 是《Oxygen Not Included》（缺氧）的 mod。玩家選取一個物件之後，按下 `[` 或 `]`，就會切換到「同一種類型」的上一個或下一個物件，鏡頭同時移動到該物件。同類型可以是同一種建築、同一種植物、同一種生物，或複製人。排序規則是由上到下、再由左到右，所以在大基地裡可以快速巡視同類設施，不必逐一點擊。

## 2. ONI mod 怎麼運作（新人背景）

- **載入方式**：遊戲啟動時會從 mods 資料夾讀取 mod 的 DLL。
- **進入點**：DLL 中繼承 `KMod.UserMod2` 的類別就是進入點，遊戲會呼叫它的 `OnLoad`。
- **Harmony**：遊戲內建 Harmony 函式庫，可在執行期替換或掛接遊戲的方法。常用兩種掛法：
  - Prefix：在原方法之前執行，可以決定是否略過原方法。
  - Postfix：在原方法之後執行，不影響原本行為。
- **mod_info.yaml**：mod 的描述檔，宣告 `minimumSupportedBuild`（最低支援的遊戲版本號）、`APIVersion`、`version`（mod 自己的版本）。遊戲靠它判斷這個 mod 是否相容。

本 mod 只用到最小集合：一個 `UserMod2` 進入點加一個 Harmony Postfix。

## 3. 檔案結構與責任

v1.2 重構後分成「遊戲串接層」（會碰到遊戲或 Unity）與「純邏輯層」（不依賴遊戲，有單元測試）。舊檔名 `BuildingCycler.cs`、`CycleBuildingPatches.cs`、`CycleBuildingStrings.cs` 已不存在；Strings 檔因為沒有被使用而刪除。

| 檔案 | 層 | 責任 |
| --- | --- | --- |
| `src/ModEntry.cs` | 遊戲串接 | `UserMod2` 進入點，以及本 mod 唯一的 Harmony patch：`Game.Update` 的 Postfix。持有兩個 `KeyRepeater` 實例（`[` 與 `]`），整段包在 try/catch 內，觸發時呼叫 `ItemCycler.CyclePrevious(now)` 或 `CycleNext(now)`。 |
| `src/ItemCycler.cs` | 遊戲串接 | 靜態類別 `ItemCycler`：快取清單、掃描場景、選取、鏡頭、音效。 |
| `src/ItemTypeIdentifier.cs` | 遊戲串接 | 判斷什麼算「同一類型」（見第 5 節）。 |
| `src/KeyRepeater.cs` | 純邏輯 | 單一按鍵的長按重複計時與加速。 |
| `src/SoundThrottle.cs` | 純邏輯 | 限制音效播放頻率（最短間隔 = KeyRepeater.MinInterval x 0.9 = 0.09 秒，每次切換都播一個，僅作保險）。 |
| `src/CycleMath.cs` | 純邏輯 | `NextValidIndex`（環狀索引並略過無效項目）與 `ComparePositions`（由上到下、再由左到右）。 |
| `tests/CycleItemsSelection.Tests/` | 測試 | xunit 專案，直接編入上面 3 個純邏輯檔案（見第 10 節）。 |
| `*.csproj`、`Directory.Build.props`、`*.targets` | 建置 | 建置設定。targets 會在建置時自動產生 `mod_info.yaml`。 |

## 4. 執行流程

```
按下 [ 或 ]
   |
   v
Game.Update Postfix (ModEntry.cs, try/catch)
   |  now = Time.unscaledTime
   |  previousKey / nextKey.Update(GetKeyDown, GetKey, now)   (兩個 KeyRepeater 實例)
   v
有觸發？ --- 否 ---> 結束
   |
   v
ItemCycler.Cycle(step = -1 / +1, now)
   |
   v
selected = SelectTool.Instance.selected  --- null ---> 直接 return
   |
   v
selected != lastCycledItem  或  index 超出範圍 ?
   |-- 是 --> RebuildList(selected)   (掃描整個場景，見下)
   |-- 否 --> 沿用快取清單
   v
CycleMath.NextValidIndex(currentIndex, step, count, isValid)
   |-- 回傳 -1（少於 2 項，或其他項目全部無效）--> Reset()，結束
   |-- 回傳 index --> SelectItem
                        |- lastCycledItem = item
                        |- SelectTool.Select(item, true)              (skipSound)
                        |- CameraController.Instance.SetTargetPos(pos, 8f, false)   (不播聲音)
                        |- SoundThrottle.ShouldPlay(now) 為真時，播放 "HUD_Click"（try/catch）
```

長按的節奏（0.5 秒後開始、間隔 0.3 秒逐次 x0.85、最短 0.1 秒）全部在 `KeyRepeater`，`ItemCycler` 不知道按鍵的存在。

`RebuildList(selected)` 的步驟：

1. `Reset()` 清空所有快取。
2. 以 `ItemTypeIdentifier.Get` 取得選取物件的類型識別字串（見第 5 節）。
3. `worldId = selected.GetMyWorldId()`。
4. `Object.FindObjectsByType<KSelectable>(FindObjectsSortMode.None)` 掃描全場景。
5. 保留同時符合以下條件者：`IsValid`（Unity 的 `==` 判斷非 null、`activeInHierarchy`、`IsSelectable`）、world id 相同、類型識別字串相同。
6. 排序：`CycleMath.ComparePositions`，y 由大到小（上到下），y 相同再依 x 由小到大（左到右）。
7. `currentIndex = IndexOf(selected)`。若為 -1（例如液體、氣體格子），清空清單，避免跳到不相干的項目。

## 5. 物件類型識別

`ItemTypeIdentifier.Get` 依下表順序判斷，第一個符合就回傳：

| 順序 | 條件 | 回傳字串 |
| --- | --- | --- |
| 1 | 有 `MinionIdentity` | `duplicant`（所有複製人含 Bionic 一起循環） |
| 2 | 有 `KPrefabID` | `PrefabTag` 字串：建築 ID、植物 ID、碎屑的元素、生物物種 |
| 3 | 以上皆無 | `gameobject:` + 物件名稱（去掉 `(Clone)`） |

施工中的建築，PrefabTag 是 `<ID>UnderConstruction`，所以會與已完成的建築分開循環。

**演進**：v1.1 用的是 `MinionIdentity` / `CreatureBrain` / `Building` / `KPrefabID` / 物件名稱的 5 步判斷鏈（順序是「較特定者在前」，避免農地磚上的植物被誤分類成建築）。v1.2 重構時改成以 `PrefabTag` 為準，因為每個遊戲物件都有 `KPrefabID`，不需要逐一判斷元件。植物（蘑菇）、掉落物（黏土）與多種建築已於 2026-11-05 遊戲內驗證；施工中建築尚待驗證。

## 6. 設計決策與演進（v1.0 到 v1.1 到 v1.2）

這是本文件最重要的一節，因為 v1.2 的架構與前兩版有根本差異。

### 6.1 v1.0 / v1.1：事件驅動、每次點擊都重建清單

做法：對 `SelectTool.Select` 掛 Postfix，只要玩家在遊戲任何地方選取東西，就用 `FindObjectsOfType` 重建一次同類型清單。

問題：

1. **每次點擊都要付出掃描成本**，但清單其實只有在按 `[` `]` 時才用得到。在大基地裡，這個成本很明顯，也對得上 2025 年 7 月玩家回報的「切換時感覺很卡」。
2. **遞迴**：mod 自己呼叫 `SelectTool.Select` 去切換物件，又會再觸發自己的 Postfix。v1.1 用 `_isSelecting` 旗標加 try/finally 擋住，但那只是在補一個設計本身造成的洞。
3. **沒有 world 過濾**：在 Spaced Out（多小行星）裡，可能切到另一顆小行星上的物件，而 `SetTargetPos` 只會平移鏡頭、不會切換 world，畫面可能錯亂（從程式碼推論，未在遊戲內重現）。

### 6.2 v1.2：延遲、按需

做法：

- 完全移除 `SelectTool.Select` 的 patch。
- 記住 `lastCycledItem`（mod 上一次選的物件）。按鍵時，如果玩家目前選取的仍是它，代表清單還有效，直接用快取，每次按鍵是 O(1)；否則才重建。
- 以 `GetMyWorldId()` 過濾，只在同一顆小行星內循環。基本遊戲所有物件都是 world 0，所以行為不變。

結果：

- 一般點擊的成本為零。
- 遞迴在結構上不可能發生，`_isSelecting` 因此整個刪除。
- 被摧毀的物件在按鍵當下用 `IsValid` 跳過。
- 不會再切到其他小行星上的物件（2026-11-05 遊戲內已確認）。

### 6.3 取捨（要誠實面對）

一次連續切換的期間內清單是快取的，所以在這段期間新蓋好的建築不會出現在清單裡，要玩家先點選別的東西再按一次鍵才會重建。我們認為這比每次點擊都掃描划算。

### 6.4 刻意不做的事

- **不改用遊戲內部的 registry（`Components.*`）**：各種類型的物件分散在不同容器，要逐一對應很雜；而且延遲掃描已經消除了每次點擊的成本，改用 registry 的收益有限。
- **不做 PLib 自訂快捷鍵**：會多一個相依 DLL，等有玩家提出需求再做。原本預留的 Strings 檔因為沒有被使用，已在重構時刪除。

### 6.5 v1.2 重構：拆出純邏輯與音效修正

**拆出純邏輯**：把長按計時（`KeyRepeater`）、音效節流（`SoundThrottle`）、環狀索引與位置比較（`CycleMath`）從遊戲相關程式碼中分離，這三個檔案不依賴遊戲，可以直接做單元測試（見第 10 節）。

**音效問題**：每次切換其實會響 3 個聲音：

1. `SelectTool.Select` 自己的 `Select_full`，只有滑鼠剛好停在可選取物件上才會播。
2. mod 自己播放的 `HUD_Click`。
3. `SetTargetPos` 的 `Click_Notification`。

長按時（每秒最多 10 次切換）聲音堆疊，放開按鍵後還會繼續響。修正：`Select` 傳 `skipSound: true`、`SetTargetPos` 傳 `playSound: false`，只留一個 `HUD_Click`，每次切換剛好播一次。曾試過 0.15 秒節流，但音效節奏與切換對不上（部分切換無聲），所以 `SoundThrottle.MinInterval` 改為 `KeyRepeater.MinInterval * 0.9`（0.09 秒），節流只是日後切換變快時的保險。迴歸測試：`HeldKey_EverySwitchPlaysOneSound`。

**為什麼不用 `SelectTool.SelectAndFocus`**：它會呼叫 `GameUtil.FocusCameraOnWorld`，進而執行 `CameraController.ActiveWorldStarWipe`（關閉 ManagementMenu、強制縮放到 10），而且每次呼叫都會新增一個「返回鏡頭」按鈕。每秒切換 10 次的情境完全不能用，所以維持 `Select` 加 `SetTargetPos` 的組合。

## 7. 建置環境（v1.2 的變更與原因）

| 項目 | 變更 | 原因 |
| --- | --- | --- |
| 遊戲 DLL 參考 | 改成指向實際安裝的遊戲，使用 MSBuild 屬性 `GameFolder` | 舊設定指向一個不存在的 OneDrive 路徑，以及 2025 年 7 月留下的過期 DLL 副本 |
| 預設路徑 | `C:\Program Files (x86)\Steam\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed` | 一般 Steam 安裝位置 |
| 覆寫方式 | `dotnet build -p:GameFolder="..."` | 安裝在其他磁碟時使用 |
| 目標框架 | `net471` 改成 `net48` | 目前的遊戲（build U59-744825，Unity 6000.3）附的 Harmony 2.4.2 是針對 .NET 4.8 編譯的 |
| Reference | 設為 `Private=false` | 不把遊戲 DLL 複製到輸出。`bin/Debug/net48/` 只會有 `CycleItemsSelection.dll`、`.pdb`、`mod_info.yaml` |
| `minimumSupportedBuild` | 672191 提高到 744825 | DLL 現在是對 Unity 6 的 API 編譯（例如 `FindObjectsByType`），舊版遊戲載入會出問題 |
| namespace | `PeterHan.CycleItemsSelection` 改成 `CycleItemsSelection` | 舊 namespace 是從 Peter Han 的 ONIMods 範本複製來的。namespace 沒有存進存檔或任何設定，改名是安全的 |

## 8. 防護原則（日後修改請遵守）

1. patch 內的程式碼一律包在 try/catch，失敗時用 `Debug.LogWarning` 記錄，並附上完整例外內容。mod 出錯不能讓遊戲崩潰。
2. 使用 `SelectTool.Instance`、`CameraController.Instance` 之前先做 null 檢查，場景切換期間它們可能是 null。
3. 判斷物件是否已被摧毀時使用 Unity 的 `== null`（`!= null`），因為已摧毀但 C# 參考還在的物件，只有 Unity 的運算子會判為 null。
4. 昂貴的場景掃描絕對不要放進每個 frame 或每次點擊都會跑的路徑。只能在使用者明確按鍵、且快取失效時執行。

## 9. 已知限制

- 快捷鍵寫死為 `[` 與 `]`，無法自訂。
- 在文字輸入框打字時，`[` `]` 可能也會觸發切換（尚未驗證）。
- 一次切換期間清單為快取，期間新蓋的物件不會加入（見 6.3）。
- v1.2 已於 2026-11-05 在遊戲內測試，結果正常，唯一問題是放開長按的按鍵後仍有尾音（原因是每次切換多個聲音堆疊）。
- 重構版本已於 2026-11-05 遊戲內測試（音效節奏一致、放開無尾音、建築／植物／掉落物分類正確）。尚待驗證：施工中建築是否與完成建築分開循環、一般與仿生複製人是否一起循環。

## 10. 測試

`tests/CycleItemsSelection.Tests` 是 xunit 專案（net48），共 24 個單元測試，直接編入 `KeyRepeater.cs`、`SoundThrottle.cs`、`CycleMath.cs`，所以不需要安裝遊戲。執行方式：

```
dotnet test tests/CycleItemsSelection.Tests
```

`tests/` 底下有空的 `Directory.Build.props` 與 `Directory.Build.targets`，避免繼承 mod 的遊戲 DLL 參考與自動部署；主 csproj 以 `DefaultItemExcludes` 排除 `tests/**`。

| 項目 | 驗證方式 |
| --- | --- |
| 長按重複計時與加速 | 單元測試 |
| 音效節流 | 單元測試 |
| 環狀索引、略過無效項目、位置排序 | 單元測試 |
| 類型識別（植物、施工中建築、生物） | 只能在遊戲內手動測 |
| World 過濾（Spaced Out） | 只能在遊戲內手動測 |
| 鏡頭移動與縮放 | 只能在遊戲內手動測 |
| 實際音效（長按無殘留尾音） | 只能在遊戲內手動測 |

---

最後更新：2026-11-05（v1.2.0）
