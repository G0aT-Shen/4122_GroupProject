using System;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Whisper.Presentation
{
    /// <summary>Shared Canvas typography and primitives for the campaign and divine encounters.</summary>
    public static class CanvasUi
    {
        public static readonly Color Ink = new Color32(13, 22, 29, 247);
        public static readonly Color Paper = new Color32(235, 226, 205, 255);
        public static readonly Color Muted = new Color32(173, 184, 182, 255);
        public static readonly Color Brass = new Color32(181, 147, 91, 255);
        private static TMP_FontAsset _sans, _serif, _emergency;

        public static TMP_FontAsset Font(bool title = false)
        {
            if (title)
            {
                if (_serif == null) _serif = Resources.Load<TMP_FontAsset>("UI/Fonts/WhisperSerif SDF");
                if (_serif != null) return _serif;
            }
            if (_sans == null) _sans = Resources.Load<TMP_FontAsset>("UI/Fonts/WhisperSans SDF");
            if (_sans != null) return _sans;
            // A single cached emergency font keeps existing builds readable during asset migration.
            if (_emergency == null)
            {
                var source = Resources.Load<UnityEngine.Font>("UI/WhisperSans");
                if (source != null)
                {
                    _emergency = TMP_FontAsset.CreateFontAsset(source, 48, 5, GlyphRenderMode.SDFAA,
                        1024, 1024, AtlasPopulationMode.Dynamic, true);
                    _emergency.name = "Whisper Sans runtime fallback";
                }
            }
            return _emergency != null ? _emergency : TMP_Settings.defaultFontAsset;
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            Place(rect, anchorMin, anchorMax, offsetMin, offsetMax);
            return rect;
        }

        public static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = (anchorMin + anchorMax) * .5f;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        public static UnityEngine.UI.Image Image(string name, Transform parent, Color color)
        {
            var rect = Rect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static UnityEngine.UI.RawImage Artwork(string name, Transform parent, string resource, Color tint)
        {
            var rect = Rect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            image.texture = Resources.Load<Texture2D>("UI/" + resource);
            image.color = tint;
            image.raycastTarget = false;
            return image;
        }

        public static TextMeshProUGUI Text(string name, Transform parent, string value, float size,
            Color color, bool title = false)
        {
            var rect = Rect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            GameLocalization.Bind(label);
            label.font = Font(title);
            label.text = value;
            label.fontSize = size;
            label.enableAutoSizing = false;
            label.color = color;
            label.raycastTarget = false;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Overflow;
            label.richText = false;
            label.lineSpacing = 5;
            ReadableBodyText.Bind(label);
            return label;
        }

        public static UnityEngine.UI.Button Button(string name, Transform parent, string value, Action action)
        {
            var background = Image(name, parent, new Color32(40, 48, 50, 255));
            background.raycastTarget = true;
            var button = background.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = background;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.35f, 1.3f, 1.18f, 1);
            colors.pressedColor = new Color(.78f, .76f, .7f, 1);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(.55f, .55f, .55f, .8f);
            colors.fadeDuration = .09f;
            button.colors = colors;
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            button.onClick.AddListener(() => action?.Invoke());
            var label = Text("Label", background.transform, value, 23, Paper);
            label.alignment = TextAlignmentOptions.Center;
            Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(16, 6), new Vector2(-16, -6));
            return button;
        }
    }
}
