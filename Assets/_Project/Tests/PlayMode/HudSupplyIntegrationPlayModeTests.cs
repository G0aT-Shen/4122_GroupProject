using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Whisper.Levels;
using Whisper.Narrative;
using Whisper.Player;
using Whisper.Presentation;
using Object = UnityEngine.Object;

namespace Whisper.Tests.PlayMode
{
    /// <summary>Real Playable scene, committed supply events and the existing menu input pipeline.</summary>
    public sealed class HudSupplyIntegrationPlayModeTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity";
        private const string ReducedMotionKey = "Whisper.ReducedCombatMotion";
        private static readonly MethodInfo EnterRoom = typeof(DrownedPortCampaign).GetMethod(
            "EnterRoom", BindingFlags.Instance | BindingFlags.NonPublic);
        private DrownedPortCampaign _campaign;
        private CampaignNarrativeBridge _bridge;
        private CampaignHudController _hud;
        private RoomSupplyFeedbackPresenter _receipts;
        private Scene _scene;
        private Keyboard _keyboard;
        private string _profileBase, _profileDirectory, _oldProfile;
        private bool _oldNarrative, _oldStartMenu, _oldReduced, _hadReducedPreference;
        private int _oldReducedPreference;
        private InputSettings.BackgroundBehavior _oldBackground;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _oldEditorInput;
#endif
        private readonly List<RoomSupplyCommit> _commits = new();

        [UnitySetUp]
        public IEnumerator Setup()
        {
            _oldNarrative = NarrativeRuntimeOptions.Enabled;
            _oldStartMenu = NarrativeRuntimeOptions.ShowStartMenu;
            _oldProfile = NarrativeRuntimeOptions.ProfilePathOverride;
            _profileBase = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "WhisperHudSupplyIntegration"));
            _profileDirectory = Path.Combine(_profileBase, Guid.NewGuid().ToString("N"));
            NarrativeRuntimeOptions.Enabled = true;
            NarrativeRuntimeOptions.ShowStartMenu = false;
            NarrativeRuntimeOptions.ProfilePathOverride = Path.Combine(_profileDirectory, "progress.json");
            _oldReduced = CombatEffects.ReducedMotion;
            _hadReducedPreference = PlayerPrefs.HasKey(ReducedMotionKey);
            _oldReducedPreference = PlayerPrefs.GetInt(ReducedMotionKey);
            CombatEffects.SetReducedMotion(false);
            _oldBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            _oldEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            _keyboard = InputSystem.AddDevice<Keyboard>();
            Time.timeScale = 1;
            _commits.Clear();
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            _scene = SceneManager.GetActiveScene();
            yield return null; yield return null;
            _campaign = Object.FindAnyObjectByType<DrownedPortCampaign>();
            Assert.That(_campaign, Is.Not.Null);
            _bridge = _campaign.Narrative;
            Assert.That(_bridge, Is.Not.Null);
            _hud = _campaign.GetComponentInChildren<CampaignHudController>(true);
            yield return Until(() => _hud != null && _hud.Ready && _bridge.InHome, "The real home and HUD");
            _receipts = _campaign.GetComponentInChildren<RoomSupplyFeedbackPresenter>(true);
            Assert.That(_receipts, Is.Not.Null, "The real HUD must install its supply event subscriber.");
            Assert.That(EnterRoom, Is.Not.Null);
            _campaign.SupplyCommitted += OnCommit;
        }

        [UnityTearDown]
        public IEnumerator Teardown()
        {
            if (_campaign != null) _campaign.SupplyCommitted -= OnCommit;
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            Time.timeScale = 1;
            if (_scene.IsValid() && _scene.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("HUD and supply integration cleanup"));
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            // Destruction may settle a run, so keep the disposable profile until the scene is gone.
            NarrativeRuntimeOptions.Enabled = _oldNarrative;
            NarrativeRuntimeOptions.ShowStartMenu = _oldStartMenu;
            NarrativeRuntimeOptions.ProfilePathOverride = _oldProfile;
            InputSystem.settings.backgroundBehavior = _oldBackground;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = _oldEditorInput;
#endif
            CombatEffects.SetReducedMotion(_oldReduced);
            if (_hadReducedPreference) PlayerPrefs.SetInt(ReducedMotionKey, _oldReducedPreference);
            else PlayerPrefs.DeleteKey(ReducedMotionKey);
            if (!string.IsNullOrEmpty(_profileDirectory) && Directory.Exists(_profileDirectory))
            {
                string target = Path.GetFullPath(_profileDirectory);
                Assert.That(target.StartsWith(_profileBase + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase), Is.True);
                Assert.That((new DirectoryInfo(target).Attributes & FileAttributes.ReparsePoint) == 0, Is.True);
                Directory.Delete(target, true);
            }
            Time.timeScale = 1;
        }

        private void OnCommit(RoomSupplyCommit receipt) => _commits.Add(receipt);
        private string TreasureId => _campaign.Graph.Nodes.First(node => node.Kind == RoomKind.Treasure).Id;
        private void EnterSupply(string node)
        {
            EnterRoom.Invoke(_campaign, new object[] { node });
            _campaign.PlayerObject.transform.position = _campaign.RoomInteractionPosition;
            _campaign.PlayerObject.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
        }
        private static IEnumerator Until(Func<bool> predicate, string operation, float timeout = 5)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(predicate(), Is.True, "Timed out: " + operation);
        }
        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null; yield return null;
        }

        [UnityTest]
        public IEnumerator ActualSupplySuccessEmitsOnceWhileFailureLeaveAndRepeatEmitNothing()
        {
            _campaign.StartSeededRun(1);
            EnterSupply(TreasureId);
            _campaign.PlayerSan.Initialize(100, 5);
            Assert.That(_campaign.OpenRoomSupply(), Is.True);
            Assert.That(_campaign.TryChooseSupply("relic"), Is.False);
            Assert.That(_commits, Is.Empty);
            Assert.That(_receipts.ReceiptCount, Is.Zero);
            _campaign.CancelSupply();
            _campaign.PlayerSan.Initialize(100, 50);
            Assert.That(_campaign.OpenRoomSupply(), Is.True);
            float health = _campaign.PlayerHealth.ExactCurrent;
            string node = _campaign.CurrentNodeId;
            Assert.That(_campaign.TryChooseSupply("relic"), Is.True);
            Assert.That(_commits.Count, Is.EqualTo(1));
            var receipt = _commits[0];
            Assert.That(receipt.NodeId, Is.EqualTo(node));
            Assert.That(receipt.OfferId, Is.EqualTo("relic"));
            Assert.That(receipt.Kind, Is.EqualTo(RoomKind.Treasure));
            Assert.That(receipt.HealthBefore, Is.EqualTo(health));
            Assert.That(receipt.HealthAfter, Is.EqualTo(_campaign.PlayerHealth.ExactCurrent));
            Assert.That(receipt.SanBefore, Is.EqualTo(50));
            Assert.That(receipt.SanAfter, Is.EqualTo(44));
            Assert.That(receipt.CoinsAfter - receipt.CoinsBefore, Is.EqualTo(6));
            Assert.That(_receipts.ReceiptCount, Is.EqualTo(1));
            Assert.That(_receipts.IsShowing, Is.True);
            Assert.That(_campaign.TryChooseSupply("relic"), Is.False);
            Assert.That(_campaign.TryChooseSupply("bandage"), Is.False);
            Assert.That(_campaign.OpenRoomSupply(), Is.False);
            yield return null;
            Assert.That(_commits.Count, Is.EqualTo(1));
            Assert.That(_receipts.ReceiptCount, Is.EqualTo(1));

            _campaign.StartSeededRun(1);
            EnterSupply(TreasureId);
            Assert.That(_campaign.OpenRoomSupply(), Is.True);
            Assert.That(_campaign.TryChooseSupply("leave"), Is.True);
            Assert.That(_campaign.TryChooseSupply("leave"), Is.False);
            Assert.That(_campaign.RoomCleared, Is.True);
            Assert.That(_commits.Count, Is.EqualTo(1), "Leave is progression, never a successful supply receipt.");
            Assert.That(_receipts.ReceiptCount, Is.Zero);
            Assert.That(_receipts.IsShowing, Is.False);
        }

        [UnityTest]
        public IEnumerator ReceiptsDisappearAcrossRoomsAndANewRunCanCommitTheSameNodeAgain()
        {
            _campaign.StartSeededRun(1);
            EnterSupply(TreasureId);
            _campaign.PlayerSan.Initialize(100, 50);
            Assert.That(_campaign.OpenRoomSupply(), Is.True);
            Assert.That(_campaign.TryChooseSupply("relic"), Is.True);
            Assert.That(_receipts.IsShowing, Is.True);
            string firstNode = _receipts.LastReceipt.NodeId;
            EnterSupply(_campaign.Graph.Nodes.First(node => node.Kind == RoomKind.Rest).Id);
            yield return null; yield return null;
            Assert.That(_campaign.CurrentNodeId, Is.Not.EqualTo(firstNode));
            Assert.That(_receipts.IsShowing, Is.False, "A true receipt must not float above a different room.");
            Assert.That(_receipts.ReceiptCount, Is.EqualTo(1));

            _campaign.StartSeededRun(1);
            Assert.That(_receipts.ReceiptCount, Is.Zero);
            Assert.That(_receipts.LastReceipt.NodeId, Is.Null);
            Assert.That(_receipts.IsShowing, Is.False);
            EnterSupply(TreasureId);
            Assert.That(_campaign.CurrentNodeId, Is.EqualTo(firstNode));
            _campaign.PlayerSan.Initialize(100, 50);
            Assert.That(_campaign.OpenRoomSupply(), Is.True);
            Assert.That(_campaign.TryChooseSupply("relic"), Is.True);
            Assert.That(_commits.Count, Is.EqualTo(2));
            Assert.That(_receipts.ReceiptCount, Is.EqualTo(1), "The actual RunStarted subscription resets presentation deduplication.");
            _campaign.SetPresentationMenu(true);
            yield return new WaitForSecondsRealtime(RoomSupplyFeedbackPresenter.ReceiptDuration + .12f);
            Assert.That(_receipts.IsShowing, Is.False, "A paused game must still reach the receipt's finite terminal state.");
            Assert.That(_commits.Count, Is.EqualTo(2));
            _campaign.SetPresentationMenu(false);
        }

        [UnityTest]
        public IEnumerator HomeSettingsReturnsToParentAndClosingNeverLeaksGameplayInput()
        {
            yield return Press(Key.Escape);
            yield return Until(() => _bridge.Presenter.MenuInteractionReady, "Home menu entrance");
            Assert.That(_bridge.Presenter.FocusedMenuCommand, Is.EqualTo("archive"));
            yield return Press(Key.DownArrow);
            Assert.That(_bridge.Presenter.FocusedMenuCommand, Is.EqualTo("settings"));
            yield return Press(Key.Enter);
            var transition = _hud.Root.Q<CanvasPanelTransition>("modalShade");
            Assert.That(transition, Is.Not.Null);
            yield return Until(() => _campaign.PresentationMenuOpen && !_bridge.Presenter.MenuOpen && transition.CanInteract,
                "Settings acquired ownership after its parent closed");
            var controller = _campaign.PlayerObject.GetComponent<PlayerController>();
            var attack = _campaign.PlayerObject.GetComponent<PlayerAttack>();
            var position = _campaign.PlayerObject.transform.position;
            var cancel = _hud.Root.Q<Button>("modalCancel");
            Assert.That(cancel.IsInteractable(), Is.True);
            cancel.onClick.Invoke();
            Assert.That(transition.IsClosing, Is.True);
            Assert.That(_campaign.PresentationMenuOpen, Is.True, "Settings owns input until the last exit frame.");
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.W, Key.J));
            float closingDeadline = Time.realtimeSinceStartup + 5;
            while (_campaign.PresentationMenuOpen && Time.realtimeSinceStartup < closingDeadline)
            {
                Assert.That(controller.ControlsEnabled, Is.False);
                Assert.That(_campaign.PlayerInput.GameplayActive, Is.False);
                Assert.That(attack.IsAttacking, Is.False);
                yield return null;
            }
            Assert.That(_campaign.PresentationMenuOpen, Is.False, "Settings exit must reach its terminal state.");
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return Until(() => _bridge.Presenter.MenuInteractionReady, "Restored home parent");
            Assert.That(_bridge.Presenter.MenuOpen, Is.True);
            Assert.That(_bridge.Presenter.FocusedMenuCommand, Is.EqualTo("archive"));
            Assert.That(controller.ControlsEnabled, Is.False);
            Assert.That(_campaign.PlayerInput.GameplayActive, Is.False);
            Assert.That(Vector3.Distance(position, _campaign.PlayerObject.transform.position), Is.LessThan(.001f));
            Assert.That(attack.IsAttacking, Is.False);

            bool closeObserved = false, closeSuppressed = false;
            Action onVisibility = () =>
            {
                if (!_bridge.Presenter.MenuOpen)
                { closeObserved = true; closeSuppressed = _campaign.PresentationInputConsumed; }
            };
            _bridge.Presenter.MenuVisibilityChanged += onVisibility;
            yield return Press(Key.Escape);
            yield return Until(() => !_bridge.Presenter.MenuOpen, "Final parent exit");
            _bridge.Presenter.MenuVisibilityChanged -= onVisibility;
            Assert.That(closeObserved && closeSuppressed, Is.True, "The final exit consumes that frame before returning gameplay.");
            Assert.That(controller.ControlsEnabled, Is.True);
            Assert.That(_campaign.PlayerInput.GameplayActive, Is.True);
        }

        private CanvasPanelTransition PanelProbe(out GameObject root, out RectTransform panel)
        {
            root = new GameObject("Live panel lifecycle probe", typeof(RectTransform));
            panel = (RectTransform)new GameObject("Moving panel", typeof(RectTransform)).transform;
            panel.SetParent(root.transform, false);
            panel.anchoredPosition = new Vector2(40, 20);
            var transition = CanvasPanelTransition.Attach((RectTransform)root.transform, panel);
            transition.SetVisible(false, immediate: true);
            return transition;
        }

        [UnityTest]
        public IEnumerator DisablingDuringCloseFinishesTheLatestTargetOnce()
        {
            var transition = PanelProbe(out var root, out _);
            transition.SetVisible(true, immediate: true);
            int hidden = 0;
            transition.Hidden += () => hidden++;
            transition.SetVisible(false);
            transition.Advance(.02f);
            transition.enabled = false;
            Assert.That(transition.IsTransitioning, Is.False);
            Assert.That(root.activeSelf, Is.False);
            Assert.That(hidden, Is.EqualTo(1));
            transition.SetVisible(false);
            Assert.That(hidden, Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ExternalRootDisableReleasesOwnershipAndAllowsACompleteReopen()
        {
            var transition = PanelProbe(out var root, out var panel);
            var rest = new Vector2(40, 20);
            transition.SetVisible(true, immediate: true);
            int hidden = 0;
            transition.Hidden += () => hidden++;
            root.SetActive(false);
            Assert.That(transition.TargetVisible, Is.False);
            Assert.That(transition.IsTransitioning, Is.False);
            Assert.That(hidden, Is.EqualTo(1));
            transition.SetVisible(true);
            transition.Advance(CanvasPanelTransition.Duration);
            Assert.That(transition.CanInteract, Is.True);
            Assert.That(panel.anchoredPosition, Is.EqualTo(rest));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ReducedMotionPanelHandoffDoesNotMomentarilyReturnOwnershipToGameplay()
        {
            CombatEffects.SetReducedMotion(true);
            var presenter = _bridge.Presenter;
            var actions = new[] { new NarrativeAction("test_action", "Test action") };
            presenter.OpenPanel("First page", "", actions);
            int closed = 0;
            presenter.MenuVisibilityChanged += () => { if (!presenter.MenuOpen) closed++; };
            presenter.ShowArchives(Array.Empty<NarrativeArchiveView>());
            Assert.That(presenter.MenuOpen, Is.True);
            Assert.That(presenter.Archives.TargetVisible, Is.True);
            Assert.That(closed, Is.Zero);
            presenter.OpenPanel("Second page", "", actions);
            Assert.That(presenter.MenuOpen, Is.True);
            Assert.That(presenter.Archives.TargetVisible, Is.False);
            Assert.That(closed, Is.Zero);
            presenter.ClosePanel();
            Assert.That(presenter.MenuOpen, Is.False);
            Assert.That(closed, Is.EqualTo(1));
            Assert.That(_campaign.PlayerInput.GameplayActive, Is.True);
            yield return null;
        }
    }
}
