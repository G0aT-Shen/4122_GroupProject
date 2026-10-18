using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Whisper.Blessings;
using Whisper.Levels;

namespace Whisper.Presentation
{
    /// <summary>Runtime UI for the real campaign, installed without rewriting shared scenes/prefabs.</summary>
    [DefaultExecutionOrder(-200)]
    public sealed class CampaignHudController : MonoBehaviour
    {
        public const string ResourcePath = "UI/CampaignHud";
        private enum Menu { None, Settings, Owned }
        private static PanelSettings _sharedPanel;
        private DrownedPortCampaign _campaign;
        private UIDocument _document;
        private VisualElement _root, _shade, _modalBody, _settings, _tint;
        private Label _room, _health, _san, _held, _hint, _notice, _status, _modalTitle;
        private Label _godWhisper;
        private ProgressBar _healthBar, _sanBar;
        private Button _cancel, _mist, _sacrifice;
        private readonly BlessingUiBinding _binding = new();
        private CampaignAudio _audio;
        private SanDisplayModel _sanModel;
        private bool _statsDirty = true;
        private Menu _menu;
        private object _renderedOffer;
        private string _renderedNode;
        private bool _renderedChoice, _renderedEnd, _dirty = true;
        private int _lastCommandFrame = -1;
        public bool Ready { get; private set; }
        public VisualElement Root => _root;
        public BlessingUiBinding Binding => _binding;

        public static CampaignHudController Install(DrownedPortCampaign campaign)
        {
            var existing = campaign.GetComponentInChildren<CampaignHudController>(true);
            if (existing != null) return existing;
            var tree = Resources.Load<VisualTreeAsset>(ResourcePath);
            var theme = Resources.Load<ThemeStyleSheet>("UI/CampaignTheme");
            if (tree == null || theme == null)
            {
                Debug.LogWarning("Campaign HUD assets unavailable; keeping the existing fallback HUD.", campaign);
                return null;
            }
            if (_sharedPanel == null)
            {
                _sharedPanel = ScriptableObject.CreateInstance<PanelSettings>();
                _sharedPanel.name = "Whisper shared runtime panel";
                _sharedPanel.themeStyleSheet = theme;
                _sharedPanel.scaleMode = PanelScaleMode.ConstantPixelSize;
                _sharedPanel.scale = Mathf.Clamp(Screen.height / 900f, .85f, 2f);
            }
            var owner = new GameObject("Campaign UI Toolkit");
            owner.SetActive(false); owner.transform.SetParent(campaign.transform, false);
            var document = owner.AddComponent<UIDocument>();
            document.panelSettings = _sharedPanel; document.sortingOrder = 100;
            document.visualTreeAsset = tree;
            var controller = owner.AddComponent<CampaignHudController>();
            controller._campaign = campaign; controller._document = document;
            controller._audio = owner.AddComponent<CampaignAudio>();
            owner.SetActive(true);
            return controller;
        }

        private void OnEnable() => TryInitialize();
        private void TryInitialize()
        {
            if (Ready || _campaign == null || _document == null) return;
            _root = _document.rootVisualElement;
            // UIDocument may recreate its tree later in the same activation sequence.
            if (_root == null || _root.Q("campaignHud") == null) return;
            _root.style.display = DisplayStyle.Flex;
            _root.pickingMode = PickingMode.Ignore;
            if (CrispHud.Font != null) _root.style.unityFont = CrispHud.Font;
            _shade = _root.Q("modalShade"); _modalBody = _root.Q<ScrollView>("modalBody");
            _settings = _root.Q("settingsBody"); _tint = _root.Q("sanTint");
            _room = _root.Q<Label>("roomName"); _health = _root.Q<Label>("healthValue");
            _san = _root.Q<Label>("sanValue"); _held = _root.Q<Label>("heldGods");
            _hint = _root.Q<Label>("interactionHint"); _notice = _root.Q<Label>("notice");
            _godWhisper = _root.Q<Label>("godWhisper");
            _status = _root.Q<Label>("combatStatus"); _modalTitle = _root.Q<Label>("modalTitle");
            _healthBar = _root.Q<ProgressBar>("healthBar"); _sanBar = _root.Q<ProgressBar>("sanBar");
            _cancel = _root.Q<Button>("modalCancel");
            _mist = _root.Q<Button>("mistAction"); _sacrifice = _root.Q<Button>("sacrificeAction");
            _root.Q<Button>("openSettings").clicked += OpenSettings;
            _root.Q<Button>("openOwned").clicked += OpenOwned;
            _cancel.clicked += CancelModal;
            _mist.clicked += ActivateMist; _sacrifice.clicked += ActivateSacrifice;
            _binding.Changed += MarkDirty;
            _campaign.RunStarted += RunStarted;
            _sanModel = new SanDisplayModel(_campaign.PlayerSan);
            _sanModel.Changed += StatsChanged;
            _campaign.PlayerHealth.Changed += HealthChanged;
            PresentationSettings.Changed += SettingsChanged;
            _audio.enabled = true;
            _audio.Bind(_campaign.Blessings);
            SetupSettings();
            PresentationSettings.Apply();
            _binding.Bind(_campaign.Blessings);
            Ready = true; _dirty = true;
            Refresh();
        }

        private void OnDisable()
        {
            var hadView = Ready;
            Ready = false;
            if (_campaign != null)
            {
                _campaign.RunStarted -= RunStarted;
                _campaign.SetPresentationMenu(false);
                if (_campaign.PlayerInput != null) _campaign.PlayerInput.PointerBlocked = false;
            }
            _binding.Changed -= MarkDirty;
            _binding.Dispose();
            if (_sanModel != null) { _sanModel.Changed -= StatsChanged; _sanModel.Dispose(); _sanModel = null; }
            if (_campaign != null && _campaign.PlayerHealth != null) _campaign.PlayerHealth.Changed -= HealthChanged;
            if (_audio != null) _audio.enabled = false;
            PresentationSettings.Changed -= SettingsChanged;
            if (hadView && _root != null)
            {
                _root.style.display = DisplayStyle.None;
                _root.Q<Button>("openSettings").clicked -= OpenSettings;
                _root.Q<Button>("openOwned").clicked -= OpenOwned;
                _cancel.clicked -= CancelModal;
                _mist.clicked -= ActivateMist; _sacrifice.clicked -= ActivateSacrifice;
            }
            if (hadView) TeardownSettings();
            _menu = Menu.None;
            PresentationSettings.Save();
        }

        private void MarkDirty() => _dirty = true;
        private void RunStarted()
        {
            _menu = Menu.None;
            _binding.Bind(_campaign.Blessings);
            _audio.Bind(_campaign.Blessings);
        }
        private void StatsChanged() => _statsDirty = true;
        private void HealthChanged(int current, int maximum) => _statsDirty = true;
        private void SettingsChanged() { _dirty = true; _statsDirty = true; }

        private void Update()
        {
            if (!Ready) TryInitialize();
            if (!Ready || _campaign == null) return;
            // Query the panel before player Update, including on the first mouse-down frame.
            var blocked = _campaign.DebugPanelOpen;
            if (!blocked && Mouse.current != null && _root.panel != null)
            {
                var position = Mouse.current.position.ReadValue();
                position.y = Screen.height - position.y;
                var hit = _root.panel.Pick(RuntimePanelUtils.ScreenToPanel(_root.panel, position));
                blocked = hit != null && hit != _root;
            }
            _campaign.PlayerInput.PointerBlocked = blocked;
            if (_menu != Menu.None && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                CancelModal();
        }
        private void LateUpdate() { if (Ready && _campaign != null) Refresh(); }

        private void Refresh()
        {
            _sharedPanel.scale = Mathf.Clamp(Screen.height / 900f, .85f, 2f);
            _root.EnableInClassList("compact", Screen.width < 1100);
            if (_root.panel != null)
            {
                var safe = Screen.safeArea;
                var topLeft = RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(safe.xMin, Screen.height - safe.yMax));
                var bottomRight = RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(safe.xMax, Screen.height - safe.yMin));
                var safeHud = _root.Q("safeHud");
                safeHud.style.left = topLeft.x + 16; safeHud.style.top = topLeft.y + 16;
                safeHud.style.right = Mathf.Max(16, _root.layout.width - bottomRight.x + 16);
                safeHud.style.bottom = Mathf.Max(16, _root.layout.height - bottomRight.y + 16);
            }
            _root.style.visibility = _campaign.DebugPanelOpen ? Visibility.Hidden : Visibility.Visible;
            var san = _campaign.PlayerSan;
            var health = _campaign.PlayerHealth;
            _room.text = _campaign.RoomTitle;
            if (_statsDirty)
            {
                _statsDirty = false;
                _health.text = $"生命 {health.Current}/{health.Max}";
                _healthBar.value = health.Max > 0 ? 100f * health.ExactCurrent / health.Max : 0;
                _san.text = $"理智 {_sanModel.Current}/{_sanModel.Maximum} · {SanFeedbackModel.Name(SanFeedbackModel.Band(_sanModel.Current))}";
                _sanBar.value = _sanModel.Percent;
                ApplySanAppearance(_sanModel.Current);
            }
            _hint.text = _campaign.InteractionHint;
            _notice.text = _campaign.Notice;
            if (_godWhisper != null)
            {
                _godWhisper.text = _campaign.Soundscape != null ? _campaign.Soundscape.Subtitle : "";
                Show(_godWhisper, !string.IsNullOrEmpty(_godWhisper.text));
            }
            _held.text = $"赐福 {_binding.Owned.Count} · " + string.Join(" / ", _binding.HeldGods.Select(BlessingCatalog.GodName));
            var runtime = _campaign.BlessingRuntime;
            _status.text = runtime == null ? "" : $"护盾 {runtime.Shield:0.#}" + (runtime.IsHidden ? " · 潜行" : "") +
                (runtime.NextCriticalReady ? " · 下击必暴击" : "") + (runtime.DashDefenseActive ? " · 闪避减伤" : "");
            if (_campaign.Wave > 0 && !_campaign.RoomCleared)
                _status.text = $"第 {_campaign.Wave} 波 · 敌人 {_campaign.ActiveEnemyCount}" +
                    (string.IsNullOrEmpty(_status.text) ? "" : " · " + _status.text);
            var active = !_campaign.PresentationMenuOpen && !_campaign.BlessingChoiceOpen && !_campaign.RoomChoiceOpen &&
                !_campaign.DebugPanelOpen && !health.IsDead && !_campaign.Victory;
            Show(_mist, runtime != null && runtime.Has("sun_break_mist"));
            Show(_sacrifice, runtime != null && runtime.Has("maw_sacrifice"));
            _mist.SetEnabled(active && runtime != null && !runtime.RoomRevealed);
            _sacrifice.SetEnabled(active && runtime != null && san.Current >= 10 && runtime.SacrificeStacks < 3);
            _mist.text = runtime != null && runtime.RoomRevealed ? "Z · 破雾之光 · 本房已用" : "Z · 破雾之光 · 回复 6 理智";
            _sacrifice.text = $"X · 献祭 · 10 理智 · {runtime?.SacrificeStacks ?? 0}/3";
            _audio.Refresh(san.Current, Time.timeScale == 0 || health.IsDead || _campaign.Victory);
            var end = health.IsDead || _campaign.Victory;
            if (_dirty || !ReferenceEquals(_renderedOffer, _binding.Offer) || _renderedNode != _campaign.CurrentNodeId ||
                _renderedChoice != _campaign.RoomChoiceOpen || _renderedEnd != end)
            {
                _dirty = false; _renderedOffer = _binding.Offer; _renderedNode = _campaign.CurrentNodeId;
                _renderedChoice = _campaign.RoomChoiceOpen; _renderedEnd = end;
                RenderModal(end);
            }
        }

        private void ApplySanAppearance(int san)
        {
            var strength = SanFeedbackModel.Strength(san, PresentationSettings.SanIntensity);
            // Static tint and edge pressure: no flashing, periodic brightness or camera displacement.
            _tint.style.backgroundColor = new Color(.24f, .05f, .16f, strength * .1f);
            foreach (var edge in _tint.Children()) edge.style.backgroundColor = new Color(.04f, .03f, .08f, strength * .45f);
            foreach (SanBand band in Enum.GetValues(typeof(SanBand)))
                _sanBar.EnableInClassList("san-" + band.ToString().ToLowerInvariant(), band == SanFeedbackModel.Band(san));
        }
        private static void Show(VisualElement element, bool visible) => element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        private bool Command()
        {
            if (_lastCommandFrame == Time.frameCount) return false;
            _lastCommandFrame = Time.frameCount;
            _campaign.ConsumePresentationInput();
            return true;
        }
        public void OpenSettings()
        {
            if (!Ready || _campaign.DebugPanelOpen || !Command()) return;
            _menu = Menu.Settings; _campaign.SetPresentationMenu(true); _dirty = true;
        }
        private void OpenOwned()
        {
            if (!Command()) return;
            _menu = Menu.Owned; _campaign.SetPresentationMenu(true); _dirty = true;
        }
        private void CancelModal()
        {
            if (!Command()) return;
            if (_menu != Menu.None)
            {
                _menu = Menu.None; _campaign.SetPresentationMenu(false); PresentationSettings.Save();
            }
            else if (_binding.Offer != null) _binding.Cancel();
            else if (_campaign.RoomChoiceOpen) _campaign.CancelRoomChoice();
            _audio.Cancel(); _dirty = true;
        }
        private void ActivateMist() { if (Command()) _campaign.TryActivateBlessing("sun_break_mist"); }
        private void ActivateSacrifice() { if (Command()) _campaign.TryActivateBlessing("maw_sacrifice"); }

        private void RenderModal(bool end)
        {
            _modalBody.Clear();
            var visible = _menu != Menu.None || end || _binding.Offer != null || _campaign.RoomChoiceOpen;
            Show(_shade, visible); Show(_settings, _menu == Menu.Settings);
            Show(_modalBody, _menu != Menu.Settings); Show(_cancel, !end || _menu != Menu.None);
            if (!visible) return;
            _cancel.text = _menu != Menu.None ? "Esc · 返回" : _binding.Offer != null ? "Esc · 暂不领取" : "Esc · 返回房间";
            if (_menu == Menu.Settings) { _modalTitle.text = "暂停与设置"; return; }
            if (_menu == Menu.Owned)
            {
                _modalTitle.text = "已获得的赐福";
                foreach (var card in _binding.Owned) AddDescription(_modalBody, card);
                if (_binding.Owned.Count == 0) _modalBody.Add(new Label("尚未获得赐福"));
                return;
            }
            if (end)
            {
                _modalTitle.text = _campaign.Victory ? "潮蚀主教已被击败" : "缄默者倒下了";
                AddButton("R · 重新开始", () => { if (Command()) _campaign.RestartRun(); }); return;
            }
            if (_binding.Offer != null)
            {
                var offer = _binding.Offer; var service = _binding.Service;
                _modalTitle.text = BlessingCatalog.GodName(offer.God) + " · 选择赐福";
                for (var i = 0; i < offer.Candidates.Count; i++)
                {
                    var card = offer.Candidates[i];
                    var button = AddButton($"{i + 1} · {card.Name} · {Rarity(card.Rarity)} · 选择消耗 {card.SelectionSanCost} 理智", () =>
                    {
                        if (Command()) _binding.Confirm(service, offer, card.Id);
                    });
                    button.tooltip = card.Description;
                    _modalBody.Add(new Label(card.Description) { name = "description-" + card.Id });
                }
                return;
            }
            _modalTitle.text = "选择下一间房";
            var node = _campaign.CurrentNodeId;
            var index = 0;
            foreach (var id in _campaign.RoomChoices)
            {
                var destination = id;
                AddButton($"{++index} · {_campaign.ChoiceName(id)}", () =>
                {
                    if (Command() && node == _campaign.CurrentNodeId && _campaign.TryTravelTo(destination)) _audio.Confirm();
                });
            }
        }
        private Button AddButton(string text, Action action)
        {
            var button = new Button(action) { text = text }; _modalBody.Add(button); return button;
        }
        private static string Rarity(BlessingRarity rarity) => rarity == BlessingRarity.Common ? "普通" : rarity == BlessingRarity.Rare ? "稀有" : "传说";
        private static void AddDescription(VisualElement parent, BlessingDefinition card)
        {
            var label = new Label($"{BlessingCatalog.GodName(card.God)} · {card.Name} · {Rarity(card.Rarity)}\n{card.Description}" +
                (card.IsActive ? $"\n主动消耗：{card.ActiveSanCost} 理智" : ""));
            label.AddToClassList("owned-card"); parent.Add(label);
        }

        private void SetupSettings()
        {
            _root.Q<Slider>("masterVolume").SetValueWithoutNotify(PresentationSettings.MasterVolume);
            _root.Q<Slider>("musicVolume").SetValueWithoutNotify(PresentationSettings.MusicVolume);
            _root.Q<Slider>("effectsVolume").SetValueWithoutNotify(PresentationSettings.EffectsVolume);
            _root.Q<Slider>("ambienceVolume").SetValueWithoutNotify(PresentationSettings.AmbienceVolume);
            _root.Q<Slider>("voiceVolume").SetValueWithoutNotify(PresentationSettings.VoiceVolume);
            _root.Q<Toggle>("screenShake").SetValueWithoutNotify(PresentationSettings.ScreenShake);
            _root.Q<Toggle>("reducedMotion").SetValueWithoutNotify(CombatEffects.ReducedMotion);
            _root.Q<DropdownField>("sanIntensity").choices = new System.Collections.Generic.List<string> { "关闭", "低", "中" };
            _root.Q<DropdownField>("sanIntensity").index = (int)PresentationSettings.SanIntensity;
            _root.Q<Slider>("masterVolume").RegisterValueChangedCallback(MasterChanged);
            _root.Q<Slider>("musicVolume").RegisterValueChangedCallback(MusicChanged);
            _root.Q<Slider>("effectsVolume").RegisterValueChangedCallback(EffectsChanged);
            _root.Q<Slider>("ambienceVolume").RegisterValueChangedCallback(AmbienceChanged);
            _root.Q<Slider>("voiceVolume").RegisterValueChangedCallback(VoiceChanged);
            _root.Q<Toggle>("screenShake").RegisterValueChangedCallback(ShakeChanged);
            _root.Q<Toggle>("reducedMotion").RegisterValueChangedCallback(MotionChanged);
            _root.Q<DropdownField>("sanIntensity").RegisterValueChangedCallback(SanChanged);
        }
        private void TeardownSettings()
        {
            if (_root == null) return;
            _root.Q<Slider>("masterVolume").UnregisterValueChangedCallback(MasterChanged);
            _root.Q<Slider>("musicVolume").UnregisterValueChangedCallback(MusicChanged);
            _root.Q<Slider>("effectsVolume").UnregisterValueChangedCallback(EffectsChanged);
            _root.Q<Slider>("ambienceVolume").UnregisterValueChangedCallback(AmbienceChanged);
            _root.Q<Slider>("voiceVolume").UnregisterValueChangedCallback(VoiceChanged);
            _root.Q<Toggle>("screenShake").UnregisterValueChangedCallback(ShakeChanged);
            _root.Q<Toggle>("reducedMotion").UnregisterValueChangedCallback(MotionChanged);
            _root.Q<DropdownField>("sanIntensity").UnregisterValueChangedCallback(SanChanged);
        }
        private void MasterChanged(ChangeEvent<float> e) => PresentationSettings.SetMasterVolume(e.newValue);
        private void MusicChanged(ChangeEvent<float> e) => PresentationSettings.SetMusicVolume(e.newValue);
        private void EffectsChanged(ChangeEvent<float> e) => PresentationSettings.SetEffectsVolume(e.newValue);
        private void AmbienceChanged(ChangeEvent<float> e) => PresentationSettings.SetAmbienceVolume(e.newValue);
        private void VoiceChanged(ChangeEvent<float> e) => PresentationSettings.SetVoiceVolume(e.newValue);
        private void ShakeChanged(ChangeEvent<bool> e) => PresentationSettings.SetScreenShake(e.newValue);
        private void MotionChanged(ChangeEvent<bool> e) => CombatEffects.SetReducedMotion(e.newValue);
        private void SanChanged(ChangeEvent<string> e) => PresentationSettings.SetSanIntensity((SanEffectIntensity)_root.Q<DropdownField>("sanIntensity").index);
    }
}
