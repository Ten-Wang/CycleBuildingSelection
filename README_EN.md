# Cycle Items Selection

[![Subscribers](https://img.shields.io/steam/subscriptions/3530422557?label=Subscribers)](https://steamcommunity.com/sharedfiles/filedetails/?id=3530422557) [![Favorites](https://img.shields.io/steam/favorites/3530422557?label=Favorites)](https://steamcommunity.com/sharedfiles/filedetails/?id=3530422557) [![Updated](https://img.shields.io/steam/update-date/3530422557?label=Updated)](https://steamcommunity.com/sharedfiles/filedetails/?id=3530422557) [![Downloads](https://img.shields.io/steam/downloads/3530422557?label=Downloads)](https://steamcommunity.com/sharedfiles/filedetails/?id=3530422557) [![Game](https://img.shields.io/badge/ONI-U59--744825%2B-blue)](https://steamcommunity.com/sharedfiles/filedetails/?id=3530422557) [![Spaced Out!](https://img.shields.io/badge/Spaced%20Out!-compatible-brightgreen)](https://steamcommunity.com/sharedfiles/filedetails/?id=3530422557) [![tests](https://github.com/Ten-Wang/CycleBuildingSelection/actions/workflows/tests.yml/badge.svg)](https://github.com/Ten-Wang/CycleBuildingSelection/actions/workflows/tests.yml) [![License](https://img.shields.io/github/license/Ten-Wang/CycleBuildingSelection)](https://github.com/Ten-Wang/CycleBuildingSelection/blob/master/LICENSE)

**Oxygen Not Included Items Cycle Selection Plugin**

*[中文](README.md) | English*

## Description

This plugin allows players to use bracket keys `[` and `]` to quickly cycle through all selectable objects of the same type on the current map, including buildings, duplicants, creatures, plants, and more.

### Main Features
- **`[` Key**: Select the previous object of the same type
- **`]` Key**: Select the next object of the same type
- **Smart Sorting**: Objects are sorted by screen position from left to right, top to bottom
- **Circular Cycling**: When reaching the last object, cycles back to the first
- Cycles only within the current asteroid (Spaced Out)
- **Visual Feedback**: Automatically moves the camera to the newly selected object position
- **Universal Support**: Supports buildings, duplicants, creatures, plants, and all selectable objects
- **Debug Support**: Includes detailed log output for troubleshooting

## Technical Implementation

### Core Architecture
1. **Key Listening System**
   - Uses Unity Input system to directly listen for key presses
   - Detects `[` and `]` key events in Game.Update
   - No additional key binding framework required

2. **Building Retrieval System**
   ```csharp
   // Core logic: Get list of items of the same type (only runs when [ or ] is pressed and the selection differs from the last one the mod selected)
   public static void RefreshBuildingList(KSelectable selectedBuilding)
   {
       // 1. Get the current item's PrefabID
       // 2. Search scene for all items with the same PrefabID on the same asteroid (Spaced Out)
       // 3. Sort by position (top to bottom, left to right)
       // 4. Update internal item list
   }
   ```

3. **Selection Switching System**
   ```csharp
   // Switch to next/previous item
   private static void SelectBuilding(KSelectable building)
   {
       // 1. Validate item validity
       // 2. Use SelectTool.Instance.Select to select item
       // 3. Move camera to target position
       // 4. Play selection sound effect (if available)
   }
   ```

### Implementation Details

#### 1. Main Patch Class (CycleBuildingPatches.cs)
```csharp
public sealed class CycleItemsPatches : KMod.UserMod2
{
    public override void OnLoad(Harmony harmony)
    {
        base.OnLoad(harmony);
        Debug.Log("[CycleItemsSelection] Mod loaded successfully!");
    }

    // Listen for key input in game update loop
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

#### 2. Item Cycle Manager (BuildingCycler.cs)
```csharp
public static class ItemCycler
{
    private static List<KSelectable> currentBuildingList = new List<KSelectable>();
    private static int currentIndex = -1;
    private static string currentBuildingType = "";

    // Refresh and sort building list
    public static void RefreshBuildingList(KSelectable selectedBuilding)
    {
        // Search for all items of the same type
        var building = selectedBuilding.GetComponent<Building>();
        var prefabTag = building.Def.PrefabID;
        var allBuildings = Object.FindObjectsByType<Building>(FindObjectsSortMode.None);
        
        // Filter and sort
        currentBuildingList = allBuildings
            .Where(b => b.Def.PrefabID == prefabTag && 
                       b.GetComponent<KSelectable>() != null &&
                       b.gameObject.activeInHierarchy)
            .Select(b => b.GetComponent<KSelectable>())
            .OrderBy(b => b.transform.position, new PositionComparer())
            .ToList();
    }

    // Position comparer: top to bottom first, then left to right
    private class PositionComparer : IComparer<Vector3>
    {
        public int Compare(Vector3 a, Vector3 b)
        {
            int yCompare = b.y.CompareTo(a.y); // Top to bottom
            return yCompare != 0 ? yCompare : a.x.CompareTo(b.x); // Left to right
        }
    }
}
```

### Trigger and Performance
- **Single Harmony patch**: One Postfix on `Game.Update` detects `[` / `]`. The mod no longer patches `SelectTool.Select`, so clicking objects does no extra work.
- **On-demand list**: The list is rebuilt by scanning the scene only when `[` / `]` is pressed and the current selection is not the object the mod selected last. Repeated presses reuse the cached list.
- **Same-asteroid only**: Only objects on the same asteroid (world) as the current selection are included (Spaced Out!). The base game is unaffected.
- **Invalid entries skipped**: Destroyed or invalid objects are skipped when pressing.

See [ARCHITECTURE.md](./ARCHITECTURE.md) for design rationale.

### Sorting Algorithm
Objects are sorted according to the following rules:
1. **Y Coordinate** (top to bottom): Objects with higher Y coordinates are placed first
2. **X Coordinate** (left to right): When Y coordinates are the same, objects with smaller X coordinates are placed first

### Supported Object Types
- **Buildings**: Wires, pipes, machines, decorations, etc.
- **Duplicants**: All duplicants are treated as the same type
- **Creatures**: Classified by species (e.g., Hatch, Pacu, etc.)
- **Plants**: Classified by plant species
- **Other Objects**: Any object with a KSelectable component

## Compatibility

### Supported Versions
- **Game Version**: U59-744825+
- **Platform Support**: Steam, Epic Games Store
- **DLC Compatibility**: ✅ Vanilla, ✅ Spaced Out! DLC
- **Configuration Status**: DLC compatibility settings have been fixed, supports all versions

### Dependencies
- **.NET Framework 4.8**: Runtime version required by the game
- **Harmony**: Used for game logic injection
- **Unity Engine**: Uses Unity's Input system

### Technical Features
- **Lightweight Design**: No dependency on third-party frameworks like PLib
- **Direct Integration**: Uses Unity's native Input system
- **High Compatibility**: Compatible with most plugins
- **Detailed Comments**: Code includes complete English comments for easy understanding and maintenance

## Usage

1. **Install Plugin**: Place `CycleItemsSelection.dll` in the Local mods folder
2. **Start Game**: Enable "Cycle Items Selection" in the Mod menu
3. **Use Features**:
   - Select any selectable object (buildings, duplicants, creatures, plants, etc.)
   - Press `[` key to select the previous object of the same type
   - Press `]` key to select the next object of the same type
   - Watch the camera automatically move to the newly selected object

## Development Status

### ✅ Completed Features
- [x] Project architecture design
- [x] Key listening implementation
- [x] Building retrieval system
- [x] Basic cycling functionality
- [x] Camera following
- [x] Sorting algorithm
- [x] Compilation verification

## Reference Resources

This plugin development referenced the following excellent open source projects:

- **[KleiWork](https://github.com/DolphinWing/KleiWork)** - Reference for Klei game related Mod development
- **[ONIMods](https://github.com/peterhaneve/ONIMods)** - Best practice examples for Oxygen Not Included Mod development

## File Structure

```
CycleItemsSelection/
├── README.md                      # Project documentation (Chinese)
├── README_EN.md                   # Project documentation (English)
├── DEVELOPMENT.md                 # Development and maintenance guide
├── INSTALLATION.md                # Installation and verification guide
├── CHANGELOG.md                   # Version change log
├── CycleItemsSelection.csproj     # Project file
├── Directory.Build.props          # Build properties
├── Directory.Build.targets        # Build targets
├── Preview.png                    # Plugin preview image
├── src/
│   ├── CycleBuildingPatches.cs    # Main Harmony patches
│   ├── BuildingCycler.cs          # Item cycle manager
│   └── CycleItemsStrings.cs       # String resources
└── bin/Debug/net48/
    ├── CycleItemsSelection.dll    # Compiled plugin file
    └── mod_info.yaml              # Game compatibility configuration
```

## Debug Information

The plugin includes detailed debug logs that can be viewed in the game log:
- `[CycleItemsSelection] Mod loaded successfully!` - Plugin loaded successfully
- `[CycleItemsSelection] Found X items of type Y on world W` - Number of objects found
- `[CycleItemsSelection] Selecting building at (x,y,z)` - Selected object position
- `[CycleItemsSelection] Not enough buildings to cycle` - Insufficient objects

## 📖 Related Documentation

- **[DEVELOPMENT.md](./DEVELOPMENT.md)** - Development and maintenance guide, including complete development process and troubleshooting
- **[INSTALLATION.md](./INSTALLATION.md)** - Installation guide and frequently asked questions
- **[CHANGELOG.md](./CHANGELOG.md)** - Version change log

## 🔧 Developer Information

If you want to modify or maintain this plugin, please refer to **[DEVELOPMENT.md](./DEVELOPMENT.md)**, which includes:
- Complete development environment setup
- DLC compatibility configuration guide
- Build system explanation
- Common troubleshooting solutions
- Code structure analysis

## License

MIT License - Allows free use, modification, and distribution

## Contributing

Welcome to submit Issues and Pull Requests to improve this plugin!

For development-related questions, please refer to the guidelines in [DEVELOPMENT.md](./DEVELOPMENT.md).
