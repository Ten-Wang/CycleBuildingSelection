/*
 * Copyright: CycleItemsSelection Plugin
 * This file contains the core logic of the item cycle manager
 */

using System.Collections.Generic;  // For List<T> collection type
using System.Linq;                 // For LINQ query operations (Where, OrderBy, etc.)
using UnityEngine;                 // For Unity related functionality (Object, Vector3, etc.)

namespace PeterHan.CycleItemsSelection {
    /// <summary>
    /// Building Cycle Manager - Responsible for managing cyclic selection of buildings of the same type
    /// Uses static class to indicate this is a utility class that doesn't need instantiation
    /// </summary>
    public static class ItemCycler {
        // Static member variable: stores the list of buildings of the same type currently
        private static List<KSelectable> currentBuildingList = new List<KSelectable>();
        
        // Static member variable: index position of the currently selected building in the list
        private static int currentIndex = -1;
        
        // Static member variable: identifier of the current building type
        private static string currentBuildingType = "";

        /// <summary>
        /// Refresh the building list
        /// When the player selects a new building, search for all buildings of the same type on the map and create a list
        /// </summary>
        /// <param name="selectedBuilding">The building currently selected by the player</param>
        public static void RefreshBuildingList(KSelectable selectedBuilding) {
            // Defensive programming: check if input parameters are valid
            if (selectedBuilding?.GetComponent<Building>() == null) return;

            // Get the building component and its type identifier
            var building = selectedBuilding.GetComponent<Building>();
            var prefabTag = building.Def.PrefabID;  // PrefabID is the unique type identifier for buildings
            
            // Update current building type and clear the old list
            currentBuildingType = prefabTag;
            currentBuildingList.Clear();

            // Search for all building objects in the scene
            var allBuildings = Object.FindObjectsOfType<Building>();
            
            // Iterate through all buildings to find buildings of the same type that are selectable
            foreach (var b in allBuildings) {
                // Check if building type matches and has a selectable component
                if (b.Def.PrefabID == prefabTag && b.GetComponent<KSelectable>() != null) {
                    // Add qualifying buildings to the list
                    currentBuildingList.Add(b.GetComponent<KSelectable>());
                }
            }

            // Use LINQ for filtering and sorting
            currentBuildingList = currentBuildingList
                .Where(b => b != null && b.gameObject.activeInHierarchy)  // Filter out null values and inactive objects
                .OrderBy(b => b.transform.position, new PositionComparer())  // Sort by position
                .ToList();  // Convert back to List type

            // Find the position of the currently selected building in the new list
            currentIndex = currentBuildingList.IndexOf(selectedBuilding);
            
            // Output debug message showing the number of buildings found
            Debug.Log($"[CycleItemsSelection] Found {currentBuildingList.Count} buildings of type {prefabTag}");
        }

        /// <summary>
        /// 切換到下一個建築物
        /// 按照列表順序選擇下一個相同類型的建築物
        /// </summary>
        public static void CycleNext() {
            // 檢查是否有足夠的建築物可供循環（至少需要 2 個）
            if (currentBuildingList.Count <= 1) {
                Debug.Log("[CycleItemsSelection] Not enough buildings to cycle");
                return;
            }
            
            // 計算下一個索引位置，使用模運算實現循環效果
            // 例如：如果當前是最後一個（index = 4, count = 5），下一個會是第一個（index = 0）
            currentIndex = (currentIndex + 1) % currentBuildingList.Count;
            
            // Select the calculated building
            SelectBuilding(currentBuildingList[currentIndex]);
        }

        /// <summary>
        /// Switch to the previous building
        /// Select the previous building of the same type according to list order
        /// </summary>
        public static void CyclePrevious() {
            // Check if there are enough buildings for cycling
            if (currentBuildingList.Count <= 1) {
                Debug.Log("[CycleItemsSelection] Not enough buildings to cycle");
                return;
            }
            
            // Calculate the previous index position, handling negative index cases
            // For example: if current is the first one (index = 0), previous will be the last one
            // Formula: (current index - 1 + total count) % total count
            currentIndex = (currentIndex - 1 + currentBuildingList.Count) % currentBuildingList.Count;
            
            // Select the calculated building
            SelectBuilding(currentBuildingList[currentIndex]);
        }

        /// <summary>
        /// Private method: Select the specified building
        /// Responsible for the actual selection operation, including visual effects and sound
        /// </summary>
        /// <param name="building">The building to select</param>
        private static void SelectBuilding(KSelectable building) {
            // Check if the building is valid and in active state
            if (building == null || !building.gameObject.activeInHierarchy) {
                // If the building is invalid, refresh the list
                RefreshCurrentList();
                return;
            }

            // Output debug message showing the position of the building being selected
            Debug.Log($"[CycleItemsSelection] Selecting building at {building.transform.position}");
            
            // Use the game's selection tool to select the building
            // false parameter means don't skip selection sound effects
            SelectTool.Instance.Select(building, false);
            
            // Move camera to the selected building position
            var cameraController = CameraController.Instance;
            if (cameraController != null) {
                // Get the world coordinates of the building
                var worldPos = building.transform.GetPosition();
                // Set camera target position, 8f is zoom level, true means smooth movement
                cameraController.SetTargetPos(worldPos, 8f, true);
            }

            // Attempt to play selection sound effect
            try {
                // Check if click sound effect resource exists
                if (GlobalAssets.GetSound("HUD_Click") != null) {
                    // Play UI click sound effect
                    KFMOD.PlayUISound(GlobalAssets.GetSound("HUD_Click"));
                }
            } catch {
                // If sound effect playback fails, ignore the error (avoid affecting main functionality due to sound issues)
            }
        }

        /// <summary>
        /// Private method: Refresh the current list
        /// Used when building status may have changed
        /// </summary>
        private static void RefreshCurrentList() {
            // Get the currently selected object
            var selected = SelectTool.Instance?.selected;
            // If the selected object is a building, refresh the list
            if (selected?.GetComponent<Building>() != null) {
                RefreshBuildingList(selected);
            }
        }

        /// <summary>
        /// Private inner class: Position comparer
        /// Used for sorting buildings by position
        /// Implements IComparer<Vector3> interface
        /// </summary>
        private class PositionComparer : IComparer<Vector3> {
            /// <summary>
            /// Method for comparing two positions
            /// Sorting rules: first by Y coordinate (top to bottom), then by X coordinate (left to right)
            /// </summary>
            /// <param name="a">First position</param>
            /// <param name="b">Second position</param>
            /// <returns>Comparison result: negative means a < b, positive means a > b, 0 means equal</returns>
            public int Compare(Vector3 a, Vector3 b) {
                // First compare Y coordinate (height)
                // Note: b.y.CompareTo(a.y) is reverse comparison, implementing top to bottom sorting
                int yCompare = b.y.CompareTo(a.y);
                
                // If Y coordinates are different, return Y coordinate comparison result
                if (yCompare != 0) return yCompare;
                
                // If Y coordinates are the same, compare X coordinate (left to right)
                return a.x.CompareTo(b.x);
            }
        }
    }
}