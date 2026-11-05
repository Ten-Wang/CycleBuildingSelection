/*
 * Copyright: CycleItemsSelection Plugin
 * This file is the mod entry point and its only Harmony patch
 * It only wires game events to the other classes; logic lives in ItemCycler and KeyRepeater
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
        public override void OnLoad(Harmony harmony) {
            base.OnLoad(harmony);
            Debug.Log("[CycleItemsSelection] Mod loaded successfully!");
        }

        /// <summary>
        /// Patch class: Listen for game frame updates to read the [ and ] keys
        /// This is the only patch: the item list is built on demand when a key is pressed,
        /// so the game's selection code does not need to be patched
        /// </summary>
        [HarmonyPatch(typeof(Game), "Update")]
        public static class Game_Update_Patch {
            private static readonly KeyRepeater previousKey = new KeyRepeater();
            private static readonly KeyRepeater nextKey = new KeyRepeater();

            static void Postfix() {
                try {
                    // Real time, unaffected by game speed or pause
                    float now = Time.unscaledTime;

                    // Update both every frame so each keeps its own hold timing
                    bool previous = previousKey.Update(Input.GetKeyDown(KeyCode.LeftBracket),
                        Input.GetKey(KeyCode.LeftBracket), now);
                    bool next = nextKey.Update(Input.GetKeyDown(KeyCode.RightBracket),
                        Input.GetKey(KeyCode.RightBracket), now);

                    if (previous) {
                        ItemCycler.CyclePrevious(now);
                    }
                    else if (next) {
                        ItemCycler.CycleNext(now);
                    }
                } catch (Exception e) {
                    Debug.LogWarning($"[CycleItemsSelection] Input patch error: {e}");
                }
            }
        }
    }
}
