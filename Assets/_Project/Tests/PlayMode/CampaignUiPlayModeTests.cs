using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using TMPro;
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
        private Mouse _mouse;
        private Gamepad _gamepad;
        private InputSettings.BackgroundBehavior _background;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _editorInput;
#endif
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
            yield return null;
            _scene = SceneManager.GetActiveScene();
            _campaign = Object.FindAnyObjectByType<DrownedPortCampaign>();
            _hud = _campaign.GetComponentInChildren<CampaignHudController>();
            Assert.That(_hud, Is.Not.Null);
            Assert.That(_hud.Ready, Is.True);
            yield return new WaitForSecondsRealtime(DivineBlessingCanvasView.EntranceDuration + .05f);
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            Time.timeScale = 1;
            if (_scene.IsValid() && _scene.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("Canvas UI test cleanup"));
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            Time.timeScale = 1;
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            if (_mouse != null) InputSystem.RemoveDevice(_mouse);
            if (_gamepad != null) InputSystem.RemoveDevice(_gamepad);
            InputSystem.settings.backgroundBehavior = _background;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
#endif
        }
        [UnityTest] public IEnumerator BrowsingDoesNotChargeAndExplicitAcceptanceChargesExactlyOnce()
        {
            var offer = _campaign.Blessings.PendingOffer;
            var view = _hud.BlessingView;
            Assert.That(view.CardButtons.Count(button => button.gameObject.activeInHierarchy), Is.EqualTo(offer.Candidates.Count));
            var before = _campaign.PlayerSan.Current;
            view.CardButtons[1].onClick.Invoke();
            yield return null;
            Assert.That(_hud.SelectedBlessing, Is.EqualTo(1));
            Assert.That(_campaign.Blessings.Owned, Is.Empty);
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(before));
            view.AcceptButton.onClick.Invoke();
            view.AcceptButton.onClick.Invoke();
            Assert.That(_campaign.TryChooseBlessing(0), Is.False);
            Assert.That(_campaign.Blessings.Owned.Single().Id, Is.EqualTo(offer.Candidates[1].Id));
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(Mathf.Max(0, before - offer.Candidates[1].SelectionSanCost)));
            Assert.That(Time.timeScale, Is.Zero, "Success feedback must retain the presentation pause.");
            yield return new WaitForSecondsRealtime(DivineBlessingCanvasView.AcceptanceDuration + .05f);
            Assert.That(view.IsVisible, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator CanvasHasOneEventSystemAndReadableFontsWithControlsInsideViewport()
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            var canvas = _hud.GetComponent<Canvas>();
            Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
            Assert.That(_hud.GetComponent<CanvasScaler>().uiScaleMode, Is.EqualTo(CanvasScaler.ScaleMode.ScaleWithScreenSize));
            Assert.That(_hud.GetComponent<GraphicRaycaster>(), Is.Not.Null);
            Assert.That(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            foreach (var text in _hud.BlessingView.Root.GetComponentsInChildren<TMP_Text>())
            {
                Assert.That(text.font, Is.Not.Null, text.name);
                Assert.That(text.font.HasCharacters(text.text, out uint[] missing, true, false), Is.True, text.name + " missing glyphs");
                Assert.That(text.enableAutoSizing, Is.False, text.name);
            }
            foreach (var button in _hud.BlessingView.CardButtons.Concat(new[] { _hud.BlessingView.AcceptButton, _hud.BlessingView.CancelButton }))
            {
                if (!button.gameObject.activeInHierarchy) continue;
                var corners = new Vector3[4];
                ((RectTransform)button.transform).GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    Assert.That(corner.x, Is.InRange(-1f, Screen.width + 1f), button.name);
                    Assert.That(corner.y, Is.InRange(-1f, Screen.height + 1f), button.name);
                }
            }
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator CancelReopenAndRestartsKeepTheCorrectRewardSnapshot()
        {
            var offer = _campaign.Blessings.PendingOffer;
            var oldService = _campaign.Blessings;
            var before = _campaign.PlayerSan.Current;
            _hud.BlessingView.CancelButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(.18f);
            Assert.That(_campaign.Blessings.Owned, Is.Empty);
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(before));
            _campaign.OpenBlessingReward();
            yield return null;
            Assert.That(_campaign.Blessings.PendingOffer, Is.SameAs(offer));
            _campaign.StartSeededRun(42);
            _campaign.StartSeededRun(43);
            yield return null;
            Assert.That(_hud.Binding.Service, Is.SameAs(_campaign.Blessings));
            Assert.That(_hud.Binding.Confirm(oldService, offer, offer.Candidates[0].Id), Is.False);
            Assert.That(_campaign.Blessings.Owned, Is.Empty);
            _hud.enabled = false;
            oldService.OpenOffer("old-service-after-disable", 3);
            _hud.enabled = true;
            yield return null;
            Assert.That(_hud.Binding.Offer, Is.SameAs(_campaign.Blessings.PendingOffer));
            Assert.That(_hud.BlessingView.IsVisible, Is.True);
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator ClosingSettingsPreservesRewardPauseAndDisableRestoresFallback()
        {
            _hud.OpenSettings();
            yield return null;
            Assert.That(_campaign.PresentationMenuOpen, Is.True);
            _hud.Root.Q<Button>("modalCancel").onClick.Invoke();
            yield return null;
            Assert.That(_campaign.PresentationMenuOpen, Is.False);
            Assert.That(_campaign.BlessingChoiceOpen, Is.True);
            Assert.That(Time.timeScale, Is.Zero);
            _hud.enabled = false;
            Assert.That(_campaign.PlayerInput.PointerBlocked, Is.False);
            _hud.enabled = true;
            yield return null;
            Assert.That(_hud.Ready, Is.True);
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator NumericKeyBrowsesWithoutConfirmingAndAcceptanceBlocksGameplayInput()
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Digit2, Key.J, Key.Space));
            yield return null;
            yield return null;
            Assert.That(_campaign.Blessings.Owned, Is.Empty);
            Assert.That(_hud.SelectedBlessing, Is.EqualTo(1));
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            yield return null;
            _hud.BlessingView.AcceptButton.onClick.Invoke();
            Assert.That(_campaign.PlayerInput.AttackPressed, Is.False);
            Assert.That(_campaign.PlayerInput.DashPressed, Is.False);
            Assert.That(_campaign.Blessings.Owned.Count, Is.EqualTo(1));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator ZeroSanStillAllowsThePricedRewardAndChargesOnlyToZero()
        {
            var offer = _campaign.Blessings.PendingOffer;
            _campaign.PlayerSan.Initialize(100, 0);
            _hud.SelectBlessing(0);
            yield return null;
            Assert.That(_hud.BlessingView.AcceptButton.interactable, Is.True);
            _hud.BlessingView.AcceptButton.onClick.Invoke();
            Assert.That(_campaign.PlayerSan.Current, Is.Zero);
            Assert.That(_campaign.Blessings.Owned.Count, Is.EqualTo(1));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator HeldEscapeDoesNotOpenSettingsAfterCancellingReward()
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Escape));
            yield return null;
            yield return null;
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            yield return new WaitForSecondsRealtime(.18f);
            Assert.That(_campaign.PresentationMenuOpen, Is.False);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator MouseRaycastsBrowseThenAcceptThroughTheInputModule()
        {
            _mouse = InputSystem.AddDevice<Mouse>();
            var view = _hud.BlessingView;
            var before = _campaign.PlayerSan.Current;
            var offer = _campaign.Blessings.PendingOffer;
            var target = (RectTransform)view.CardButtons[1].transform;
            var point = (Vector2)target.TransformPoint(target.rect.center);
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = point });
            yield return null;
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = point }.WithButton(MouseButton.Left));
            yield return null;
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = point });
            yield return null;
            Assert.That(_hud.SelectedBlessing, Is.EqualTo(1));
            Assert.That(_campaign.Blessings.Owned, Is.Empty);
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(before));
            target = (RectTransform)view.AcceptButton.transform;
            point = target.TransformPoint(target.rect.center);
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = point });
            yield return null;
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = point }.WithButton(MouseButton.Left));
            yield return null;
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = point });
            yield return null;
            Assert.That(_campaign.Blessings.Owned.Single().Id, Is.EqualTo(offer.Candidates[1].Id));
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(Mathf.Max(0, before - offer.Candidates[1].SelectionSanCost)));
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator GamepadDirectionBrowsesAndSouthButtonConfirmsOnce()
        {
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return null;
            InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(GamepadButton.DpadDown));
            yield return null;
            Assert.That(_hud.SelectedBlessing, Is.EqualTo(1));
            Assert.That(_campaign.Blessings.Owned, Is.Empty);
            InputSystem.QueueStateEvent(_gamepad, new GamepadState());
            yield return null;
            InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(GamepadButton.South));
            yield return null;
            yield return null;
            Assert.That(_campaign.Blessings.Owned.Count, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator ExhaustedPoolCompletesEntranceWithoutInvisibleModal()
        {
            var service = _campaign.Blessings;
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
            Assert.That(_hud.BlessingView.IsVisible, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator EntranceIgnoresEarlyAcceptanceAndRestartCancelsSuccessFeedback()
        {
            _campaign.StartSeededRun(44);
            yield return null;
            var view = _hud.BlessingView;
            var before = _campaign.PlayerSan.Current;
            _hud.AcceptBlessing();
            Assert.That(_campaign.Blessings.Owned, Is.Empty);
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(before));
            yield return new WaitForSecondsRealtime(DivineBlessingCanvasView.EntranceDuration + .05f);
            _hud.AcceptBlessing();
            Assert.That(view.FeedbackPlaying, Is.True);
            _campaign.StartSeededRun(45);
            yield return new WaitForSecondsRealtime(DivineBlessingCanvasView.AcceptanceDuration + .05f);
            Assert.That(_campaign.Blessings.Owned, Is.Empty);
            Assert.That(_campaign.BlessingChoiceOpen, Is.True);
            Assert.That(view.IsVisible, Is.True);
            Assert.That(view.FeedbackPlaying, Is.False);
            Assert.That(Time.timeScale, Is.Zero);
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator NavigationWaitsForFeedbackAndRejectsRepeatedConfirmation()
        {
            var offer = _campaign.Blessings.PendingOffer;
            Assert.That(_campaign.Blessings.TryConfirm(offer.RewardId, offer.Candidates[0].Id), Is.True);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            yield return new WaitForSecondsRealtime(.25f);
            var origin = _campaign.CurrentNodeId;
            var destination = _campaign.RoomChoices[0];
            Assert.That(_campaign.TryGetNavigationExit(out var exit), Is.True);
            Assert.That(float.IsNaN(exit.x) || float.IsNaN(exit.y), Is.False);
            _hud.ConfirmRoomNavigation(0); _hud.ConfirmRoomNavigation(0);
            Assert.That(_campaign.CurrentNodeId, Is.EqualTo(origin));
            Assert.That(Time.timeScale, Is.Zero);
            yield return new WaitForSecondsRealtime(.28f);
            Assert.That(_campaign.CurrentNodeId, Is.EqualTo(destination));
            Assert.That(_campaign.RoomChoiceOpen, Is.False);
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator NavigationCompletionCannotTravelAfterRestart()
        {
            var offer = _campaign.Blessings.PendingOffer;
            Assert.That(_campaign.Blessings.TryConfirm(offer.RewardId, offer.Candidates[0].Id), Is.True);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            yield return new WaitForSecondsRealtime(.25f);
            _hud.ConfirmRoomNavigation(0);
            _campaign.StartSeededRun(46);
            var entrance = _campaign.CurrentNodeId;
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(_campaign.CurrentNodeId, Is.EqualTo(entrance));
            Assert.That(_campaign.BlessingChoiceOpen, Is.True);
            Assert.That(_campaign.RoomChoiceOpen, Is.False);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
