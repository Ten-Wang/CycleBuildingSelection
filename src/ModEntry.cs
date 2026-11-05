/*
 * Copyright: CycleItemsSelection Plugin
 * This file contains Harmony patches to modify the game's original behavior
 * Harmony is a library that allows runtime modification of game methods
 */

using HarmonyLib;    // Import Harmony library for game code patching
using System;        // For Exception type
using UnityEngine;   // Import Unity engine library for input detection and debugging

namespace CycleItemsSelection {
    /// <summary>
    /// Main plugin class, inherits from KMod.UserMod2
    /// This is the base class required by the ONI plugin system
    /// </summary>
    public sealed class CycleItemsMod : KMod.UserMod2 {

        /// <summary>
        /// Callback method when the plugin is loaded
        /// This method is automatically called when the game loads the plugin
        /// </summary>
        /// <param name="harmony">Harmony instance for applying patches</param>
        public override void OnLoad(Harmony harmony) {
            base.OnLoad(harmony);  // Call the parent class's load method
            // Output successful load message to game log for debugging
            Debug.Log("[CycleItemsSelection] Mod loaded successfully!");
        }

        /// <summary>
        /// Patch class: Listen for game frame updates
        /// Patches the "Update" method of the Game class for key input detection
        /// This is the only patch: the item list is built on demand when a key is pressed,
        /// so the game's selection code does not need to be patched
        /// </summary>
        [HarmonyPatch(typeof(Game), "Update")]
        public static class Game_Update_Patch {
            /// <summary>
            /// Executes after each game frame update
            /// Used to detect whether the player pressed [ or ] keys
            /// </summary>
            static void Postfix() {
                try {
                    // Detect if left bracket [ key was pressed this frame
                    if (UnityEngine.Input.GetKeyDown(KeyCode.LeftBracket)) {
                        ItemCycler.CyclePrevious();
                    }
                    // Detect if right bracket ] key was pressed this frame
                    else if (UnityEngine.Input.GetKeyDown(KeyCode.RightBracket)) {
                        ItemCycler.CycleNext();
                    }
                } catch (Exception e) {
                    Debug.LogWarning($"[CycleItemsSelection] Input patch error: {e.Message}");
                }
            }
        }
    }
}