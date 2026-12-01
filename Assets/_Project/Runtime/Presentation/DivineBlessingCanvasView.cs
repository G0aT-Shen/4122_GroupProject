using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using Whisper.Blessings;

namespace Whisper.Presentation
{
    /// <summary>The presentation of a divine encounter; the presenter owns selection and transactions.</summary>
    public sealed partial class DivineBlessingCanvasView : MonoBehaviour
    {
        private static readonly Color Ink = Hex("E8E1D1"), Muted = Hex("A8B4BA"), Gold = Hex("CAB27C");
        private static readonly Color Panel = Hex("101923", .97f), Border = Hex("716650"), Cost = Hex("E5ADB6");
        private readonly List<UnityEngine.UI.Button> _cardButtons = new();
        private readonly List<CardView> _cards = new();
        private Action<int> _select, _commit;
        private Action _accept, _cancel, _advance;
        private RectTransform _choice, _dialogue, _hero, _nameplate, _dialoguePanel;
        private RectTransform _sourcePlaceholder, _acquired, _acquiredPlaceholder;
        private UnityEngine.UI.RawImage _portrait;
        private UnityEngine.UI.Image _shade;
        private CanvasGroup _visibility;
        private TextMeshProUGUI _heroName, _heroCaption;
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
        private bool _lastLargeText;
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
            if (_gamepadHints == gamepad) return;
            _gamepadHints = gamepad;
            RefreshHints();
        }

        private void RefreshHints()
        {
            var gamepad = _gamepadHints;
            RefreshChoiceHints();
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
            _altarGround = Artwork("AltarBackdrop", Root);
            Stretch(_altarGround.rectTransform);
            _hero = Rect("DeityPresence", Root);
            _shrine = Artwork("ShrineArch", _hero);
            _conversationPortraitSlot = FramedPanel("ConversationPortraitSlot", _hero, new Color(.025f, .04f, .06f, .7f));
            _conversationPortraitSlot.gameObject.SetActive(false);
            _portrait = Rect("Portrait", _hero).gameObject.AddComponent<UnityEngine.UI.RawImage>();
            _portrait.raycastTarget = false;
            _nameplate = FramedPanel("DeityNameplate", _hero, new Color(.025f, .04f, .06f, .87f));
            _sourcePlaceholder = Image("DeityEmblem", _nameplate, Color.white).rectTransform;
            _heroName = Text("DeityName", _nameplate, 48, Ink, true);
            _heroName.alignment = TextAlignmentOptions.MidlineLeft;
            _heroCaption = Text("DeityIdentity", _nameplate, 20, Gold);
            _heroCaption.alignment = TextAlignmentOptions.MidlineLeft;

            CreateAltar();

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
                BlessingGod.KindledSun => Hex("E8BB70"),
                BlessingGod.MutedNight => Hex("BAD5EF"),
                _ => Hex("DBACBF")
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
            _altarGround.gameObject.SetActive(!dialogue);
            _shrine.gameObject.SetActive(!dialogue);
            _choice.gameObject.SetActive(!dialogue); _dialogue.gameObject.SetActive(dialogue);
            ApplySpeakerPortrait();
            _sourcePlaceholder.gameObject.SetActive(!dialogue);
            ContentIconCatalog.Apply(_sourcePlaceholder.GetComponent<UnityEngine.UI.Image>(), ContentIconCatalog.Deity(offer.God));
            _nameplate.gameObject.SetActive(!dialogue);
            _heroName.text = _godName;
            _heroCaption.text = Identity(offer.God);
            _dialogueName.text = _dialogueSpeaker ?? _godName;
            _dialogueIdentity.text = _dialogueRole ?? Identity(offer.God);
            _dialogueText.text = _introduction;
            RefreshHints();
            if (!dialogue) PopulateAltar(offer);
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
        public void ShowConversation(string speaker, string role, string text, bool lastLine, bool player = false,
            Texture2D counterpartPortrait = null)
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
            _counterpartPortrait = counterpartPortrait;
            _altarGround.gameObject.SetActive(false);
            _shrine.gameObject.SetActive(false);
            _choice.gameObject.SetActive(false);
            _acquired.gameObject.SetActive(false);
            _dialogue.gameObject.SetActive(true);
            _hero.gameObject.SetActive(true);
            _nameplate.gameObject.SetActive(false);
            _sourcePlaceholder.gameObject.SetActive(false);
            // Both actors occupy this same left-hand RawImage. No counterpart art is used for a missing player.
            ApplySpeakerPortrait();
            RefreshHints();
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
            RefreshHints();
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
            _altarGround.gameObject.SetActive(false);
            _shrine.gameObject.SetActive(false);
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
            if (IsVisible && (Root.rect.size != _lastSize || _lastLanguage != GameLocalization.Language || _lastLargeText != PresentationSettings.LargeText)) Layout();
        }

        private void Layout()
        {
            if (Root == null) return;
            var w = Root.rect.width; var h = Root.rect.height;
            if (w < 1 || h < 1) return;
            _lastSize = Root.rect.size;
            _lastLanguage = GameLocalization.Language;
            _lastLargeText = PresentationSettings.LargeText;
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
            if (!_isDialogue)
            {
                LayoutAltar(w, h);
                return;
            }
            var m = 52 * scale; var gap = 26 * scale;
            var dx = w * (compact ? .32f : .36f); var dw = w - dx - m;
            Place(_hero, 0, 0, w * (compact ? .25f : .33f), h);
            Place(_conversationPortraitSlot, 34 * scale, 70 * scale, w * (compact ? .24f : .28f), h * .75f);
            float proseSize = 34 * scale * (PresentationSettings.LargeText ? 1.2f : 1);
            var dh = MeasuredHeight(_dialogueText, dw - 76 * scale, proseSize, 142 * scale, scale) + 70 * scale;
            var dy = Mathf.Min(h * .58f, h - dh - 120 * scale);
            Place(_dialoguePanel, dx, dy, dw, dh);
            var speakerW = GameLocalization.IsEnglish ? Mathf.Min(560 * scale, dw - 70 * scale) : 310 * scale;
            var speakerTextW = speakerW - 52 * scale;
            var identityH = GameLocalization.IsEnglish
                ? MeasuredHeight(_dialogueIdentity, speakerTextW, 20 * scale, 30 * scale, scale) : 30 * scale;
            var speakerNameH = GameLocalization.IsEnglish
                ? MeasuredHeight(_dialogueName, speakerTextW, 44 * scale, 68 * scale, scale) : 68 * scale;
            var speakerNameY = 24 * scale + identityH;
            var speakerH = speakerNameY + speakerNameH + 8 * scale;
            var buttonY = dy + dh + 22 * scale;
            var buttonH = 70 * scale;
            if (_standaloneDialogue && !_speakingPlayer)
            {
                var dialogueCenterY = (dy - speakerH + buttonY + buttonH) * .5f;
                FitPortrait(_portrait.rectTransform, 16 * scale, 20 * scale, dx - 32 * scale, h - 45 * scale,
                    dialogueCenterY);
            }
            else
                FitPortrait(_portrait.rectTransform, -8 * scale, 20 * scale, w * (compact ? .43f : .44f), h - 45 * scale);
            Place(_dialogueNameplate, dx + 35 * scale, dy - speakerH, speakerW, speakerH);
            PlaceText(_dialogueIdentity, 26 * scale, 21 * scale, speakerTextW, identityH, 20 * scale);
            PlaceText(_dialogueName, 26 * scale, speakerNameY, speakerTextW, speakerNameH, 44 * scale);
            PlaceText(_dialogueText, 38 * scale, 38 * scale, dw - 76 * scale, dh - 70 * scale, proseSize);
            var backW = 210 * scale;
            Place(DialogueCancelButton.transform as RectTransform, dx, buttonY, backW, buttonH);
            Place(AdvanceButton.transform as RectTransform, dx + backW + gap, buttonY, dw - backW - gap, buttonH);
            SetButtonFont(AdvanceButton, 28 * scale);
            SetButtonFont(DialogueCancelButton, 25 * scale);
        }

        private static float MeasuredHeight(TMP_Text label, float width, float fontSize, float minimum, float scale)
        {
            label.fontSize = fontSize;
            // TMP's preferred-values overload does not invoke textPreprocessor.
            var displayed = GameLocalization.Translate(label.text);
            var preferred = label.GetPreferredValues(displayed, width, float.PositiveInfinity).y;
            return Mathf.Max(minimum, Mathf.Ceil(preferred) + 2 * scale);
        }

        private void FitPortrait(RectTransform target, float x, float y, float w, float h, float? centerY = null)
        {
            if (_portrait.texture == null) { Place(target, x, y, w, h); return; }
            var ratio = _isDialogue && _speakingPlayer && _playerPortraitAspect > 0 ? _playerPortraitAspect :
                (float)_portrait.texture.width / _portrait.texture.height;
            var fw = Mathf.Min(w, h * ratio); var fh = fw / ratio;
            var bottomAlignedY = y + h - fh;
            var top = centerY.HasValue ? Mathf.Clamp(centerY.Value - fh * .5f, y, bottomAlignedY) : bottomAlignedY;
            Place(target, x + (w - fw) * .5f, top, fw, fh);
        }

        private static string Rarity(BlessingRarity value) => value switch
        { BlessingRarity.Rare => "稀有", BlessingRarity.Legendary => "传说", _ => "普通" };

        private static string Identity(BlessingGod god) => god switch
        { BlessingGod.KindledSun => "焚 雾 之 神", BlessingGod.MutedNight => "静 夜 之 神", _ => "深 渊 之 神" };

        public void SetDialogueSpeaker(string name, bool player, bool lastLine)
        {
            var role = player ? "传 奇 调 查 员" : (_offer != null ? Identity(_offer.God) : "");
            if (_speakingPlayer == player && _dialogueSpeaker == name && _dialogueRole == role && _lastDialogueLine == lastLine) return;
            _speakingPlayer = player;
            _dialogueSpeaker = name;
            _dialogueRole = role;
            _lastDialogueLine = lastLine;
            if (_dialogueName != null) _dialogueName.text = name;
            if (_dialogueIdentity != null) _dialogueIdentity.text = _dialogueRole;
            if (IsVisible && _isDialogue)
            {
                ApplySpeakerPortrait();
                Layout();
            }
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

    }

    internal sealed class DivineBlessingCardHover : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        public Action Selected;
        public void OnPointerEnter(PointerEventData eventData) => Selected?.Invoke();
        public void OnSelect(BaseEventData eventData) => Selected?.Invoke();
    }
}
