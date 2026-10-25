using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using Whisper.Blessings;

namespace Whisper.Presentation
{
    /// <summary>The presentation of a divine encounter; the presenter owns selection and transactions.</summary>
    public sealed class DivineBlessingCanvasView : MonoBehaviour
    {
        private static readonly Color Ink = Hex("E8E1D1"), Muted = Hex("A8B4BA"), Gold = Hex("CAB27C");
        private static readonly Color Panel = Hex("101923", .97f), Border = Hex("716650"), Cost = Hex("E5ADB6");
        private readonly List<UnityEngine.UI.Button> _cardButtons = new();
        private readonly List<CardView> _cards = new();
        private Action<int> _select, _commit;
        private Action _accept, _cancel, _advance;
        private RectTransform _choice, _dialogue, _hero, _header, _detail, _footer, _nameplate, _dialoguePanel;
        private RectTransform _sourcePlaceholder, _acquired, _acquiredPlaceholder;
        private UnityEngine.UI.RawImage _portrait;
        private UnityEngine.UI.Image _shade;
        private CanvasGroup _visibility;
        private TextMeshProUGUI _eyebrow, _title, _heroName, _heroCaption, _choiceHint;
        private TextMeshProUGUI _detailKicker, _detailName, _detailKind, _detailEffect, _detailNotes, _detailCost;
        private TextMeshProUGUI _sanLabel, _sanValue, _sanExplanation, _inputHint;
        private TextMeshProUGUI _dialogueName, _dialogueIdentity, _dialogueText;
        private TextMeshProUGUI _acquiredKicker, _acquiredName, _acquiredSource;
        private RectTransform _dialogueNameplate;
        private RectTransform _conversationPortraitSlot;
        private string _dialogueSpeaker, _dialogueRole;
        private bool _standaloneDialogue;
        private bool _lastDialogueLine, _postAcquisitionDialogue;
        private BlessingOffer _offer;
        private int _selected, _san, _maxSan;
        private string _godName, _introduction;
        private bool _isDialogue, _isAcquired, _interactionEnabled = true, _directSelection = true, _gamepadHints;
        private float _stageStarted;
        private bool _fadingIn;
        private Vector2 _lastSize;
        private GameLanguage _lastLanguage;
        private Color _accent;
        private Texture2D _sun, _night, _maw, _playerPortrait, _counterpartPortrait;
        private bool _speakingPlayer;
        public const string PlayerPortraitResource = "UI/Dialogue/player-portrait";
        public const string PlayerPortraitSettingsResource = "UI/Dialogue/player-portrait-settings";
        private Rect _playerPortraitUv = new Rect(0, 0, 1, 1);
        private float _playerPortraitAspect;
        [Serializable] private sealed class PortraitSettings { public PortraitUv uvRect; public float aspectRatio; }
        [Serializable] private sealed class PortraitUv { public float x, y, width, height; }

        public RectTransform Root { get; private set; }
        public IReadOnlyList<UnityEngine.UI.Button> CardButtons => _cardButtons;
        public UnityEngine.UI.Button AcceptButton { get; private set; }
        public UnityEngine.UI.Button AdvanceButton { get; private set; }
        public UnityEngine.UI.Button CancelButton { get; private set; }
        public UnityEngine.UI.Button DialogueCancelButton { get; private set; }
        public UnityEngine.UI.RawImage ConversationPortrait => _portrait;
        public bool IsVisible => Root != null && Root.gameObject.activeSelf;
        public bool IsAcquired => IsVisible && _isAcquired;
        public const float ChoiceTransitionDuration = .15f;
        public const float AcquiredDuration = .45f;

        public void SetGamepadHints(bool gamepad)
        {
            _gamepadHints = gamepad;
            if (_inputHint != null) _inputHint.text = gamepad
                ? "方向键 / 左摇杆 选择       A 接受       B 返回"
                : _directSelection ? "↑ ↓ / 1–3 选择       点击卡牌 / Enter 接受       Esc 返回"
                : "↑ ↓ / 1–3 选择       Enter 接受       Esc 返回";
            RefreshAdvanceLabel();
            if (DialogueCancelButton != null)
                DialogueCancelButton.GetComponentInChildren<TMP_Text>().text = (gamepad ? "B  /  " : "") +
                    (_standaloneDialogue ? "设置" : _postAcquisitionDialogue ? "收起" : "暂不接受");
        }

        public void Init(Transform parent, Action<int> select, Action accept, Action cancel, Action advance,
            Action<int> commit = null)
        {
            _select = select; _accept = accept; _cancel = cancel; _advance = advance; _commit = commit;
            if (Root != null) return;
            Root = Rect("DivineBlessing", parent);
            Stretch(Root);
            _shade = Root.gameObject.AddComponent<UnityEngine.UI.Image>();
            _shade.color = new Color(.018f, .028f, .045f, .68f);
            _shade.raycastTarget = true;
            _visibility = Root.gameObject.AddComponent<CanvasGroup>();
            _hero = Rect("DeityPresence", Root);
            _conversationPortraitSlot = FramedPanel("ConversationPortraitSlot", _hero, new Color(.025f, .04f, .06f, .7f));
            _conversationPortraitSlot.gameObject.SetActive(false);
            _portrait = Rect("Portrait", _hero).gameObject.AddComponent<UnityEngine.UI.RawImage>();
            _portrait.raycastTarget = false;
            _sourcePlaceholder = Image("DeityEmblem", _hero, Color.white).rectTransform;
            _nameplate = FramedPanel("DeityNameplate", _hero, new Color(.025f, .04f, .06f, .87f));
            _heroName = Text("DeityName", _nameplate, 48, Ink, true);
            _heroName.alignment = TextAlignmentOptions.Center;
            _heroCaption = Text("DeityIdentity", _nameplate, 20, Gold);
            _heroCaption.alignment = TextAlignmentOptions.Center;

            _choice = Rect("BlessingChoices", Root); Stretch(_choice);
            _header = Rect("Heading", _choice);
            _eyebrow = Text("Eyebrow", _header, 21, Gold);
            _eyebrow.text = "神 明 的 赠 予";
            _title = Text("Title", _header, 50, Ink, true);
            Rule("HeadingRule", _header, Gold);
            _choiceHint = Text("ChoiceHint", _header, 24, Muted);
            _choiceHint.text = "选择一项赐福，缔结你的契约";

            for (var i = 0; i < 3; i++) CreateCard(i);
            _detail = FramedPanel("ContractDetails", _choice, Panel);
            _detailKicker = Text("Kicker", _detail, 20, Gold); _detailKicker.text = "契 约 细 则";
            _detailName = Text("Name", _detail, 40, Ink, true);
            _detailKind = Text("Kind", _detail, 22, Gold);
            _detailEffect = Text("Effect", _detail, 27, Ink);
            _detailNotes = Text("Conditions", _detail, 23, Muted);
            _detailCost = Text("CostBreakdown", _detail, 24, Ink);
            _detailCost.lineSpacing = 3;
            Rule("DetailRule", _detail, Border);

            _footer = FramedPanel("Acceptance", _choice, Panel);
            _sanLabel = Text("SanLabel", _footer, 20, Gold); _sanLabel.text = "理 智  /  SAN";
            _sanValue = Text("SanPreview", _footer, 40, Ink, true);
            _sanExplanation = Text("SanExplanation", _footer, 21, Muted);
            AcceptButton = Button("AcceptBlessing", _footer, "接受赐福", true, () => _accept?.Invoke());
            CancelButton = Button("CancelBlessing", _footer, "暂不接受", false, () => _cancel?.Invoke());
            _inputHint = Text("InputHint", _choice, 20, Muted);
            _inputHint.text = "↑ ↓ / 1–3 选择       Enter 接受       Esc 返回";

            _dialogue = Rect("DivineIntroduction", Root); Stretch(_dialogue);
            _dialoguePanel = FramedPanel("Words", _dialogue, Panel);
            _dialogueNameplate = FramedPanel("Speaker", _dialogue, Panel);
            _dialogueIdentity = Text("Identity", _dialogueNameplate, 20, Gold);
            _dialogueName = Text("Name", _dialogueNameplate, 44, Ink, true);
            _dialogueText = Text("Introduction", _dialoguePanel, 34, Ink, true);
            AdvanceButton = Button("AdvanceToChoices", _dialogue, "聆听之后 · 查看赐福", true, () => _advance?.Invoke());
            DialogueCancelButton = Button("LeaveIntroduction", _dialogue, "暂不接受", false, () => _cancel?.Invoke());
            _acquired = FramedPanel("BlessingAcquired", Root, Panel);
            _acquiredPlaceholder = Image("BlessingIcon", _acquired, Color.white).rectTransform;
            _acquiredKicker = Text("Kicker", _acquired, 21, Gold);
            _acquiredKicker.text = "已 获 得 赐 福";
            _acquiredName = Text("Name", _acquired, 42, Ink, true);
            _acquiredSource = Text("Source", _acquired, 23, Muted);
            _acquired.gameObject.SetActive(false);
            _sun = Resources.Load<Texture2D>("UI/Deities/sun");
            _night = Resources.Load<Texture2D>("UI/Deities/night");
            _maw = Resources.Load<Texture2D>("UI/Deities/maw");
            _playerPortrait = Resources.Load<Texture2D>(PlayerPortraitResource);
            var portraitSettings = Resources.Load<TextAsset>(PlayerPortraitSettingsResource);
            if (portraitSettings != null)
            {
                var settings = JsonUtility.FromJson<PortraitSettings>(portraitSettings.text);
                if (settings?.uvRect != null && settings.uvRect.width > 0 && settings.uvRect.height > 0 && settings.aspectRatio > 0)
                {
                    _playerPortraitUv = new Rect(settings.uvRect.x, settings.uvRect.y, settings.uvRect.width, settings.uvRect.height);
                    _playerPortraitAspect = settings.aspectRatio;
                }
            }
            SetDirectSelection(true);
            Root.gameObject.SetActive(false);
        }

        public void Show(BlessingOffer offer, int selected, int san, int maxSan, string godName,
            bool dialogue, string introduction, bool postAcquisitionDialogue = false)
        {
            if (Root == null || offer == null || offer.Candidates.Count == 0) { Hide(); return; }
            selected = Mathf.Clamp(selected, 0, offer.Candidates.Count - 1);
            san = Mathf.Max(0, san); maxSan = Mathf.Max(1, maxSan);
            godName = string.IsNullOrEmpty(godName) ? "？？？" : godName;
            introduction ??= "";
            if (IsVisible && !_standaloneDialogue && !_isAcquired && ReferenceEquals(_offer, offer) && _selected == selected && _san == san &&
                _maxSan == maxSan && _godName == godName && _isDialogue == dialogue && _introduction == introduction &&
                _postAcquisitionDialogue == postAcquisitionDialogue)
                return;
            var changedStage = !IsVisible || _standaloneDialogue || _isAcquired || !ReferenceEquals(_offer, offer) || _isDialogue != dialogue;
            _standaloneDialogue = false;
            _conversationPortraitSlot.gameObject.SetActive(false);
            _offer = offer; _selected = selected;
            _san = san; _maxSan = maxSan;
            _godName = godName;
            _postAcquisitionDialogue = postAcquisitionDialogue;
            _isDialogue = dialogue; _isAcquired = false; _introduction = introduction ?? "";
            _accent = offer.God switch
            {
                BlessingGod.KindledSun => Hex("D99D58"),
                BlessingGod.MutedNight => Hex("8CB1C2"),
                _ => Hex("BF6083")
            };
            _counterpartPortrait = offer.God switch
            {
                BlessingGod.KindledSun => _sun,
                BlessingGod.MutedNight => _night,
                _ => _maw
            };
            _shade.color = new Color(.018f, .028f, .045f, .68f);
            _acquired.gameObject.SetActive(false);
            _hero.gameObject.SetActive(true);
            _choice.gameObject.SetActive(!dialogue); _dialogue.gameObject.SetActive(dialogue);
            ApplySpeakerPortrait();
            _sourcePlaceholder.gameObject.SetActive(!dialogue && _portrait.texture == null);
            ContentIconCatalog.Apply(_sourcePlaceholder.GetComponent<UnityEngine.UI.Image>(), ContentIconCatalog.Deity(offer.God));
            _nameplate.gameObject.SetActive(!dialogue);
            _heroName.text = _godName;
            _heroCaption.text = Identity(offer.God);
            _title.text = _godName + "的赐福";
            _dialogueName.text = _dialogueSpeaker ?? _godName;
            _dialogueIdentity.text = _dialogueRole ?? Identity(offer.God);
            _dialogueText.text = _introduction;
            SetGamepadHints(_gamepadHints);
            _eyebrow.color = _accent;
            while (_cards.Count < offer.Candidates.Count) CreateCard(_cards.Count);
            for (var i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                card.Root.gameObject.SetActive(i < offer.Candidates.Count);
                if (i >= offer.Candidates.Count) continue;
                var definition = offer.Candidates[i];
                var active = i == _selected;
                card.Background.color = active ? Color.Lerp(Panel, _accent, .17f) : Panel;
                foreach (var border in card.Borders) border.color = active ? Gold : Border;
                card.SelectedBar.color = active ? _accent : Color.clear;
                card.Title.text = definition.Name;
                card.Rarity.text = Rarity(definition.Rarity) + (definition.IsActive ? " · 主动" : " · 被动");
                card.Effect.text = definition.Description;
                card.Cost.text = "领取 " + definition.SelectionSanCost + " San";
                if (definition.IsActive && definition.ActiveSanCost > 0)
                    card.Cost.text += "     ·     主动另耗 " + definition.ActiveSanCost + " San / 次";
                card.Cost.color = definition.SelectionSanCost > 0 ? Cost : Muted;
                card.Number.text = (i + 1).ToString("00");
                ContentIconCatalog.Apply(card.Icon.GetComponent<UnityEngine.UI.Image>(), ContentIconCatalog.Blessing(definition.Id));
                card.Button.interactable = _interactionEnabled && !dialogue;
            }
            var current = offer.Candidates[_selected];
            _detailName.text = current.Name;
            _detailKind.text = Rarity(current.Rarity) + "  ·  " + (current.IsActive ? "主动赐福" : "被动赐福");
            _detailKind.color = _accent;
            _detailEffect.text = current.Description;
            _detailNotes.text = Notes(current);
            _detailCost.text = "领取代价    <color=#E8E1D1>" + current.SelectionSanCost + " San</color>";
            if (current.IsActive)
                _detailCost.text += "\n主动发动    <color=#E5ADB6>" + current.ActiveSanCost + " San / 次</color>";
            var after = Mathf.Max(0, _san - current.SelectionSanCost);
            _sanValue.text = _san + "  <color=#A8B4BA>→</color>  <color=" +
                (after < _san ? "#E5ADB6" : "#E8E1D1") + ">" + after + "</color>" +
                "  <size=55%><color=#A8B4BA>/ " + _maxSan + "</color></size>";
            _sanExplanation.text = current.SelectionSanCost == 0 ? "领取不消耗理智" :
                "领取代价 " + current.SelectionSanCost + " San · 实扣 " + Mathf.Min(_san, current.SelectionSanCost);
            SetInteractionEnabled(_interactionEnabled);
            Root.gameObject.SetActive(true);
            if (changedStage)
            {
                _stageStarted = Time.unscaledTime;
                _fadingIn = true;
                SetTransition(0);
            }
            Layout();
        }

        /// <summary>The same dialogue composition without a blessing offer, cards, or name reveal.</summary>
        public void ShowConversation(string speaker, string role, string text, bool lastLine, bool player = false)
        {
            if (Root == null) return;
            var changedStage = !IsVisible || !_standaloneDialogue;
            _standaloneDialogue = true;
            _isDialogue = true;
            _isAcquired = false;
            _offer = null;
            _dialogueSpeaker = speaker;
            _dialogueRole = role;
            _lastDialogueLine = lastLine;
            _introduction = text ?? "";
            _dialogueName.text = speaker ?? "";
            _dialogueIdentity.text = role ?? "";
            _dialogueText.text = _introduction;
            _speakingPlayer = player;
            _counterpartPortrait = null;
            _choice.gameObject.SetActive(false);
            _acquired.gameObject.SetActive(false);
            _dialogue.gameObject.SetActive(true);
            _hero.gameObject.SetActive(true);
            _nameplate.gameObject.SetActive(false);
            _sourcePlaceholder.gameObject.SetActive(false);
            // Both actors occupy this same left-hand RawImage. No counterpart art is used for a missing player.
            ApplySpeakerPortrait();
            SetGamepadHints(_gamepadHints);
            SetInteractionEnabled(_interactionEnabled);
            Root.gameObject.SetActive(true);
            if (changedStage)
            {
                _stageStarted = Time.unscaledTime;
                _fadingIn = true;
                SetTransition(0);
            }
            Layout();
        }

        public void SetDirectSelection(bool direct)
        {
            _directSelection = direct;
            if (AcceptButton != null) AcceptButton.gameObject.SetActive(!direct);
            if (_choiceHint != null) _choiceHint.text = direct
                ? "选择一项赐福 · 点击卡牌即可接受" : "选择一项赐福，缔结你的契约";
            SetGamepadHints(_gamepadHints);
            if (IsVisible) Layout();
        }

        /// <summary>Presentation input is disabled independently of the campaign's world pause.</summary>
        public void SetInteractionEnabled(bool enabled)
        {
            _interactionEnabled = enabled;
            var choices = enabled && !_isDialogue && !_isAcquired;
            foreach (var card in _cards) card.Button.interactable = choices;
            if (AcceptButton != null) AcceptButton.interactable = choices;
            if (CancelButton != null) CancelButton.interactable = choices;
            if (AdvanceButton != null) AdvanceButton.interactable = enabled && _isDialogue && !_isAcquired;
            if (DialogueCancelButton != null) DialogueCancelButton.interactable = enabled && _isDialogue && !_isAcquired;
            if (_visibility != null) _visibility.interactable = enabled && !_isAcquired;
        }

        /// <summary>Set normalized visibility; the presenter still owns when this view is closed.</summary>
        public void SetTransition(float visibility)
        {
            if (_visibility != null) _visibility.alpha = Mathf.Clamp01(visibility);
        }

        public void ShowAcquired(BlessingDefinition definition, string godName)
        {
            if (Root == null || definition == null) return;
            _standaloneDialogue = false;
            _conversationPortraitSlot.gameObject.SetActive(false);
            _isAcquired = true;
            _fadingIn = false;
            _stageStarted = Time.unscaledTime;
            _choice.gameObject.SetActive(false);
            _dialogue.gameObject.SetActive(false);
            _hero.gameObject.SetActive(false);
            _acquired.gameObject.SetActive(true);
            _shade.color = new Color(.018f, .028f, .045f, .22f);
            ContentIconCatalog.Apply(_acquiredPlaceholder.GetComponent<UnityEngine.UI.Image>(), ContentIconCatalog.Blessing(definition.Id));
            _acquiredKicker.color = _accent;
            _acquiredName.text = definition.Name;
            _acquiredSource.text = (string.IsNullOrEmpty(godName) ? "神明" : godName) + "  ·  " +
                Rarity(definition.Rarity) + "  ·  " + (definition.IsActive ? "主动赐福" : "被动赐福");
            SetInteractionEnabled(false);
            SetTransition(0);
            Root.gameObject.SetActive(true);
            Layout();
        }

        public void Hide()
        {
            _isAcquired = false;
            _fadingIn = false;
            if (Root != null) Root.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (!IsVisible) return;
            var elapsed = Mathf.Max(0, Time.unscaledTime - _stageStarted);
            if (_isAcquired)
            {
                var fadeIn = Mathf.Clamp01(elapsed / .08f);
                var fadeOut = Mathf.Clamp01((AcquiredDuration - elapsed) / ChoiceTransitionDuration);
                SetTransition(Mathf.Min(fadeIn, fadeOut));
            }
            else if (_fadingIn)
            {
                var progress = Mathf.Clamp01(elapsed / ChoiceTransitionDuration);
                SetTransition(Mathf.SmoothStep(0, 1, progress));
                if (progress >= 1) _fadingIn = false;
            }
            if (IsVisible && (Root.rect.size != _lastSize || _lastLanguage != GameLocalization.Language)) Layout();
        }

        private void CreateCard(int index)
        {
            var root = FramedPanel("Blessing" + (index + 1), _choice, Panel);
            var button = root.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = root.GetComponent<UnityEngine.UI.Image>();
            button.targetGraphic.raycastTarget = true;
            button.transition = UnityEngine.UI.Selectable.Transition.None;
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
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
            var card = new CardView
            {
                Root = root, Button = button, Background = root.GetComponent<UnityEngine.UI.Image>(),
                Borders = BorderImages(root), SelectedBar = Image("SelectedBar", root, Color.clear),
                Icon = Image("BlessingIcon", root, Color.white).rectTransform,
                Title = Text("Name", root, 37, Ink, true), Rarity = Text("Rarity", root, 22, Gold),
                Effect = Text("Effect", root, 27, Ink),
                Cost = Text("Cost", root, 22, Muted), Number = Text("Number", root, 21, Gold)
            };
            card.Effect.lineSpacing = 0;
            card.Cost.textWrappingMode = TextWrappingModes.NoWrap;
            card.Rarity.alignment = TextAlignmentOptions.TopRight;
            card.Number.alignment = TextAlignmentOptions.BottomRight;
            _cards.Add(card); _cardButtons.Add(button);
        }

        private void Layout()
        {
            if (Root == null) return;
            var w = Root.rect.width; var h = Root.rect.height;
            if (w < 1 || h < 1) return;
            _lastSize = Root.rect.size;
            _lastLanguage = GameLocalization.Language;
            var compact = w / h < 1.5f;
            var scale = Mathf.Clamp(Mathf.Min(w / 1920f, h / 1080f), .7f, 1.25f);
            if (_isAcquired)
            {
                var acquiredW = Mathf.Min(680 * scale, w - 80 * scale);
                var acquiredH = 190 * scale;
                var icon = 92 * scale;
                Place(_acquired, (w - acquiredW) * .5f, (h - acquiredH) * .5f, acquiredW, acquiredH);
                Place(_acquiredPlaceholder, 32 * scale, (acquiredH - icon) * .5f, icon, icon);
                var labelX = 156 * scale;
                var labelW = acquiredW - labelX - 28 * scale;
                PlaceText(_acquiredKicker, labelX, 25 * scale, labelW, 32 * scale, 21 * scale);
                PlaceText(_acquiredName, labelX, 62 * scale, labelW, 64 * scale, 42 * scale);
                PlaceText(_acquiredSource, labelX, 133 * scale, labelW, 35 * scale, 23 * scale);
                return;
            }
            if (_offer == null && !_standaloneDialogue) return;
            var m = 52 * scale; var gap = 26 * scale;
            var left = compact ? w * .25f : w * .33f;
            var contentX = left + gap;
            var contentW = w - contentX - m;
            var headerH = (compact ? 132 : 162) * scale;
            var footerH = 142 * scale;
            var footerY = h - m - footerH;
            var top = m + headerH + gap;
            var detailH = compact ? 230 * scale : footerY - top - gap;
            var detailY = compact ? footerY - gap - detailH : top;
            var cardAreaH = compact ? detailY - top - gap : footerY - top - gap;
            var cardW = compact ? contentW : contentW * .63f;
            var count = _offer != null ? Mathf.Max(1, _offer.Candidates.Count) : 0;
            var cardGap = (compact ? 26 : 14) * scale;
            var layoutCount = Mathf.Max(1, count);
            var cardH = Mathf.Min(214 * scale, (cardAreaH - cardGap * (layoutCount - 1)) / layoutCount);
            Place(_header, contentX, m, contentW, headerH);
            PlaceText(_eyebrow, 0, 0, contentW, 32 * scale, 21 * scale);
            PlaceText(_title, 0, (compact ? 30 : 40) * scale, contentW, (compact ? 68 : 76) * scale, (compact ? 44 : 50) * scale);
            Place(_header.Find("HeadingRule") as RectTransform, 0, (compact ? 105 : 118) * scale, contentW, scale);
            PlaceText(_choiceHint, 0, (compact ? 118 : 135) * scale, contentW, 35 * scale, 24 * scale);

            for (var i = 0; i < count; i++)
            {
                var c = _cards[i]; var padding = (compact ? 16 : 24) * scale;
                Place(c.Root, contentX, top + i * (cardH + cardGap), cardW, cardH);
                Place(c.SelectedBar.rectTransform, 0, 0, 4 * scale, cardH);
                var iconSize = Mathf.Min((compact ? 42 : 54) * scale, cardH * .29f);
                Place(c.Icon, padding, padding, iconSize, iconSize);
                var tx = padding + iconSize + 21 * scale;
                PlaceText(c.Title, tx, padding - 2 * scale, cardW - tx - 184 * scale, (compact ? 50 : 56) * scale, (compact ? 33 : 37) * scale);
                PlaceText(c.Rarity, cardW - 202 * scale, padding + 7 * scale, 176 * scale, 35 * scale, 24 * scale);
                // The active/passive label shares the rarity row, leaving two full lines for effects.
                var effectY = (compact ? 66 : 80) * scale;
                var costY = cardH - (compact ? 47 : 41) * scale;
                PlaceText(c.Effect, padding, effectY, cardW - padding * 2,
                    Mathf.Max(35 * scale, costY - effectY - 6 * scale), compact ? 30 * scale : 27 * scale);
                PlaceText(c.Cost, padding, costY, cardW - padding * 2 - 38 * scale,
                    (compact ? 42 : 36) * scale, (compact ? 27 : 24) * scale);
                PlaceText(c.Number, cardW - 62 * scale, costY, 36 * scale, 32 * scale, 21 * scale);
                if (GameLocalization.IsEnglish)
                {
                    // English rarity labels share the cost row so the title and effect can use the full width.
                    PlaceText(c.Title, tx, padding - 2 * scale, cardW - tx - padding, 56 * scale, (compact ? 33 : 37) * scale);
                    PlaceText(c.Rarity, cardW - 345 * scale, costY, 265 * scale, 36 * scale, 24 * scale);
                    PlaceText(c.Cost, padding, costY, cardW - padding - 355 * scale, 36 * scale, 24 * scale);
                    var englishEffectY = (compact ? 66 : 68) * scale;
                    PlaceText(c.Effect, padding, englishEffectY, cardW - padding * 2,
                        Mathf.Max(35 * scale, costY - englishEffectY - 4 * scale), compact ? 30 * scale : 27 * scale);
                }
            }
            var detailX = compact ? contentX : contentX + cardW + gap;
            var detailW = compact ? contentW : contentW - cardW - gap;
            Place(_detail, detailX, detailY, detailW, detailH);
            LayoutDetails(detailW, detailH, scale, compact);
            Place(_footer, contentX, footerY, contentW, footerH);
            LayoutFooter(contentW, footerH, scale);
            PlaceText(_inputHint, contentX, h - m + 13 * scale, contentW, 29 * scale, 19 * scale);

            var heroW = compact ? left + 26 * scale : left + 50 * scale;
            Place(_hero, 0, 0, heroW, h);
            var nameW = heroW - 60 * scale;
            var nameY = _isDialogue ? h - 220 * scale : h * .73f;
            var portraitY = _isDialogue ? 20 * scale : m;
            var portraitH = _isDialogue ? h - 45 * scale : Mathf.Max(1, nameY - portraitY - 18 * scale);
            var portraitW = _isDialogue ? w * (compact ? .43f : .44f) : heroW - 20 * scale;
            FitPortrait(_portrait.rectTransform, (_isDialogue ? -8 : 10) * scale, portraitY, portraitW, portraitH);
            Place(_conversationPortraitSlot, 34 * scale, 70 * scale, w * (compact ? .24f : .28f), h * .75f);
            var sourceSize = (compact ? 90 : 128) * scale;
            Place(_sourcePlaceholder, (heroW - sourceSize) * .5f, nameY - sourceSize - 46 * scale, sourceSize, sourceSize);
            var heroNameH = GameLocalization.IsEnglish
                ? MeasuredHeight(_heroName, nameW - 16 * scale, 44 * scale, 68 * scale, scale) : 68 * scale;
            var heroCaptionY = 17 * scale + heroNameH;
            var heroCaptionH = GameLocalization.IsEnglish
                ? MeasuredHeight(_heroCaption, nameW - 16 * scale, 19 * scale, 30 * scale, scale) : 30 * scale;
            Place(_nameplate, 30 * scale, nameY, nameW, heroCaptionY + heroCaptionH + 3 * scale);
            PlaceText(_heroName, 8 * scale, 9 * scale, nameW - 16 * scale, heroNameH, 44 * scale);
            PlaceText(_heroCaption, 8 * scale, heroCaptionY, nameW - 16 * scale, heroCaptionH, 19 * scale);

            var dx = w * (compact ? .32f : .36f); var dw = w - dx - m;
            var dy = h * .58f; var dh = 212 * scale;
            Place(_dialoguePanel, dx, dy, dw, dh);
            var speakerW = GameLocalization.IsEnglish ? Mathf.Min(560 * scale, dw - 70 * scale) : 310 * scale;
            var speakerTextW = speakerW - 52 * scale;
            var identityH = GameLocalization.IsEnglish
                ? MeasuredHeight(_dialogueIdentity, speakerTextW, 20 * scale, 30 * scale, scale) : 30 * scale;
            var speakerNameH = GameLocalization.IsEnglish
                ? MeasuredHeight(_dialogueName, speakerTextW, 44 * scale, 68 * scale, scale) : 68 * scale;
            var speakerNameY = 24 * scale + identityH;
            var speakerH = speakerNameY + speakerNameH + 8 * scale;
            Place(_dialogueNameplate, dx + 35 * scale, dy - speakerH, speakerW, speakerH);
            PlaceText(_dialogueIdentity, 26 * scale, 21 * scale, speakerTextW, identityH, 20 * scale);
            PlaceText(_dialogueName, 26 * scale, speakerNameY, speakerTextW, speakerNameH, 44 * scale);
            PlaceText(_dialogueText, 38 * scale, 38 * scale, dw - 76 * scale, dh - 70 * scale, 34 * scale);
            var backW = 210 * scale;
            Place(DialogueCancelButton.transform as RectTransform, dx, dy + dh + 22 * scale, backW, 70 * scale);
            Place(AdvanceButton.transform as RectTransform, dx + backW + gap, dy + dh + 22 * scale, dw - backW - gap, 70 * scale);
            SetButtonFont(AdvanceButton, 28 * scale);
            SetButtonFont(DialogueCancelButton, 25 * scale);
        }

        private void LayoutDetails(float w, float h, float s, bool compact)
        {
            var pad = 28 * s;
            PlaceText(_detailKicker, pad, pad, w - pad * 2, 30 * s, 20 * s);
            if (compact)
            {
                var left = w * .31f;
                PlaceText(_detailName, pad, 60 * s, left - pad, 56 * s, 34 * s);
                PlaceText(_detailKind, pad, 116 * s, left - pad, 33 * s, 22 * s);
                PlaceText(_detailEffect, left + pad, 27 * s, w - left - 2 * pad, 80 * s, 25 * s);
                PlaceText(_detailNotes, left + pad, 112 * s, w - left - 2 * pad, h - 126 * s, 22 * s);
                PlaceText(_detailCost, pad, 154 * s, left - pad, 68 * s, 22 * s);
                Place(_detail.Find("DetailRule") as RectTransform, left, pad, s, h - pad * 2);
            }
            else if (GameLocalization.IsEnglish)
            {
                // Measure the displayed English before placing each following row. Long titles
                // and conditions keep their authored font sizes without covering adjacent text.
                var textW = w - 2 * pad;
                var nameH = MeasuredHeight(_detailName, textW, 38 * s, 61 * s, s);
                var kindH = MeasuredHeight(_detailKind, textW, 22 * s, 35 * s, s);
                var effectH = MeasuredHeight(_detailEffect, textW, 27 * s, 0, s);
                var notesH = MeasuredHeight(_detailNotes, textW, 22 * s, 0, s);
                var costH = MeasuredHeight(_detailCost, textW, 22 * s, 0, s);
                var y = 65 * s;
                PlaceText(_detailName, pad, y, textW, nameH, 38 * s);
                y += nameH + 6 * s;
                PlaceText(_detailKind, pad, y, textW, kindH, 22 * s);
                y += kindH + 6 * s;
                Place(_detail.Find("DetailRule") as RectTransform, pad, y, textW, s);
                y += 13 * s;
                PlaceText(_detailEffect, pad, y, textW, effectH, 27 * s);
                y += effectH + 12 * s;
                PlaceText(_detailNotes, pad, y, textW, notesH, 22 * s);
                y += notesH + 12 * s;
                PlaceText(_detailCost, pad, Mathf.Max(y, h - pad - costH), textW, costH, 22 * s);
            }
            else
            {
                PlaceText(_detailName, pad, 85 * s, w - 2 * pad, 61 * s, 38 * s);
                PlaceText(_detailKind, pad, 156 * s, w - 2 * pad, 35 * s, 22 * s);
                Place(_detail.Find("DetailRule") as RectTransform, pad, 214 * s, w - pad * 2, s);
                PlaceText(_detailEffect, pad, 247 * s, w - pad * 2, 139 * s, 27 * s);
                PlaceText(_detailNotes, pad, 390 * s, w - pad * 2, Mathf.Max(65 * s, h - 500 * s), 22 * s);
                PlaceText(_detailCost, pad, h - 100 * s, w - pad * 2, 78 * s, 22 * s);
            }
        }

        private static float MeasuredHeight(TMP_Text label, float width, float fontSize, float minimum, float scale)
        {
            label.fontSize = fontSize;
            // TMP's preferred-values overload does not invoke textPreprocessor.
            var displayed = GameLocalization.Translate(label.text);
            var preferred = label.GetPreferredValues(displayed, width, float.PositiveInfinity).y;
            return Mathf.Max(minimum, Mathf.Ceil(preferred) + 2 * scale);
        }

        private void LayoutFooter(float w, float h, float s)
        {
            var pad = 25 * s;
            var acceptW = _directSelection ? 0 : Mathf.Min(270 * s, w * .25f);
            var cancelW = Mathf.Min(188 * s, w * .18f);
            var acceptX = w - pad - acceptW;
            var cancelX = acceptX - (_directSelection ? 0 : 18 * s) - cancelW;
            var valueW = cancelX - 2 * pad;
            PlaceText(_sanLabel, pad, 18 * s, valueW, 29 * s, 19 * s);
            PlaceText(_sanValue, pad, 48 * s, valueW, 60 * s, 40 * s);
            PlaceText(_sanExplanation, pad, 109 * s, Mathf.Max(valueW, 310 * s), 29 * s, 19 * s);
            Place(AcceptButton.transform as RectTransform, acceptX, 38 * s, acceptW, 69 * s);
            Place(CancelButton.transform as RectTransform, cancelX, 42 * s, cancelW, 61 * s);
            SetButtonFont(AcceptButton, 28 * s); SetButtonFont(CancelButton, 24 * s);
        }

        private void FitPortrait(RectTransform target, float x, float y, float w, float h)
        {
            if (_portrait.texture == null) { Place(target, x, y, w, h); return; }
            var ratio = _isDialogue && _speakingPlayer && _playerPortraitAspect > 0 ? _playerPortraitAspect :
                (float)_portrait.texture.width / _portrait.texture.height;
            var fw = Mathf.Min(w, h * ratio); var fh = fw / ratio;
            Place(target, x + (w - fw) * .5f, y + h - fh, fw, fh);
        }

        private static string Rarity(BlessingRarity value) => value switch
        { BlessingRarity.Rare => "稀有", BlessingRarity.Legendary => "传说", _ => "普通" };

        private static string Identity(BlessingGod god) => god switch
        { BlessingGod.KindledSun => "焚 雾 之 神", BlessingGod.MutedNight => "静 夜 之 神", _ => "深 渊 之 神" };

        public void SetDialogueSpeaker(string name, bool player, bool lastLine)
        {
            _speakingPlayer = player;
            _dialogueSpeaker = name;
            _dialogueRole = player ? "传 奇 调 查 员" : (_offer != null ? Identity(_offer.God) : "");
            _lastDialogueLine = lastLine;
            if (_dialogueName != null) _dialogueName.text = name;
            if (_dialogueIdentity != null) _dialogueIdentity.text = _dialogueRole;
            ApplySpeakerPortrait();
            if (IsVisible) Layout();
            RefreshAdvanceLabel();
        }

        private void ApplySpeakerPortrait()
        {
            if (_portrait == null) return;
            _portrait.texture = _isDialogue && _speakingPlayer ? _playerPortrait : _counterpartPortrait;
            _portrait.uvRect = _isDialogue && _speakingPlayer ? _playerPortraitUv : new Rect(0, 0, 1, 1);
            var hasPortrait = _portrait.texture != null;
            _portrait.enabled = hasPortrait;
            _portrait.gameObject.SetActive(hasPortrait);
            _conversationPortraitSlot.gameObject.SetActive(_isDialogue && !hasPortrait);
        }

        private void RefreshAdvanceLabel()
        {
            if (AdvanceButton == null) return;
            var label = _lastDialogueLine ? (_standaloneDialogue ? "结束对话" : _postAcquisitionDialogue ? "收起" : "查看赐福") : "继续对话";
            AdvanceButton.GetComponentInChildren<TMP_Text>().text = (_gamepadHints ? "A  /  " : "") + label;
        }

        private static string Notes(BlessingDefinition card) => card.EffectType switch
        {
            "RoomAttackSacrifice" => "每次发动须至少持有 10 San。\n最多 3 层，离开房间后清除。\n领取与主动发动分别扣费。",
            "LowSanAttack" => "按当前 San 占当前上限的比例判定。\n严格低于 30% 时生效。",
            "HighSanAttack" => "按当前 San 占当前上限的比例判定。\n达到 75% 时生效。",
            "LifeSteal" => "以实际造成的伤害为基数恢复生命。\n领取后持续生效。",
            "RevealAndRecover" => "主动发动不消耗 San。\n进入新房间后可再次使用。",
            "PreventRoomDeath" => "每个房间仅生效一次。\n进入新房间后重置。",
            "LowHealthShield" => "生命比例低于 50% 时触发。\n每个房间至多一次。",
            _ => card.IsActive ? "接受赐福后，可在战斗界面主动发动。" : "领取后自动生效。\n具体触发条件见上方效果。"
        };

        private static RectTransform Rect(string name, Transform parent)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false); return rt;
        }

        private static void Stretch(RectTransform rect)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero; }

        private static void Place(RectTransform rect, float x, float y, float w, float h)
        {
            if (rect == null) return;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(Mathf.Max(1, w), Mathf.Max(1, h));
        }

        private static UnityEngine.UI.Image Image(string name, Transform parent, Color color)
        {
            var image = Rect(name, parent).gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = color; image.raycastTarget = false; return image;
        }

        private static void Rule(string name, Transform parent, Color color) => Image(name, parent, color);

        private static RectTransform FramedPanel(string name, Transform parent, Color color)
        {
            var rect = Rect(name, parent);
            var fill = rect.gameObject.AddComponent<UnityEngine.UI.Image>(); fill.color = color; fill.raycastTarget = false;
            var top = Image("FrameTop", rect, Border).rectTransform;
            top.anchorMin = new Vector2(0, 1); top.anchorMax = Vector2.one;
            top.offsetMin = new Vector2(0, -1); top.offsetMax = Vector2.zero;
            var bottom = Image("FrameBottom", rect, Border).rectTransform;
            bottom.anchorMin = Vector2.zero; bottom.anchorMax = new Vector2(1, 0);
            bottom.offsetMin = Vector2.zero; bottom.offsetMax = new Vector2(0, 1);
            var left = Image("FrameLeft", rect, Border).rectTransform;
            left.anchorMin = Vector2.zero; left.anchorMax = new Vector2(0, 1);
            left.offsetMin = Vector2.zero; left.offsetMax = new Vector2(1, 0);
            var right = Image("FrameRight", rect, Border).rectTransform;
            right.anchorMin = new Vector2(1, 0); right.anchorMax = Vector2.one;
            right.offsetMin = new Vector2(-1, 0); right.offsetMax = Vector2.zero;
            return rect;
        }

        private static UnityEngine.UI.Image[] BorderImages(RectTransform panel) => new[]
        {
            panel.Find("FrameTop").GetComponent<UnityEngine.UI.Image>(), panel.Find("FrameBottom").GetComponent<UnityEngine.UI.Image>(),
            panel.Find("FrameLeft").GetComponent<UnityEngine.UI.Image>(), panel.Find("FrameRight").GetComponent<UnityEngine.UI.Image>()
        };

        private static TextMeshProUGUI Text(string name, Transform parent, float size, Color color, bool title = false)
        {
            var text = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            GameLocalization.Bind(text);
            text.font = CanvasUi.Font(title); text.fontSize = size; text.color = color;
            text.raycastTarget = false; text.richText = true; text.enableAutoSizing = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow; text.alignment = TextAlignmentOptions.TopLeft;
            text.margin = Vector4.zero; text.lineSpacing = 1; text.paragraphSpacing = 0;
            return text;
        }

        private static void PlaceText(TextMeshProUGUI text, float x, float y, float w, float h, float size)
        { Place(text.rectTransform, x, y, w, h); text.fontSize = size; }

        private static UnityEngine.UI.Button Button(string name, Transform parent, string label, bool primary, Action action)
        {
            var rect = FramedPanel(name, parent, primary ? Hex("473C2B") : Hex("151D27"));
            var image = rect.GetComponent<UnityEngine.UI.Image>(); image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white; colors.highlightedColor = Hex("FFF3DA");
            colors.selectedColor = Hex("FFF3DA"); colors.pressedColor = Hex("D0B77C"); colors.fadeDuration = .08f;
            button.colors = colors;
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            button.onClick.AddListener(() => action?.Invoke());
            var text = Text("Label", rect, primary ? 28 : 24, primary ? Ink : Muted, true);
            text.text = label; text.alignment = TextAlignmentOptions.Center; Stretch(text.rectTransform);
            if (primary) foreach (var border in BorderImages(rect)) border.color = Gold;
            return button;
        }

        private static void SetButtonFont(UnityEngine.UI.Button button, float size)
        { button.GetComponentInChildren<TextMeshProUGUI>().fontSize = size; }

        private static Color Hex(string hex, float alpha = 1)
        { ColorUtility.TryParseHtmlString("#" + hex, out var value); value.a = alpha; return value; }

        private sealed class CardView
        {
            public RectTransform Root, Icon;
            public UnityEngine.UI.Button Button;
            public UnityEngine.UI.Image Background, SelectedBar;
            public UnityEngine.UI.Image[] Borders;
            public TextMeshProUGUI Title, Rarity, Effect, Cost, Number;
        }
    }

    internal sealed class DivineBlessingCardHover : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        public Action Selected;
        public void OnPointerEnter(PointerEventData eventData) => Selected?.Invoke();
        public void OnSelect(BaseEventData eventData) => Selected?.Invoke();
    }
}
