using System.Collections.Generic;
using UnityEngine;

namespace Whisper.Presentation
{
    // Layout uses reference units; glyphs are rasterized at their final integer pixel size.
    public static class CrispHud
    {
        private static Font _font;
        private static readonly Dictionary<GUIStyle, GUIStyle> Styles = new();
        private static GUIStyle _button, _box, _field;
        private static float _styleScale;
        private static Matrix4x4 _previousMatrix;
        public static float Scale { get; private set; } = 1f;
        public static Font Font => _font != null ? _font : (_font = Resources.Load<Font>("UI/WhisperSans"));

        public static float Begin()
        {
            _previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            Scale = Mathf.Clamp(Screen.height / 900f, .85f, 2f);
            if (_button == null || !Mathf.Approximately(_styleScale, Scale))
            {
                Styles.Clear();
                _styleScale = Scale;
                _button = Styled(GUI.skin.button, 17);
                _box = Styled(GUI.skin.label, 18);
                _field = Styled(GUI.skin.textField, 17);
                _box.alignment = TextAnchor.UpperCenter;
            }
            return Scale;
        }
        public static void End() { GUI.matrix = _previousMatrix; }
        private static GUIStyle Styled(GUIStyle source, int size)
        {
            var result = new GUIStyle(source) { font = Font, fontSize = Mathf.Max(16, Mathf.RoundToInt(size * Scale)) };
            result.normal.textColor = new Color32(217, 210, 192, 255);
            return result;
        }
        private static GUIStyle Resolve(GUIStyle style)
        {
            if (!Styles.TryGetValue(style, out var resolved))
            {
                resolved = Styled(style, style.fontSize);
                resolved.normal.textColor = style.normal.textColor;
                resolved.padding = new RectOffset(0, 0, 0, 0);
                Styles.Add(style, resolved);
            }
            return resolved;
        }
        private static Rect Pixels(Rect rect) => new Rect(Mathf.Round(rect.x * Scale), Mathf.Round(rect.y * Scale),
            Mathf.Round(rect.width * Scale), Mathf.Round(rect.height * Scale));
        public static void Label(Rect rect, string text, GUIStyle style)
        {
            text = GameLocalization.Translate(text);
            var pixelRect = Pixels(rect);
            var resolved = Resolve(style);
            var color = resolved.normal.textColor;
            resolved.normal.textColor = new Color(0.03f, .04f, .06f, color.a * .8f);
            GUI.Label(new Rect(pixelRect.x + 1, pixelRect.y + 1, pixelRect.width, pixelRect.height), text, resolved);
            resolved.normal.textColor = color;
            GUI.Label(pixelRect, text, resolved);
        }
        public static void Label(Rect rect, string text) => GUI.Label(Pixels(rect), GameLocalization.Translate(text), _field);
        public static bool Button(Rect rect, string text) => GUI.Button(Pixels(rect), GameLocalization.Translate(text), _button);
        public static string TextField(Rect rect, string text) => GUI.TextField(Pixels(rect), text, _field);
        public static void Box(Rect rect, string text)
        {
            Box(rect, GUIContent.none);
            GUI.Label(Pixels(new Rect(rect.x + 8, rect.y + 8, rect.width - 16, 28)), GameLocalization.Translate(text), _box);
        }
        public static void Box(Rect rect, GUIContent content)
        {
            var pixelRect = Pixels(rect);
            var previous = GUI.color;
            GUI.color = new Color(.29f, .38f, .44f, .85f);
            GUI.DrawTexture(pixelRect, Texture2D.whiteTexture);
            GUI.color = new Color(.055f, .078f, .125f, .93f);
            GUI.DrawTexture(new Rect(pixelRect.x + 1, pixelRect.y + 1, pixelRect.width - 2, pixelRect.height - 2), Texture2D.whiteTexture);
            GUI.color = previous;
        }
        public static void Bar(Rect rect, float fraction, Color color)
        {
            var pixels = Pixels(rect);
            var previous = GUI.color;
            GUI.color = new Color(.05f, .07f, .09f, 1);
            GUI.DrawTexture(pixels, Texture2D.whiteTexture);
            GUI.color = color;
            GUI.DrawTexture(new Rect(pixels.x, pixels.y, Mathf.Round(pixels.width * Mathf.Clamp01(fraction)), pixels.height), Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
