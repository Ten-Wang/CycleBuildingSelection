/*
 * Copyright: CycleItemsSelection Plugin
 * This file contains the index and ordering math used when cycling
 */

using System;

namespace CycleItemsSelection {
    /// <summary>
    /// Index and ordering math used when cycling
    /// Pure logic: works on indices and coordinates only, so it can be unit tested without the game
    /// </summary>
    public static class CycleMath {
        /// <summary>
        /// Find the next valid index in the given direction, wrapping around the list
        /// Example: count = 5, current = 4, step = +1 gives 0; current = 0, step = -1 gives 4
        /// </summary>
        /// <param name="current">Index of the current item</param>
        /// <param name="step">+1 for next, -1 for previous</param>
        /// <param name="count">Number of items in the list</param>
        /// <param name="isValid">Whether the item at an index can still be selected</param>
        /// <returns>The next valid index, or -1 if no other item is valid (or fewer than 2 items)</returns>
        public static int NextValidIndex(int current, int step, int count, Func<int, bool> isValid) {
            // Need at least 2 items to cycle; also guards against count == 0 (division by zero)
            if (count < 2 || current < 0 || current >= count) return -1;

            int index = current;
            for (int tries = 0; tries < count - 1; tries++) {
                // Adding count keeps the result positive when stepping backwards from 0
                index = (index + step + count) % count;
                if (isValid(index)) return index;
            }
            return -1;
        }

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
