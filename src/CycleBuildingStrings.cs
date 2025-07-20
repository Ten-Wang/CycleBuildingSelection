/*
 * Copyright: CycleItemsSelection Plugin
 * This file defines all string resources used by the plugin, supporting the game's localization system
 */

namespace PeterHan.CycleItemsSelection {
    /// <summary>
    /// String resource class - defines all text content used in the plugin
    /// Uses nested static class structure, mimicking ONI's official string organization
    /// </summary>
    public static class CycleItemsStrings {
        /// <summary>
        /// UI-related string resources
        /// Contains all text displayed in the user interface
        /// </summary>
        public static class UI {
            /// <summary>
            /// Key binding related strings
            /// Used for key configuration display in the game settings menu
            /// </summary>
            public static class KEYBINDINGS {
                /// <summary>
                /// Key binding strings for building cycle functionality
                /// Defines the names displayed in the key settings menu for this functionality
                /// </summary>
                public static class CYCLEITEMS {
                    // LocString is ONI's localized string type, supporting multi-language translation
                    
                    /// <summary>
                    /// Display name for "Previous Building" functionality
                    /// Corresponds to the [ key function description
                    /// </summary>
                    public static LocString PREVIOUS = "Previous Building";
                    
                    /// <summary>
                    /// Display name for "Next Building" functionality
                    /// Corresponds to the ] key function description
                    /// </summary>
                    public static LocString NEXT = "Next Building";
                }
            }
        }
    }
}