using System;
using System.Collections.Generic;
using System.Linq;
using Undercooked.Model;

namespace Undercooked.Managers
{
    /// <summary>
    /// The dishes delivered since the start of the session, for the panel of the last deliveries.
    /// DatabaseToCsv adds each one; LevelManager clears the list for the next participant.
    /// </summary>
    public static class RecentDeliveries
    {
        private static readonly List<IngredientType> Dishes = new List<IngredientType>();

        public static event Action OnChanged;

        public static void Add(IngredientType dish)
        {
            Dishes.Add(dish);
            OnChanged?.Invoke();
        }

        /// <summary>How many of the last deliveries were of this dish. With fewer than "last", all of them count.</summary>
        public static int CountOf(IngredientType dish, int last)
        {
            return Dishes.Skip(Math.Max(0, Dishes.Count - last)).Count(d => d == dish);
        }

        public static void Clear()
        {
            Dishes.Clear();
            OnChanged?.Invoke();
        }
    }
}
