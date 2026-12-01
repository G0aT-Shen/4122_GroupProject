using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Whisper.Presentation
{
    /// <summary>The title and pause menus bind their existing controls to the same journal spread.</summary>
    public sealed partial class JournalSettingsPage : MonoBehaviour
    {
        private static readonly Color Ink = new Color32(42, 45, 41, 255);
        private static readonly Color Burgundy = new Color32(118, 45, 40, 255);
        private RectTransform _spread;
        public RectTransform Body { get; private set; }
        public TextMeshProUGUI Hint { get; private set; }

        public static JournalSettingsPage Create(string name, Transform parent, string title)
        {
            var root = CanvasUi.Rect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var page = root.gameObject.AddComponent<JournalSettingsPage>();
            page._spread = CanvasUi.Rect("OpenJournal", root, Vector2.one * .5f, Vector2.one * .5f,
                new Vector2(-800, -450), new Vector2(800, 450));
            var art = CanvasUi.Artwork("WritingDesk", page._spread, "JournalSettingsDesk", Color.white);
            art.raycastTarget = true;
            page.Fit();
            page.Label("Title", title, 205, 128, 520, 35, 22, Burgundy);
            page.Label("SoundHeading", "声音", 201, 162, 520, 72, 52, Ink);
            page.Label("DisplayHeading", "画面与语言", 839, 162, 520, 72, 46, Ink);
            page.Hint = page.Label("SettingsInputHint", "", 206, 699, 858, 64, 21, Ink);
            page.Body = CanvasUi.Rect("SettingsControls", page._spread, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return page;
        }

        private void Fit()
        {
            if (_spread == null) return;
            var bounds = ((RectTransform)transform).rect;
            _spread.localScale = Vector3.one * Mathf.Min(bounds.width / 1600f, bounds.height / 900f);
        }

        private void OnRectTransformDimensionsChange() => Fit();

        private static void Box(RectTransform rect, float x, float y, float width, float height)
        {
            CanvasUi.Place(rect, Vector2.up, Vector2.up, new Vector2(x, -y - height), new Vector2(x + width, -y));
        }

        private TextMeshProUGUI Label(string name, string value, float x, float y, float w, float h, float size, Color color)
        {
            var label = CanvasUi.Text(name, _spread, value, size, color, true);
            Box(label.rectTransform, x, y, w, h);
            label.enableAutoSizing = true;
            label.fontSizeMin = size * .8f;
            label.fontSizeMax = size;
            return label;
        }

        public void StyleRows()
        {
            for (var i = 0; i < Body.childCount; i++)
            {
                var row = (RectTransform)Body.GetChild(i);
                var slider = row.GetComponentInChildren<Slider>(true);
                var volume = slider != null;
                Box(row, volume ? 205 : 842, volume ? 254 + i * 81 : 247 + (i - 5) * 99, 510, 82);
                var title = row.GetComponentInChildren<TextMeshProUGUI>(true);
                title.font = CanvasUi.Font(true);
                title.color = Ink;
                title.enableAutoSizing = true;
                title.fontSizeMin = 20;
                title.fontSizeMax = 28;
                Box(title.rectTransform, 0, 0, volume ? 396 : 298, volume ? 42 : 85);
                if (volume)
                {
                    var value = row.Find("Value").GetComponent<TMP_Text>();
                    value.color = Burgundy;
                    value.fontSize = 23;
                    Box(value.rectTransform, 402, 0, 108, 42);
                    var track = (RectTransform)row.Find("Track");
                    Box(track, 0, 54, 510, 5);
                    track.GetComponent<Image>().color = new Color32(156, 145, 118, 255);
                    slider.fillRect.GetComponent<Image>().color = Burgundy;
                    slider.handleRect.GetComponent<Image>().color = Burgundy;
                    slider.handleRect.sizeDelta = new Vector2(12, 17);
                    Box((RectTransform)slider.transform, -3, 31, 516, 51);
                }
                else
                {
                    var button = row.GetComponentInChildren<Button>(true);
                    Box((RectTransform)button.transform, 315, 17, 195, 52);
                    button.image.color = new Color32(211, 193, 154, 255);
                    var label = button.GetComponentInChildren<TMP_Text>();
                    label.color = Burgundy;
                    label.font = CanvasUi.Font(true);
                    label.fontSize = 25;
                    var line = CanvasUi.Image("ValueRule", button.transform, Burgundy);
                    CanvasUi.Place(line.rectTransform, Vector2.zero, Vector2.up, Vector2.zero, new Vector2(3, 0));
                }
            }
        }

        public Button AddReturnToTitle(System.Action action)
        {
            var button = CanvasUi.Button("ReturnToTitle", _spread, "返回主菜单", action);
            Box((RectTransform)button.transform, 842, 700, 258, 62);
            button.image.color = new Color32(211, 193, 154, 255);
            button.GetComponentInChildren<TMP_Text>().color = Burgundy;
            Box(Hint.rectTransform, 206, 699, 610, 64);
            return button;
        }

        public void PlaceBack(Button back)
        {
            back.transform.SetParent(_spread, false);
            Box((RectTransform)back.transform, 1125, 700, 227, 62);
            back.image.color = Burgundy;
        }
    }
}
