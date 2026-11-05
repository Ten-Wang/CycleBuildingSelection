/*
 * Copyright: CycleItemsSelection Plugin
 * This file contains the ordering math used when cycling
 */

namespace CycleItemsSelection {
    /// <summary>
    /// Ordering math used when cycling
    /// Pure logic: works on coordinates only, so it can be unit tested without the game
    /// </summary>
    public static class CycleMath {
        /// <summary>
        /// Order positions top to bottom, then left to right (reading order)
        /// </summary>
        /// <returns>Negative if a comes first, positive if b comes first, 0 if equal</returns>
        public static int ComparePositions(float ax, float ay, float bx, float by) {
            // Reverse comparison on Y: higher on screen comes first
            int yCompare = by.CompareTo(ay);
            if (yCompare != 0) return yCompare;
            return ax.CompareTo(bx);
        }
    }
}
