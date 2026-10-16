using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Whisper.Levels;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    public sealed class CampaignUiPlayModeTests
    {
        private Scene _scene;
        private DrownedPortCampaign _campaign;
        private CampaignHudController _hud;
        private Keyboard _keyboard;
        private InputSettings.BackgroundBehavior _background;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _editorInput;
#endif
        private static void Submit(Button button)
        {
            using (var evt = NavigationSubmitEvent.GetPooled()) { evt.target = button; button.SendEvent(evt); }
        }
        [UnitySetUp] public IEnumerator Setup()
        {
            Time.timeScale = 1;
            _background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            _editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity");
            yield return null;
            _scene = SceneManager.GetActiveScene();
            _campaign = Object.FindAnyObjectByType<DrownedPortCampaign>();
            _hud = _campaign.GetComponentInChildren<CampaignHudController>();
            Assert.That(_hud, Is.Not.Null); Assert.That(_hud.Ready, Is.True);
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            Time.timeScale = 1;
            if (_scene.IsValid() && _scene.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("Campaign UI test cleanup"));
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            Time.timeScale = 1;
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            InputSystem.settings.backgroundBehavior = _background;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
#endif
        }
        [UnityTest] public IEnumerator RealUxmlShowsInitialOfferAndSubmitChargesExactlyOnce()
        {
            var offer = _campaign.Blessings.PendingOffer;
            var buttons = _hud.Root.Q<ScrollView>("modalBody").Query<Button>().ToList();
            Assert.That(buttons.Count, Is.EqualTo(offer.Candidates.Count));
            var before = _campaign.PlayerSan.Current;
            Submit(buttons[0]); Submit(buttons[0]);
            Assert.That(_campaign.TryChooseBlessing(0), Is.False);
            Assert.That(_campaign.Blessings.Owned.Count, Is.EqualTo(1));
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(before - offer.Candidates[0].SelectionSanCost));
            yield return null;
            Assert.That(_hud.Binding.Owned.Count, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator ReenableAndTwoRestartsBindCurrentServiceAndIgnoreOldButtons()
        {
            var oldButton = _hud.Root.Q<ScrollView>("modalBody").Query<Button>().First();
            var oldService = _campaign.Blessings;
            _campaign.StartSeededRun(42); _campaign.StartSeededRun(43);
            yield return null;
            Assert.That(_hud.Binding.Service, Is.SameAs(_campaign.Blessings));
            Assert.That(_hud.Binding.Service, Is.Not.SameAs(oldService));
            Submit(oldButton);
            Assert.That(_campaign.Blessings.Owned, Is.Empty);
            _hud.enabled = false;
            oldService.OpenOffer("old-service-after-disable", 3);
            _hud.enabled = true;
            yield return null;
            Assert.That(_hud.Binding.Offer, Is.SameAs(_campaign.Blessings.PendingOffer));
            Assert.That(_hud.Root.Q<ScrollView>("modalBody").Query<Button>().ToList().Count,
                Is.EqualTo(_campaign.Blessings.PendingOffer.Candidates.Count));
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator ClosingSettingsPreservesUnderlyingRewardPauseAndDisablingUiRestoresFallback()
        {
            _hud.OpenSettings(); yield return null;
            Assert.That(_campaign.PresentationMenuOpen, Is.True);
            Submit(_hud.Root.Q<Button>("modalCancel")); yield return null;
            Assert.That(_campaign.PresentationMenuOpen, Is.False);
            Assert.That(_campaign.BlessingChoiceOpen, Is.True);
            Assert.That(Time.timeScale, Is.Zero, "Closing settings must not unpause a pending reward.");
            _hud.enabled = false;
            Assert.That(_campaign.PresentationMenuOpen, Is.False);
            Assert.That(_campaign.PlayerInput.PointerBlocked, Is.False);
            _hud.enabled = true; yield return null;
            Assert.That(_hud.Ready, Is.True);
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator ExhaustedPoolCompletesEntranceWithoutLeavingInvisibleRewardModal()
        {
            var service = _campaign.Blessings;
            // Exhaust through service APIs using separate rewards; then return to the original entrance.
            service.CancelPending();
            for (var i = 0; i < 18; i++)
            {
                _campaign.PlayerSan.Initialize(100, 100);
                var offer = service.OpenOffer("pool-test-" + i, i);
                Assert.That(service.TryConfirm(offer.RewardId, offer.Candidates[0].Id), Is.True);
            }
            Assert.That(_campaign.OpenBlessingReward(), Is.True);
            yield return null;
            Assert.That(_campaign.RoomCleared, Is.True);
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator SameFrameUiCommandBlocksAttackDashAndDuplicateNumericConfirm()
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.J, Key.Space, Key.Digit1));
            InputSystem.Update();
            var button = _hud.Root.Q<ScrollView>("modalBody").Query<Button>().First();
            Submit(button);
            Assert.That(_campaign.PlayerInput.AttackPressed, Is.False);
            Assert.That(_campaign.PlayerInput.DashPressed, Is.False);
            yield return null;
            Assert.That(_campaign.Blessings.Owned.Count, Is.EqualTo(1));
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }
    }
}
