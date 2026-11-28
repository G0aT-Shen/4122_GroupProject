using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Whisper.Presentation
{
    internal static class HarborBrass
    {
        internal static readonly Color Ivory = new Color32(240, 231, 207, 255);
        internal static readonly Color Gold = new Color32(204, 181, 137, 255);
        internal static readonly Color Quiet = new Color32(199, 195, 174, 255);
        private static Sprite _plate, _compass;

        internal static void Frame(Image image)
        {
            if (_plate == null) _plate = Resources.Load<Sprite>("UI/HarborBrassPlate");
            image.sprite = _plate;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
        }

        internal static Image Compass(Transform parent)
        {
            if (_compass == null) _compass = Resources.Load<Sprite>("UI/HarborCompass");
            var image = CanvasUi.Image("Compass", parent, Color.white);
            image.sprite = _compass;
            image.preserveAspect = true;
            return image;
        }

        internal static void Size(TMP_Text label, float preferred, float minimum)
        {
            label.fontSize = label.fontSizeMax = preferred;
            label.fontSizeMin = minimum;
            label.enableAutoSizing = true;
            label.lineSpacing = 0;
        }

        internal static void ButtonFace(Button button, bool primary = false)
        {
            button.image.color = primary ? new Color32(207, 185, 145, 255) : new Color32(43, 59, 60, 255);
            var label = button.GetComponentInChildren<TMP_Text>(true);
            label.font = CanvasUi.Font(true);
            label.color = primary ? new Color32(25, 35, 36, 255) : Ivory;
            Size(label, 29, 22);
        }
    }
}
