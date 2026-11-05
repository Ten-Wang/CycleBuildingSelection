/*
 * Copyright: CycleItemsSelection Plugin
 * This file contains the core logic of the item cycle manager
 */

using System.Collections.Generic;  // For List<T> collection type
using UnityEngine;                 // For Unity related functionality (Object, Vector3, etc.)

namespace CycleItemsSelection {
    /// <summary>
    /// Item Cycle Manager - Responsible for managing cyclic selection of items of the same type
    /// Supports all selectable objects including buildings, duplicants, creatures, etc.
    ///
    /// The list is built lazily: nothing runs when the player clicks objects, the scene is
    /// only scanned when [ or ] is pressed and the current selection is not the item this
    /// class selected last. Repeated presses reuse the cached list.
    /// </summary>
    public static class ItemCycler {
        // Cached list of items of the same type on the current world, sorted by position
        private static readonly List<KSelectable> currentItemList = new List<KSelectable>();

        // Index position of the currently selected item in the list
        private static int currentIndex = -1;

        // The item this class selected last; if the player's selection is still this item,
        // the cached list is still valid and can be reused
        private static KSelectable lastCycledItem = null;

        // Keeps a held key from piling up selection sounds
        private static readonly SoundThrottle soundThrottle = new SoundThrottle();

        /// <summary>
        /// Switch to the next item
        /// </summary>
        /// <param name="now">Real time in seconds, used to throttle the selection sound</param>
        public static void CycleNext(float now) {
            Cycle(1, now);
        }

        /// <summary>
        /// Switch to the previous item
        /// </summary>
        /// <param name="now">Real time in seconds, used to throttle the selection sound</param>
        public static void CyclePrevious(float now) {
            Cycle(-1, now);
        }

        /// <summary>
        /// Clear all cached state
        /// </summary>
        public static void Reset() {
            currentItemList.Clear();
            currentIndex = -1;
            lastCycledItem = null;
        }

        /// <summary>
        /// Move the selection by the given step (+1 next, -1 previous), skipping entries that
        /// were destroyed or became invalid since the list was built
        /// </summary>
        private static void Cycle(int step, float now) {
            // Guard against null SelectTool during scene transitions
            var selectTool = SelectTool.Instance;
            if (selectTool == null) return;

            var selected = selectTool.selected;
            if (selected == null) return;

            // Rebuild only when the player selected something else since our last cycle
            if (selected != lastCycledItem || currentIndex < 0 || currentIndex >= currentItemList.Count)
                RebuildList(selected);

            // Fewer than 2 items, or every other entry became invalid
            int next = CycleMath.NextValidIndex(currentIndex, step, currentItemList.Count,
                i => IsValid(currentItemList[i]));
            if (next < 0) {
                // Start over on the next press so newly valid items are picked up
                Reset();
                return;
            }

            currentIndex = next;
            SelectItem(selectTool, currentItemList[next], now);
        }

        /// <summary>
        /// Search for all items of the same type on the same world as the selected item and
        /// sort them by position
        /// </summary>
        /// <param name="selectedItem">The item currently selected by the player</param>
        private static void RebuildList(KSelectable selectedItem) {
            Reset();

            string itemTypeId = ItemTypeIdentifier.Get(selectedItem);
            if (string.IsNullOrEmpty(itemTypeId)) return;

            // Only cycle within the asteroid the selected item is on (Spaced Out has several);
            // in the base game every object is on world 0 so this filter changes nothing
            int worldId = selectedItem.GetMyWorldId();

            // Search for all selectable objects in the scene; this is the expensive call,
            // which is why it only runs when a cycling session starts. SortMode.None skips
            // Unity's own sort, since the list is sorted by position below anyway
            var allSelectables = Object.FindObjectsByType<KSelectable>(FindObjectsSortMode.None);

            foreach (var selectable in allSelectables) {
                if (IsValid(selectable) && selectable.GetMyWorldId() == worldId
                        && ItemTypeIdentifier.Get(selectable) == itemTypeId) {
                    currentItemList.Add(selectable);
                }
            }

            // Sort in-place: top to bottom, then left to right
            currentItemList.Sort((a, b) => {
                Vector3 pa = a.transform.position, pb = b.transform.position;
                return CycleMath.ComparePositions(pa.x, pa.y, pb.x, pb.y);
            });

            // Find the position of the currently selected item in the new list
            currentIndex = currentItemList.IndexOf(selectedItem);

            // If the selected item is not found in the list (e.g. liquid/gas cells that
            // aren't meaningful to cycle), reset state so pressing [ or ] doesn't jump to a
            // stale list entry
            if (currentIndex == -1) {
                currentItemList.Clear();
            }

            Debug.Log($"[CycleItemsSelection] Found {currentItemList.Count} items of type {itemTypeId} on world {worldId}");
        }

        /// <summary>
        /// Check that an item still exists, is active and can be selected
        /// The Unity == operator also catches "destroyed but not null" objects
        /// </summary>
        private static bool IsValid(KSelectable item) {
            return item != null && item.gameObject.activeInHierarchy && item.IsSelectable;
        }

        /// <summary>
        /// Select the item, move the camera to it, and play at most one throttled sound
        /// The game's own sounds are turned off on purpose: SelectTool.Select only plays one
        /// when the mouse is hovering selectable objects, and SetTargetPos plays another, so a
        /// held key used to stack up to three sounds per switch
        /// SelectTool.SelectAndFocus is not used: it runs a world-switch wipe, closes management
        /// menus, forces the zoom and adds a "return camera" button on every call
        /// </summary>
        private static void SelectItem(SelectTool selectTool, KSelectable item, float now) {
            // Remember this item so the next press knows the cached list is still valid
            lastCycledItem = item;
            selectTool.Select(item, true);

            // Move camera to the selected item position; 8f is zoom level, no sound
            var cameraController = CameraController.Instance;
            if (cameraController != null) {
                cameraController.SetTargetPos(item.transform.GetPosition(), 8f, false);
            }

            if (soundThrottle.ShouldPlay(now)) {
                try {
                    var sound = GlobalAssets.GetSound("HUD_Click");
                    if (sound != null) {
                        KFMOD.PlayUISound(sound);
                    }
                } catch {
                    // If sound effect playback fails, ignore the error (avoid affecting main functionality due to sound issues)
                }
            }
        }
    }
}
