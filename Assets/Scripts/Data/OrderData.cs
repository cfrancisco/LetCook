using System.Collections.Generic;
using UnityEngine;

namespace Undercooked.Data
{
    [CreateAssetMenu(fileName = "OrderData", menuName = "OrderData", order = 2)]
    public class OrderData : ScriptableObject
    {
        public Sprite sprite;
        public List<IngredientData> ingredients;
        [Tooltip("Without it, the order doesn't show the pot under the ingredients")]
        public bool needsPot = true;
    }
}