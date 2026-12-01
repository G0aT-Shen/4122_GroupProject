using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Whisper.Presentation
{
    /// <summary>Scale prose and subtitles; retain authored headings and compact HUD typography.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class ReadableBodyText : MonoBehaviour
    {
        private TMP_Text _text;
        private float _size, _min, _max;
        private bool _ready, _dirty;
        public static void Bind(TMP_Text label)
        {
            var name = label.name.ToLowerInvariant();
            if (name.Contains("description") || name.Contains("paragraph") || name.Contains("subtitle") || name == "dialoguetext" || name.EndsWith("body"))
                if (label.GetComponent<ReadableBodyText>() == null) label.gameObject.AddComponent<ReadableBodyText>();
        }
        private void OnEnable() { PresentationSettings.Changed += Mark; _dirty = true; }
        private void Start()
        { EnsureReady(); _dirty = true; }
        private void EnsureReady()
        {
            if (_ready) return;
            _text = GetComponent<TMP_Text>(); _size = _text.fontSize; _min = _text.fontSizeMin; _max = _text.fontSizeMax;
            _ready = true;
        }
        public static void SetBaseSize(TMP_Text label, float size)
        {
            var prose = label.GetComponent<ReadableBodyText>();
            if (prose == null) { label.fontSize = size; return; }
            prose.EnsureReady(); prose._size = size; prose.ApplySize();
        }
        private void Mark() => _dirty = true;
        private void LateUpdate()
        {
            if (!_ready || !_dirty) return;
            ApplySize();
        }
        private void ApplySize()
        {
            _dirty = false; float scale = PresentationSettings.LargeText ? 1.2f : 1;
            _text.fontSize = _size * scale; _text.fontSizeMin = _min * scale; _text.fontSizeMax = _max * scale;
            LayoutRebuilder.MarkLayoutForRebuild(_text.rectTransform);
        }
        private void OnDisable() => PresentationSettings.Changed -= Mark;
    }
}
