using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Whisper.Blessings;

namespace Whisper.Presentation
{
    public sealed partial class DivineBlessingCanvasView
    {
        private const string AltarPath = "UI/BlessingAltar/";
        private RawImage _altarGround, _shrine;
        private RectTransform _header, _footer, _headingRule, _footerRule;
        private TextMeshProUGUI _title, _choiceHint, _conditions, _sanLabel, _sanValue, _inputHint;
        private readonly Texture2D[] _panes = new Texture2D[3];
        private Texture2D _paper;
        private BlessingGod? _artGod;

        private sealed class CardView
        {
            public RectTransform Root, Body, Icon, CostRule;
            public UnityEngine.UI.Button Button;
            public RawImage Glass;
            public UnityEngine.UI.Image Marker;
            public UnityEngine.UI.Image[] Borders;
            public TextMeshProUGUI Title, Rarity, Effect, CostLabel, Cost;
        }

        private static RawImage Artwork(string name, Transform parent)
        {
            var art = Rect(name, parent).gameObject.AddComponent<RawImage>();
            art.raycastTarget = false;
            return art;
        }

        private void CreateAltar()
        {
            _choice = Rect("BlessingChoices", Root);
            Stretch(_choice);
            _header = Rect("Heading", _choice);
            _title = Text("Title", _header, 53, Ink, true);
            _choiceHint = Text("ChoiceHint", _header, 22, Gold);
            _headingRule = Image("HeadingRule", _header, Border).rectTransform;
            _conditions = Text("Conditions", _choice, 18, Muted);
            _conditions.alignment = TextAlignmentOptions.MidlineLeft;

            _footer = Rect("Acceptance", _choice);
            _footerRule = Image("Rule", _footer, Border).rectTransform;
            _sanLabel = Text("SanLabel", _footer, 22, Gold);
            _sanLabel.text = "领取后理智";
            _sanValue = Text("SanPreview", _footer, 36, Ink, true);
            _inputHint = Text("InputHint", _footer, 19, Muted);
            foreach (var label in new[] { _sanLabel, _sanValue, _inputHint })
                label.alignment = TextAlignmentOptions.MidlineLeft;
            AcceptButton = Button("AcceptBlessing", _footer, "接受赐福", true, () => _accept?.Invoke());
            CancelButton = Button("CancelBlessing", _footer, "暂不接受", false, () => _cancel?.Invoke());
        }

        private void RefreshChoiceHints()
        {
            if (_inputHint == null) return;
            var count = _offer?.Candidates.Count ?? 0;
            _inputHint.text = count < 2 ? "" : _gamepadHints ? "十字键 / 摇杆浏览" :
                count == 2 ? "← → / 1–2 浏览" : "← → / 1–3 浏览";
            _choiceHint.text = _directSelection && !_gamepadHints ? "选择一项赐福 · 点击彩窗接受" : "选择一项赐福";
            AcceptButton.GetComponentInChildren<TMP_Text>().text = _gamepadHints ? "A  /  接受" : "Enter  /  接受";
            CancelButton.GetComponentInChildren<TMP_Text>().text = _gamepadHints ? "B  /  暂不接受" : "Esc  /  暂不接受";
        }

        private void LoadAltarArt(BlessingGod god)
        {
            if (_artGod == god) return;
            _artGod = god;
            var theme = god switch
            {
                BlessingGod.KindledSun => "sun",
                BlessingGod.MutedNight => "night",
                _ => "maw"
            };
            var prefix = AltarPath + theme + "-";
            _altarGround.texture = Resources.Load<Texture2D>(prefix + "ground");
            _shrine.texture = Resources.Load<Texture2D>(prefix + "shrine");
            for (var i = 0; i < _panes.Length; i++)
                _panes[i] = Resources.Load<Texture2D>(prefix + "glass-" + (i + 1));
            if (_paper == null) _paper = Resources.Load<Texture2D>(AltarPath + "paper");
        }

        private void CreateCard(int index)
        {
            var root = Rect("Blessing" + (index + 1), _choice);
            // Keep the hit area stationary when the focused window lifts.
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var button = root.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() =>
            {
                if (!_interactionEnabled || _isDialogue || _isAcquired) return;
                if (_directSelection && _commit != null) _commit(index);
                else _select?.Invoke(index);
            });
            root.gameObject.AddComponent<DivineBlessingCardHover>().Selected = () =>
            {
                if (_interactionEnabled && !_isDialogue && !_isAcquired) _select?.Invoke(index);
            };
            var glass = Artwork("Glass", root);
            var body = FramedPanel("Inscription", root, Panel);
            var paper = Artwork("Paper", body);
            paper.texture = _paper;
            Stretch(paper.rectTransform);
            paper.transform.SetAsFirstSibling();
            var card = new CardView
            {
                Root = root, Glass = glass, Body = body, Button = button, Borders = BorderImages(body),
                Icon = Image("BlessingIcon", root, Color.white).rectTransform,
                Marker = Image("FocusDiamond", root, Gold),
                Rarity = Text("Rarity", body, 19, Gold),
                Title = Text("Name", body, 36, Ink, true),
                Effect = Text("Effect", body, 23, Ink),
                CostRule = Image("CostRule", body, Border).rectTransform,
                CostLabel = Text("CostLabel", body, 18, Muted),
                Cost = Text("Cost", body, 22, Gold, true)
            };
            card.Marker.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            card.CostLabel.text = "领取代价";
            card.CostLabel.alignment = TextAlignmentOptions.MidlineLeft;
            card.Cost.alignment = TextAlignmentOptions.MidlineRight;
            _cards.Add(card);
            _cardButtons.Add(button);
        }

        private void PopulateAltar(BlessingOffer offer)
        {
            LoadAltarArt(offer.God);
            _title.text = _godName + "的赐福";
            var count = offer.Candidates.Count;
            while (_cards.Count < count) CreateCard(_cards.Count);
            for (var i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                card.Root.gameObject.SetActive(i < count);
                if (i >= count) continue;
                var definition = offer.Candidates[i];
                var focus = i == _selected;
                card.Glass.texture = _panes[i % _panes.Length];
                card.Glass.color = focus ? Color.white : Hex("BEB8B4");
                card.Marker.gameObject.SetActive(focus);
                card.Marker.color = _accent;
                foreach (var line in card.Borders) line.color = focus ? _accent : Border;
                card.Rarity.color = focus ? _accent : Gold;
                card.Rarity.text = Rarity(definition.Rarity) + (definition.IsActive ? " · 主动" : " · 被动");
                card.Title.text = definition.Name;
                card.Effect.text = definition.Description;
                card.Cost.text = definition.SelectionSanCost + " SAN";
                card.Cost.color = focus ? _accent : Ink;
                ContentIconCatalog.Apply(card.Icon.GetComponent<Image>(), ContentIconCatalog.Blessing(definition.Id));
            }
            var selected = offer.Candidates[_selected];
            _conditions.text = Condition(selected);
            var after = Mathf.Max(0, _san - selected.SelectionSanCost);
            _sanValue.text = _san + "  <color=#A8B4BA>→</color>  <color=#" +
                ColorUtility.ToHtmlStringRGB(_accent) + ">" + after + "</color>" +
                "   <size=55%><color=#A8B4BA>/ " + _maxSan + "</color></size>";
        }

        // Show rules that the short catalogue description does not fully express.
        private static string Condition(BlessingDefinition card) => card.EffectType switch
        {
            "RoomAttackSacrifice" => "发动需至少 " + card.ActiveSanCost + " San，每次另扣 " + card.ActiveSanCost + " San。层数在离开房间时清除。",
            "RevealAndRecover" => "发动不消耗理智，每个房间可用一次。",
            "PreventRoomDeath" => "进入新房间后重置。",
            _ => ""
        };

        private void LayoutAltar(float w, float h)
        {
            var s = Mathf.Min(w / 1600f, h / 900f);
            var compact = w / h < 1.5f;
            var right = w * .043f;
            var contentX = w * (compact ? .255f : .29f);
            var contentW = w - contentX - right;
            var heroW = contentX - 22 * s;
            var footY = h * .866f;
            Place(_hero, 0, 0, heroW, footY);
            Place(_shrine.rectTransform, 0, 0, heroW, footY * .97f);
            FitPortrait(_portrait.rectTransform, heroW * .067f, footY * .115f, heroW * .865f, footY * .74f);
            var plateW = heroW * .86f;
            var plateH = footY * .135f;
            Place(_nameplate, heroW * .08f, footY * .843f, plateW, plateH);
            var seal = Mathf.Min(plateW * .32f, plateH * .94f);
            Place(_sourcePlaceholder, 4 * s, (plateH - seal) / 2, seal, seal);
            var textX = seal + 11 * s;
            var nameW = plateW - textX - 10 * s;
            FitText(_heroName, textX, 4 * s, nameW, plateH * .58f, 35 * s);
            FitText(_heroCaption, textX, plateH * .61f, nameW, plateH * .34f, 17 * s);

            Place(_header, contentX, h * .045f, contentW, h * .145f);
            FitText(_title, 0, 0, contentW, h * .095f, 53 * s);
            PlaceText(_choiceHint, 0, h * .10f, contentW, h * .043f, 22 * s);
            Place(_headingRule, 0, h * .147f, contentW, 1.4f * s);
            var count = _offer.Candidates.Count;
            var gap = 24 * s;
            var cardW = Mathf.Min((contentW - (count - 1) * gap) / count, 345 * s);
            var start = contentX + (contentW - count * cardW - (count - 1) * gap) / 2;
            var cardH = h * .567f;
            for (var i = 0; i < count; i++)
            {
                var card = _cards[i];
                Place(card.Root, start + i * (cardW + gap), h * .217f, cardW, cardH + 13 * s);
                LayoutWindow(card, cardW, cardH, s, i == _selected);
            }
            FitText(_conditions, contentX, h * .807f, contentW, h * .056f, 19 * s);
            var footerW = w - right * 2;
            var row = h - footY;
            Place(_footer, right, footY, footerW, row);
            Place(_footerRule, 0, 0, footerW, 1.5f * s);
            var labelW = GameLocalization.IsEnglish ? 218 * s : 130 * s;
            PlaceText(_sanLabel, 0, row * .14f, labelW, row * .64f, 21 * s);
            FitText(_sanValue, labelW, row * .14f, 280 * s, row * .64f, 36 * s);
            var buttonW = 206 * s;
            var btnX = footerW - buttonW * 2 - gap;
            PlaceText(_inputHint, btnX - 215 * s, row * .14f, 209 * s, row * .64f, 18 * s);
            var btnH = Mathf.Min(54 * s, row * .65f);
            var btnY = row * .46f - btnH / 2;
            Place(AcceptButton.transform as RectTransform, btnX, btnY, buttonW, btnH);
            Place(CancelButton.transform as RectTransform, btnX + buttonW + gap, btnY, buttonW, btnH);
            SetButtonFont(AcceptButton, 21 * s);
            SetButtonFont(CancelButton, 20 * s);
        }

        private static void LayoutWindow(CardView card, float w, float h, float s, bool focus)
        {
            var y = focus ? 0 : 13 * s;
            var glassH = Mathf.Min(h * (PresentationSettings.LargeText ? .44f : .515f), w * .86f);
            Place(card.Glass.rectTransform, 0, y, w, glassH);
            var icon = Mathf.Min(w * .385f, glassH * .48f);
            Place(card.Icon, (w - icon) / 2, y + glassH * .59f - icon / 2, icon, icon);
            var marker = 13 * s;
            Place(card.Marker.rectTransform, (w - marker) / 2, y - marker * .55f, marker, marker);
            // A second, low edge stays in view even while the player reads the price.
            var bottom = card.Borders[1].rectTransform;
            bottom.offsetMax = new Vector2(0, focus ? 3 * s : s);
            var bodyH = h - glassH;
            Place(card.Body, 0, y + glassH - s, w, bodyH + s);
            var pad = Mathf.Min(22 * s, w * .07f);
            var innerW = w - 2 * pad;
            PlaceText(card.Rarity, pad, 13 * s, innerW, 31 * s, 19 * s);
            var titleY = 46 * s;
            var titleSize = 35 * s;
            var naturalWidth = card.Title.GetPreferredValues(GameLocalization.Translate(card.Title.text)).x;
            if (naturalWidth > 0 && card.Title.fontSize > 0)
                titleSize = Mathf.Clamp(card.Title.fontSize * innerW / naturalWidth, 24 * s, titleSize);
            var titleH = MeasuredHeight(card.Title, innerW, titleSize, 43 * s, s);
            PlaceText(card.Title, pad, titleY, innerW, titleH, titleSize);
            var costY = bodyH - 50 * s;
            var effectY = titleY + titleH + 8 * s;
            FitText(card.Effect, pad, effectY, innerW, costY - effectY - 8 * s, 22 * s * (PresentationSettings.LargeText ? 1.2f : 1));
            Place(card.CostRule, pad, costY, innerW, s);
            PlaceText(card.CostLabel, pad, costY + 2 * s, innerW * .6f, 46 * s, 18 * s);
            PlaceText(card.Cost, pad + innerW * .60f, costY + 2 * s, innerW * .40f, 46 * s, 23 * s);
        }

        private static void FitText(TextMeshProUGUI label, float x, float y, float w, float h, float size)
        {
            var rendered = GameLocalization.Translate(label.text);
            label.fontSize = size;
            for (var step = 1; step <= 8 && label.GetPreferredValues(rendered, w, float.PositiveInfinity).y > h; step++)
                label.fontSize = size * (1 - .045f * step);
            Place(label.rectTransform, x, y, w, h);
        }
    }
}
