/*
 * Copyright: CycleItemsSelection Plugin
 * This file decides which objects count as "the same type" when cycling
 */

namespace CycleItemsSelection {
    /// <summary>
    /// Decides which objects count as "the same type"
    /// </summary>
    public static class ItemTypeIdentifier {
        /// <summary>
        /// Get the type identifier for any selectable object
        /// Different object types use different methods to determine their type
        /// </summary>
        /// <param name="selectable">The selectable object to identify</param>
        /// <returns>A string identifier for the object type, or null if cannot be determined</returns>
        public static string Get(KSelectable selectable) {
            if (selectable == null) return null;

            // Try duplicant/minion first (has priority over Building)
            var minion = selectable.GetComponent<MinionIdentity>();
            if (minion != null) {
                return "duplicant";
            }

            // Try creature/animal (has priority over Building)
            var creature = selectable.GetComponent<CreatureBrain>();
            if (creature != null) {
                // Get the species from the creature's prefab
                var prefabId = selectable.GetComponent<KPrefabID>();
                if (prefabId != null) {
                    return "creature:" + prefabId.PrefabTag.ToString();
                }
                return "creature:unknown";
            }

            // Try building (after duplicant and creature to avoid misidentifying plants on Farm Tiles)
            var building = selectable.GetComponent<Building>();
            if (building != null) {
                return "building:" + building.Def.PrefabID;
            }

            // Try general prefab ID (for other objects like plants, items, etc.)
            var prefab = selectable.GetComponent<KPrefabID>();
            if (prefab != null) {
                return "prefab:" + prefab.PrefabTag.ToString();
            }

            // If all else fails, use the GameObject name as identifier
            return "gameobject:" + selectable.gameObject.name.Replace("(Clone)", "").Trim();
        }
    }
}
