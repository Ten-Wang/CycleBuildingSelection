/*
 * Copyright: CycleItemsSelection Plugin
 * This file decides which objects count as "the same type" when cycling
 */

namespace CycleItemsSelection {
    /// <summary>
    /// Decides which objects count as "the same type"
    /// Every game object carries a KPrefabID whose PrefabTag is the ID of the thing it was made
    /// from (building ID, plant ID, element of a debris chunk, creature species), so that tag is
    /// the type. This replaces the v1.1 chain of Building / CreatureBrain / KPrefabID checks.
    /// Construction sites have their own PrefabTag (building ID + "UnderConstruction"), so they
    /// are cycled separately from finished buildings.
    /// </summary>
    public static class ItemTypeIdentifier {
        /// <summary>
        /// Get the type identifier for any selectable object
        /// </summary>
        /// <param name="selectable">The selectable object to identify</param>
        /// <returns>A string identifier for the object type, or null if the object is gone</returns>
        public static string Get(KSelectable selectable) {
            if (selectable == null) return null;

            // All duplicants cycle together, including those built from different prefabs
            // (such as Bionic duplicants), since players think of them as one group
            if (selectable.GetComponent<MinionIdentity>() != null) {
                return "duplicant";
            }

            var prefab = selectable.GetComponent<KPrefabID>();
            if (prefab != null) {
                return prefab.PrefabTag.ToString();
            }

            // If all else fails, use the GameObject name as identifier
            return "gameobject:" + selectable.gameObject.name.Replace("(Clone)", "").Trim();
        }
    }
}
