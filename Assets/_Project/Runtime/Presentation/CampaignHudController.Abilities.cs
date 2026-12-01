using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Whisper.Presentation
{
    public sealed partial class CampaignHudController
    {
        private sealed class AbilityBadge
        {
            private readonly Button _button;
            private readonly Image _icon;
            private readonly TMP_Text _key;
            private int _slot = -1;

            internal AbilityBadge(Transform parent, string name, string id, string caption, Action activate)
            {
                _button = CanvasUi.Button(name, parent, caption, activate);
                _button.image.sprite = Resources.Load<Sprite>("UI/CombatAbilityRim");
                _button.image.color = Color.white;
                var title = _button.GetComponentInChildren<TMP_Text>();
                title.font = CanvasUi.Font(true);
                HarborBrass.Size(title, 20, 16);
                Place(title.rectTransform, Vector2.zero, Vector2.right, new Vector2(-24, -31), new Vector2(24, -2));
                _icon = CanvasUi.Image("BlessingIcon", _button.transform, Color.white);
                ContentIconCatalog.Apply(_icon, ContentIconCatalog.Blessing(id));
                Place(_icon.rectTransform, Vector2.zero, Vector2.one, Vector2.one * 11, -Vector2.one * 11);
                var keycap = CanvasUi.Image("Keycap", _button.transform, HarborBrass.Gold);
                Place(keycap.rectTransform, Vector2.zero, Vector2.zero, new Vector2(-3, -4), new Vector2(26, 21));
                var ink = CanvasUi.Image("Inset", keycap.transform, CanvasUi.Ink);
                Place(ink.rectTransform, Vector2.zero, Vector2.one, Vector2.one, -Vector2.one);
                _key = CanvasUi.Text("Key", ink.transform, "", 18, CanvasUi.Paper);
                _key.alignment = TextAlignmentOptions.Center;
                _key.enableAutoSizing = true; _key.fontSizeMin = 8; _key.fontSizeMax = 18;
            }

            internal void Refresh(bool owned, bool acceptsInput, bool available, string key, int slot)
            {
                Show(_button, owned);
                if (!owned) return;
                if (_slot != slot)
                {
                    _slot = slot;
                    // Stack upwards to keep both actions clear of the rail even at 4:3.
                    var bottom = 64 + slot * 115;
                    Place((RectTransform)_button.transform, Vector2.right, Vector2.right,
                        new Vector2(-149, bottom), new Vector2(-75, bottom + 74));
                }
                SetText(_key, key);
                _button.interactable = acceptsInput;
                _icon.color = available ? Color.white : new Color(.48f, .48f, .48f, .82f);
            }
        }

        private void AddOwnedEmblems()
        {
            var row = CanvasUi.Rect("OwnedGods", _modalBody, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            row.gameObject.AddComponent<LayoutElement>().minHeight = 74;
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 16;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childForceExpandWidth = false;
            foreach (var god in _binding.HeldGods)
            {
                var icon = CanvasUi.Image("Emblem", row, Color.white);
                ContentIconCatalog.Apply(icon, ContentIconCatalog.Deity(god));
                var size = icon.gameObject.AddComponent<LayoutElement>();
                size.preferredWidth = size.preferredHeight = 64;
                var label = CanvasUi.Text("GodName", row, _campaign.DisplayGodName(god), 22, CanvasUi.Paper, true);
                label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }
        }
    }
}
