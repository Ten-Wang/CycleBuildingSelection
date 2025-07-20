/*
 * Copyright: CycleItemsSelection Plugin
 * This file contains the core logic of the item cycle manager
 */

using System.Collections.Generic;  // For List<T> collection type
using System.Linq;                 // For LINQ query operations (Where, OrderBy, etc.)
using UnityEngine;                 // For Unity related functionality (Object, Vector3, etc.)

namespace PeterHan.CycleItemsSelection {
    /// <summary>
    /// Item Cycle Manager - Responsible for managing cyclic selection of items of the same type
    /// Uses static class to indicate this is a utility class that doesn't need instantiation
    /// Supports all selectable objects including buildings, duplicants, creatures, etc.
    /// </summary>
    public static class ItemCycler {
        // Static member variable: stores the list of items of the same type currently
        private static List<KSelectable> currentItemList = new List<KSelectable>();
        
        // Static member variable: index position of the currently selected item in the list
        private static int currentIndex = -1;
        
        // Static member variable: identifier of the current item type
        private static string currentItemType = "";

        /// <summary>
        /// Refresh the item list
        /// When the player selects a new item, search for all items of the same type on the map and create a list
        /// </summary>
        /// <param name="selectedItem">The item currently selected by the player</param>
        public static void RefreshItemList(KSelectable selectedItem) {
            // Defensive programming: check if input parameters are valid
            if (selectedItem == null) return;

            // Get the item's type identifier
            // For different object types, we need different approaches to get the type identifier
            string itemTypeId = GetItemTypeIdentifier(selectedItem);
            if (string.IsNullOrEmpty(itemTypeId)) return;
            
            // Update current item type and clear the old list
            currentItemType = itemTypeId;
            currentItemList.Clear();

            // Search for all selectable objects in the scene
            var allSelectables = Object.FindObjectsOfType<KSelectable>();
            
            // Iterate through all selectable objects to find items of the same type
            foreach (var selectable in allSelectables) {
                // Check if item type matches and is valid
                if (GetItemTypeIdentifier(selectable) == itemTypeId) {
                    // Add qualifying items to the list
                    currentItemList.Add(selectable);
                }
            }

            // Use LINQ for filtering and sorting
            currentItemList = currentItemList
                .Where(item => item != null && item.gameObject.activeInHierarchy)  // Filter out null values and inactive objects
                .OrderBy(item => item.transform.position, new PositionComparer())  // Sort by position
                .ToList();  // Convert back to List type

            // Find the position of the currently selected item in the new list
            currentIndex = currentItemList.IndexOf(selectedItem);
            
            // Output debug message showing the number of items found
            Debug.Log($"[CycleItemsSelection] Found {currentItemList.Count} items of type {itemTypeId}");
        }

        /// <summary>
        /// Get the type identifier for any selectable object
        /// Different object types use different methods to determine their type
        /// </summary>
        /// <param name="selectable">The selectable object to identify</param>
        /// <returns>A string identifier for the object type, or null if cannot be determined</returns>
        private static string GetItemTypeIdentifier(KSelectable selectable) {
            if (selectable == null) return null;

            // Try building first (most common case)
            var building = selectable.GetComponent<Building>();
            if (building != null) {
                return "building:" + building.Def.PrefabID;
            }

            // Try duplicant/minion
            var minion = selectable.GetComponent<MinionIdentity>();
            if (minion != null) {
                return "duplicant";
            }

            // Try creature/animal
            var creature = selectable.GetComponent<CreatureBrain>();
            if (creature != null) {
                // Get the species from the creature's prefab
                var prefabId = selectable.GetComponent<KPrefabID>();
                if (prefabId != null) {
                    return "creature:" + prefabId.PrefabTag.ToString();
                }
                return "creature:unknown";
            }

            // Try general prefab ID (for other objects like plants, items, etc.)
            var prefab = selectable.GetComponent<KPrefabID>();
            if (prefab != null) {
                return "prefab:" + prefab.PrefabTag.ToString();
            }

            // If all else fails, use the GameObject name as identifier
            return "gameobject:" + selectable.gameObject.name.Replace("(Clone)", "").Trim();
        }

        /// <summary>
        /// Switch to the next item
        /// Select the next item of the same type according to list order
        /// </summary>
        public static void CycleNext() {
            // Check if there are enough items for cycling (at least 2 required)
            if (currentItemList.Count <= 1) {
                Debug.Log("[CycleItemsSelection] Not enough items to cycle");
                return;
            }
            
            // Calculate the next index position, using modulo operation for cycling effect
            // For example: if current is the last one (index = 4, count = 5), next will be the first one (index = 0)
            currentIndex = (currentIndex + 1) % currentItemList.Count;
            
            // Select the calculated item
            SelectItem(currentItemList[currentIndex]);
        }

        /// <summary>
        /// Switch to the previous item
        /// Select the previous item of the same type according to list order
        /// </summary>
        public static void CyclePrevious() {
            // Check if there are enough items for cycling
            if (currentItemList.Count <= 1) {
                Debug.Log("[CycleItemsSelection] Not enough items to cycle");
                return;
            }
            
            // Calculate the previous index position, handling negative index cases
            // For example: if current is the first one (index = 0), previous will be the last one
            // Formula: (current index - 1 + total count) % total count
            currentIndex = (currentIndex - 1 + currentItemList.Count) % currentItemList.Count;
            
            // Select the calculated item
            SelectItem(currentItemList[currentIndex]);
        }

        /// <summary>
        /// Private method: Select the specified item
        /// Responsible for the actual selection operation, including visual effects and sound
        /// </summary>
        /// <param name="item">The item to select</param>
        private static void SelectItem(KSelectable item) {
            // Check if the item is valid and in active state
            if (item == null || !item.gameObject.activeInHierarchy) {
                // If the item is invalid, refresh the list
                RefreshCurrentList();
                return;
            }

            // Output debug message showing the position of the item being selected
            Debug.Log($"[CycleItemsSelection] Selecting item at {item.transform.position}");
            
            // Use the game's selection tool to select the item
            // false parameter means don't skip selection sound effects
            SelectTool.Instance.Select(item, false);
            
            // Move camera to the selected item position
            var cameraController = CameraController.Instance;
            if (cameraController != null) {
                // Get the world coordinates of the item
                var worldPos = item.transform.GetPosition();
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
        /// Used when item status may have changed
        /// </summary>
        private static void RefreshCurrentList() {
            // Get the currently selected object
            var selected = SelectTool.Instance?.selected;
            // If the selected object is valid, refresh the list
            if (selected != null) {
                RefreshItemList(selected);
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