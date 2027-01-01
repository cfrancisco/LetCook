using System.Collections.Generic;
using Undercooked.Model;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.UI;

namespace Undercooked.Appliances
{
    [RequireComponent(typeof(MeshFilter))]
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public class Plate : Interactable, IPickable
    {
        [SerializeField] private List<Image> ingredientUISlots;
        [SerializeField] private Material cleanMaterial;
        [SerializeField] private Material dirtyMaterial;
        [SerializeField] private MeshRenderer meshRenderer;
        [SerializeField] private Transform soup;
        
        private const int MaxNumberIngredients = 3;
        private const int LettucesInADish = 2;
        private const float LettuceScale = 0.6f; // two of them side by side fill the plate
        
        private Material _soupMaterial;
        private Rigidbody _rigidbody;
        private Collider _collider;
        [SerializeField]  private List<Ingredient> _ingredients = new List<Ingredient>(MaxNumberIngredients);

        public bool IsClean { get; private set; } = true;
        public List<Ingredient> Ingredients => _ingredients;
        public bool IsEmpty() =>_ingredients.Count == 0;
        /// <summary>Who put it on the delivery counter, for the record of the session.</summary>
        public bool IsWithAssistant { get; set; }

        public bool HasLettuce => _ingredients.Exists(i => i.Type == IngredientType.Lettuce);

        protected override void Awake()
        {
            base.Awake();
            _rigidbody = GetComponent<Rigidbody>();
            _collider = GetComponent<Collider>();
            
            #if UNITY_EDITOR
                Assert.IsNotNull(_rigidbody);
                Assert.IsNotNull(_collider);
                Assert.IsNotNull(ingredientUISlots);
                Assert.IsNotNull(cleanMaterial);
                Assert.IsNotNull(dirtyMaterial);
                Assert.IsNotNull(meshRenderer);
             //   Assert.IsTrue(ingredientUISlots.Count == MaxNumberIngredients);
            #endif
            
            Setup();
        }
        
        private void Setup()
        {
            _rigidbody.isKinematic = true;
            _collider.enabled = false;
            _soupMaterial = soup.gameObject.GetComponent<MeshRenderer>()?.material;
            
            #if UNITY_EDITOR
                Assert.IsNotNull(_soupMaterial);
            #endif

            if (IsClean)
            {
                SetClean();
            }
            else
            {
                SetDirty();
            }
            
            DisableSoup();
            // The scene has two spare plates outside the kitchen whose icons come switched on. They
            // showed up at the edge of the screen when the chef went to the right, to the lettuce box.
            UpdateIconsUI();
        }

        public bool AddIngredients(List<Ingredient> ingredients)
        {
            // check for soup (3 equal cooked ingredients, mushroom, onion or tomato)
            if (!IsEmpty()) return false;
            _ingredients.AddRange(ingredients);
            
            foreach (var ingredient in _ingredients)
            {
                ingredient.transform.SetParent(Slot);
                ingredient.transform.SetPositionAndRotation(Slot.transform.position, Quaternion.identity);
            }
            ArrangeLettuces();
            UpdateIconsUI();
            
            if (CheckSoupIngredients(ingredients))
            {
                EnableSoup(ingredients[0]);
            }
            // not a soup
            return true;
        }
        
        /// <summary>Lettuce goes straight to the plate, one at a time and with nothing else.</summary>
        private bool TryAddLettuce(Ingredient ingredient)
        {
            if (ingredient.Type != IngredientType.Lettuce || ingredient.Status != IngredientStatus.Processed) return false;
            if (!IsClean || _ingredients.Count >= LettucesInADish) return false;
            if (_ingredients.Exists(i => i.Type != IngredientType.Lettuce)) return false;

            _ingredients.Add(ingredient);
            ingredient.transform.SetParent(Slot);
            ArrangeLettuces();
            UpdateIconsUI();
            return true;
        }

        private void ArrangeLettuces()
        {
            for (int i = 0; i < _ingredients.Count; i++)
            {
                if (_ingredients[i].Type != IngredientType.Lettuce) continue;
                var lettuce = _ingredients[i].transform;
                lettuce.localScale = Vector3.one * LettuceScale;
                lettuce.localPosition = new Vector3(i == 0 ? -0.15f : 0.15f, 0f, 0f);
                lettuce.localRotation = Quaternion.Euler(0f, i == 0 ? 65f : 110f, 0f);
            }
        }

        public void RemoveAllIngredients()
        {
            foreach (var ingredient in _ingredients)
            {
                // Unlike what is inside a soup, lettuce is visible. If it went to another plate, it stays.
                if (ingredient.Type == IngredientType.Lettuce && ingredient.transform.parent == Slot)
                {
                    Destroy(ingredient.gameObject);
                }
            }
            DisableSoup();
            _ingredients.Clear();
            UpdateIconsUI();
        }

        private void UpdateIconsUI()
        {
            for (int i = 0; i < ingredientUISlots.Count; i++)
            {
                if (i < _ingredients.Count && _ingredients[i] != null)
                {
                    ingredientUISlots[i].enabled = true;
                    ingredientUISlots[i].sprite = _ingredients[i].SpriteUI;
                }
                else
                {
                    ingredientUISlots[i].enabled = false;    
                }
            }
        }
        
        /// <summary>
        /// Check for exactly 3 equals ingredients, being onions, tomatos or mushrooms.
        /// </summary>
        public static bool CheckSoupIngredients(IReadOnlyList<Ingredient> ingredients)
        {
            if (ingredients == null || ingredients.Count != 2)
            {
                return false;
            }

            if (ingredients[0].Type != IngredientType.Onion &&
                ingredients[0].Type != IngredientType.Tomato &&
                ingredients[0].Type != IngredientType.Mushroom)
            {
                Debug.Log("[Plate] Soup only must contain onion, tomato or mushroom");
                return false;
            }
            
            /* ||
                ingredients[1].Type != ingredients[2].Type ||
                ingredients[0].Type != ingredients[2].Type*/

            if (ingredients[0].Type != ingredients[1].Type)
            {
                Debug.Log("[Plate] Soup with mixed ingredients! You must thrash it away! What a waste!");
                return false;
            }
            
            return true;
        }
        
        private void EnableSoup(in Ingredient ingredientSample)
        {
            soup.gameObject.SetActive(true); 
            _soupMaterial.color = ingredientSample.BaseColor;
        }

        private void DisableSoup()
        {
            soup.gameObject.SetActive(false);
        }

        [ContextMenu("SetClean")]
        public void SetClean()
        {
            meshRenderer.material = cleanMaterial;
            IsClean = true;
        }
        
        [ContextMenu("SetDirty")]
        public void SetDirty()
        {
            meshRenderer.material = dirtyMaterial;
            IsClean = false;
            DisableSoup();
        }
        
        public void Pick()
        {
            _rigidbody.isKinematic = true;
            _collider.enabled = false;
        }

        public void Drop()
        {
            gameObject.transform.SetParent(null);
            _rigidbody.isKinematic = false;
            _collider.enabled = true;
        }
        
        public override bool TryToDropIntoSlot(IPickable pickableToDrop)
        {
            if (pickableToDrop == null) return false;
            
            //we can drop soup from plate to plate AND from plate to CookingPot (and vice-versa)
            switch (pickableToDrop)
            {
                case CookingPot cookingPot:
                    if (cookingPot.IsCookFinished &&
                        cookingPot.IsBurned == false &&
                        CheckSoupIngredients(cookingPot.Ingredients))
                    {
                        AddIngredients(cookingPot.Ingredients);
                        cookingPot.EmptyPan();
                        return false;
                    }
                    break;
                case Ingredient ingredient:
                    return TryAddLettuce(ingredient);
                case Plate plate:
                    //Debug.Log("[Plate] Trying to drop something from a plate into other plate! We basically swap contents");
                    if (this.IsEmpty() == false || this.IsClean == false) return false;
                    this.AddIngredients(plate.Ingredients);
                    plate.RemoveAllIngredients();
                    return false;
                default:
                    Debug.LogWarning("[Plate] Drop not recognized", this);
                    break;
            }
            return false;
        }

        public override IPickable TryToPickUpFromSlot(IPickable playerHoldPickable)
        {
            // We can pickup Ingredients from plates with other plates (effectively swapping content) or from Pans
            
            if (playerHoldPickable == null) return null;
            
            switch (playerHoldPickable)
            {
                // we just pick the soup ingredients, not the CookingPot itself
                case CookingPot cookingPot:
                    Debug.Log("[Plate] Trying to pick from a plate with a CookingPot", this);
                    break;
                case Ingredient ingredient:
                    //TODO: we can pickup some ingredients into plate, not all of them.
                    break;
                // swap plate ingredients
                case Plate plate:
                    if (plate.IsEmpty())
                    {
                        if (this.IsEmpty()) return null;
                        plate.AddIngredients(this._ingredients);
                    }
                    break;
            }
            return null;
        }
    }
}
