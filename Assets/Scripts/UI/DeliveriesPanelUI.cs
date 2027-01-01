using System.Collections.Generic;
using TMPro;
using Undercooked.Data;
using Undercooked.Managers;
using Undercooked.Model;
using UnityEngine;
using UnityEngine.UI;

namespace Undercooked.UI
{
    /// <summary>
    /// Small card in the top right corner, above the name of the phase: of the last X deliveries of the session, how many
    /// were of each dish. Only the icon and the number of each one. Built from code, and only when
    /// the configuration asks for it (lastDeliveriesPanel), so the scene is the same without it.
    /// </summary>
    public class DeliveriesPanelUI : MonoBehaviour
    {
        // Design units of the HUD (1920x1080).
        private const float DishWidth = 116f; // wide enough to keep each number closer to its own icon than to the next one
        private const float SidePadding = 12f;
        private const float TitleHeight = 36f;
        private const float DishesHeight = 64f;
        private const float IconSize = 50f;
        private const float ScreenMargin = 16f;
        private const float PhaseNameTop = ScreenMargin + TitleHeight + DishesHeight - 8f; // its letters start lower

        // Same colors as the order cards.
        private static readonly Color TitleColor = new Color32(8, 90, 5, 255);
        private static readonly Color CardColor = Color.white; // the icons have a white circle behind them
        private static readonly Color NumberColor = new Color32(150, 45, 20, 255);

        private readonly Dictionary<IngredientType, TextMeshProUGUI> _numbers =
            new Dictionary<IngredientType, TextMeshProUGUI>();

        private int _last;
        private List<IngredientType> _dishes;

        /// <summary>
        /// Puts the panel in the corner, and the name of the phase right under it. The lettuce also
        /// appears in a phase without it while one is still among the last deliveries.
        /// </summary>
        /// <param name="font">Needs "Ú", which the font of the phase name does not have.</param>
        public static DeliveriesPanelUI Show(TextMeshProUGUI phaseName, TMP_FontAsset font, int last,
            bool hasLettuce)
        {
            var root = CreateRect("DeliveriesPanel", phaseName.transform.parent);
            // Right after the name, so that whatever covers the name covers the panel too.
            root.SetSiblingIndex(phaseName.transform.GetSiblingIndex() + 1);

            var panel = root.gameObject.AddComponent<DeliveriesPanelUI>();
            panel._last = last;
            panel._dishes = new List<IngredientType> { IngredientType.Tomato, IngredientType.Onion };
            if (hasLettuce || RecentDeliveries.CountOf(IngredientType.Lettuce, last) > 0)
            {
                panel._dishes.Add(IngredientType.Lettuce);
            }
            panel.Build(root, font);
            PutUnder(root, phaseName);
            panel.Refresh();
            return panel;
        }

        public string TextOf(IngredientType dish)
        {
            return _numbers[dish].text;
        }

        private void OnEnable()
        {
            RecentDeliveries.OnChanged += Refresh;
        }

        private void OnDisable()
        {
            RecentDeliveries.OnChanged -= Refresh;
        }

        private void Refresh()
        {
            foreach (var number in _numbers)
            {
                number.Value.text = RecentDeliveries.CountOf(number.Key, _last).ToString();
            }
        }

        private void Build(RectTransform root, TMP_FontAsset font)
        {
            root.anchorMin = root.anchorMax = root.pivot = Vector2.one;
            root.sizeDelta = new Vector2(SidePadding * 2f + DishWidth * _dishes.Count, TitleHeight + DishesHeight);
            root.anchoredPosition = new Vector2(-ScreenMargin, -ScreenMargin);

            CreateImage("Card", root, 0f, 0f, root.sizeDelta.x, root.sizeDelta.y).color = CardColor;
            CreateImage("TitleBand", root, 0f, 0f, root.sizeDelta.x, TitleHeight).color = TitleColor;

            var title = CreateText("Title", root, font, 6f, 0f, root.sizeDelta.x - 12f, TitleHeight);
            title.text = _last == 1 ? "Última entrega" : "Últimas " + _last + " entregas";
            title.alignment = TextAlignmentOptions.Center;
            title.color = Color.white;
            title.enableAutoSizing = true;
            title.fontSizeMin = 14f;
            title.fontSizeMax = 27f;
            // The outline of this font is made for the big letters of the HUD: here it covers them.
            title.fontMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, 0f);

            for (int i = 0; i < _dishes.Count; i++)
            {
                float left = SidePadding + DishWidth * i;
                var icon = CreateImage("Icon" + _dishes[i], root, left, TitleHeight + (DishesHeight - IconSize) / 2f,
                    IconSize, IconSize);
                icon.sprite = Resources.Load<IngredientData>("IngredientData_" + _dishes[i]).sprite;
                icon.preserveAspect = true;

                var number = CreateText("Number" + _dishes[i], root, font, left + IconSize + 2f, TitleHeight,
                    DishWidth - IconSize - 18f, DishesHeight);
                number.alignment = TextAlignmentOptions.Left;
                number.color = NumberColor;
                number.enableAutoSizing = true;
                number.fontSizeMin = 20f;
                number.fontSizeMax = 46f;
                _numbers[_dishes[i]] = number;
            }
        }

        private static void PutUnder(RectTransform panel, TextMeshProUGUI phaseName)
        {
            var name = phaseName.rectTransform;
            name.anchorMin = name.anchorMax = name.pivot = Vector2.one;
            name.sizeDelta = new Vector2(panel.sizeDelta.x, name.sizeDelta.y);
            name.anchoredPosition = new Vector2(-ScreenMargin, -PhaseNameTop);
            phaseName.horizontalAlignment = HorizontalAlignmentOptions.Center;
            phaseName.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Position and size measured from the top left corner of the panel.</summary>
        private static RectTransform CreateRect(string name, Transform parent, float left, float top, float width, float height)
        {
            var rect = CreateRect(name, parent);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(left, -top);
            return rect;
        }

        private static Image CreateImage(string name, Transform parent, float left, float top, float width, float height)
        {
            var image = CreateRect(name, parent, left, top, width, height).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, TMP_FontAsset font, float left, float top,
            float width, float height)
        {
            var text = CreateRect(name, parent, left, top, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }
    }
}
