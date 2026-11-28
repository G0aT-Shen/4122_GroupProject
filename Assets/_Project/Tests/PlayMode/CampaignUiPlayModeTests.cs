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
using Whisper.Blessings;
using Whisper.Levels;
using Whisper.Core;
using Whisper.Player;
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
        private float _musicBeforeTest;
        private bool _shakeBeforeTest;
        private InputSettings.BackgroundBehavior _background;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _editorInput;
#endif
        [UnitySetUp] public IEnumerator Setup()
        {
            Time.timeScale = 1;
            _musicBeforeTest = PresentationSettings.MusicVolume;
            _shakeBeforeTest = PresentationSettings.ScreenShake;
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
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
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
            PresentationSettings.SetMusicVolume(_musicBeforeTest);
            PresentationSettings.SetScreenShake(_shakeBeforeTest);
            InputSystem.settings.backgroundBehavior = _background;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
#endif
        }
        [UnityTest] public IEnumerator BrowsingDoesNotChargeAndCardClickAcceptsExactlyOnceWithAProtectedAcquisition()
        {
            var offer = _campaign.Blessings.PendingOffer;
            var view = _hud.BlessingView;
            Assert.That(view.CardButtons.Count(button => button.gameObject.activeInHierarchy), Is.EqualTo(offer.Candidates.Count));
            for (var i = 0; i < offer.Candidates.Count; i++)
            {
                var icon = view.CardButtons[i].transform.Find("BlessingIcon").GetComponent<UnityEngine.UI.Image>();
                Assert.That(icon.sprite, Is.SameAs(ContentIconCatalog.Blessing(offer.Candidates[i].Id)));
                Assert.That(icon.enabled && icon.preserveAspect, Is.True);
                Assert.That(icon.color, Is.EqualTo(Color.white), "Authored colors must not inherit the former square tint.");
            }
            var before = _campaign.PlayerSan.Current;
            _hud.SelectBlessing(1);
            yield return null;
            Assert.That(_hud.SelectedBlessing, Is.EqualTo(1));
            Assert.That(_campaign.Blessings.Owned, Is.Empty);
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(before));
            view.CardButtons[1].onClick.Invoke();
            view.CardButtons[1].onClick.Invoke();
            view.AcceptButton.onClick.Invoke();
            Assert.That(_campaign.TryChooseBlessing(0), Is.False);
            Assert.That(_campaign.Blessings.Owned.Single().Id, Is.EqualTo(offer.Candidates[1].Id));
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(Mathf.Max(0, before - offer.Candidates[1].SelectionSanCost)));
            Assert.That(_hud.BlessingTransitionBusy, Is.True);
            Assert.That(_campaign.BlessingPresentationActive, Is.True);
            Assert.That(Time.timeScale, Is.Zero, "The acquisition feedback keeps the world paused after the transaction.");
            Assert.That(_campaign.TryOpenRoomChoice(), Is.False, "The confirming click cannot immediately enter a door.");
            yield return null;
            Assert.That(view.Root.Find("BlessingAcquired/BlessingIcon").GetComponent<UnityEngine.UI.Image>().sprite,
                Is.SameAs(ContentIconCatalog.Blessing(offer.Candidates[1].Id)));
            Assert.That(_campaign.GetComponentInChildren<CampaignInteractionMarkers>().VisibleCount, Is.Zero,
                "World interaction prompts stay hidden throughout the acquisition feedback.");
            yield return BlessingFlowTestSupport.FinishAcceptance(_campaign);
            Assert.That(view.IsVisible, Is.False);
            Assert.That(_campaign.BlessingPresentationActive, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            // Allow the restored gameplay HUD to render after the acquisition coroutine ends.
            yield return null;
            var held = _hud.Root.GetComponentsInChildren<UnityEngine.UI.Image>(true)
                .Where(image => image.name.StartsWith("HeldDeity") && image.enabled && image.sprite == ContentIconCatalog.Deity(offer.God)).ToArray();
            Assert.That(held.Length, Is.EqualTo(1));
            Assert.That(held[0].gameObject.activeInHierarchy, Is.False, "The compact courtyard keeps held deities in the blessing menu.");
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
            yield return null;
            Assert.That(_campaign.Blessings.Owned, Is.Empty);
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(before));
            _campaign.OpenBlessingReward();
            yield return null;
            Assert.That(_campaign.Blessings.PendingOffer, Is.SameAs(offer));
            _campaign.StartSeededRun(42);
            _campaign.StartSeededRun(43);
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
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
            Assert.That(_campaign.BlessingPresentationActive, Is.True);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(_campaign.PlayerInput.AttackPressed, Is.False);
            Assert.That(_campaign.PlayerInput.DashPressed, Is.False);
            Assert.That(_campaign.Blessings.Owned.Count, Is.EqualTo(1));
            yield return BlessingFlowTestSupport.FinishAcceptance(_campaign);
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator ZeroSanInterruptsTheRewardWithoutClaimingItAndReturnsToRest()
        {
            _campaign.PlayerSan.Initialize(100, 0);
            _hud.SelectBlessing(0);
            yield return null;
            yield return null;
            Assert.That(_campaign.SanCollapseActive, Is.True);
            Assert.That(_campaign.CurrentRoom, Is.EqualTo("rest"));
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(20));
            _hud.BlessingView.AcceptButton.onClick.Invoke();
            Assert.That(_campaign.Blessings.Owned, Is.Empty, "Collapse input cannot accept a suspended offer.");
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator CrossGodAcceptanceKeepsItsOpeningAndClosingTheExtraExchangeKeepsTheGift()
        {
            var firstGod = _campaign.Blessings.PendingOffer.God;
            _hud.BlessingView.AcceptButton.onClick.Invoke();
            yield return BlessingFlowTestSupport.FinishAcceptance(_campaign);
            var joiningGod = System.Enum.GetValues(typeof(BlessingGod)).Cast<BlessingGod>().First(god => god != firstGod);
            var joining = _campaign.Blessings.OpenOffer("cross-god-ui", 20261022, joiningGod);
            yield return null;
            Assert.That(_hud.BlessingPhase, Is.EqualTo(BlessingEncounterPhase.Dialogue), "The normal first/second encounter still comes before card selection.");
            var opening = _hud.CurrentGodConversation;
            Assert.That(Whisper.Narrative.NarrativeCatalog.LoadDefault().GodConversations.Any(value => value.Id == opening.Id), Is.True);
            Assert.That(_campaign.Blessings.AcquisitionInteractions, Is.Empty, "Talking and browsing do not accept the second god.");
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
            var narrative = EncounterProgress();
            var completedStory = narrative.State.CompletedGodConversations.ToArray();
            _hud.BlessingView.AcceptButton.onClick.Invoke();
            Assert.That(_campaign.Blessings.IsClaimed(joining.RewardId), Is.True);
            Assert.That(_campaign.Blessings.AcquisitionInteractions.Count, Is.EqualTo(1));
            yield return WaitForAcquisitionDialogue();
            var expected = Whisper.Narrative.NarrativeCatalog.LoadDefault()
                .FindBlessingAcquisitionConversation(_campaign.Blessings.LastAcquisitionContext);
            Assert.That(_hud.CurrentGodConversation.Id, Is.EqualTo(expected.Dialogue.Id));
            Assert.That(_campaign.BlessingPresentationActive, Is.True);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(_hud.BlessingView.DialogueCancelButton.GetComponentInChildren<TMP_Text>().text, Does.Contain("收起"));
            _hud.BlessingView.DialogueCancelButton.onClick.Invoke();
            yield return null;
            Assert.That(_hud.BlessingView.IsVisible, Is.False);
            Assert.That(_campaign.Blessings.Owned.Count, Is.EqualTo(2));
            Assert.That(_campaign.Blessings.AcquisitionInteractions.Count, Is.EqualTo(1));
            CollectionAssert.AreEqual(completedStory, narrative.State.CompletedGodConversations,
                "Run-specific acquisition exchanges must not advance the permanent story sequence.");
            _hud.AcceptBlessing();
            yield return null;
            Assert.That(_campaign.Blessings.AcquisitionInteractions.Count, Is.EqualTo(1));
            Assert.That(_hud.BlessingView.IsVisible, Is.False, "A queued accept cannot reopen a claimed interaction.");
            Assert.That(_campaign.BlessingPresentationActive, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator ThirdGodExchangeUsesBothHeldGodsAndNewRunDiscardsItsReceiptAndPresentation()
        {
            var firstGod = _campaign.Blessings.PendingOffer.God;
            Assert.That(_campaign.TryChooseBlessing(0), Is.True);
            yield return null;
            var remaining = System.Enum.GetValues(typeof(BlessingGod)).Cast<BlessingGod>().Where(god => god != firstGod).ToArray();
            var second = _campaign.Blessings.OpenOffer("third-god-setup", 110, remaining[0]);
            Assert.That(_campaign.Blessings.TryConfirm(second.RewardId, second.Candidates[0].Id), Is.True);
            yield return null;
            _campaign.Blessings.OpenOffer("third-god-ui", 111, remaining[1]);
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
            var narrative = EncounterProgress();
            var completedStory = narrative.State.CompletedGodConversations.ToArray();
            var incomingNameKnown = narrative.IsGodKnown(remaining[1]);
            _hud.BlessingView.AcceptButton.onClick.Invoke();
            Assert.That(_campaign.Blessings.AcquisitionInteractions.Count, Is.EqualTo(2));
            CollectionAssert.AreEquivalent(new[] { firstGod, remaining[0] }, _campaign.Blessings.LastAcquisitionContext.PreviouslyHeldGods);
            yield return WaitForAcquisitionDialogue();
            var expected = Whisper.Narrative.NarrativeCatalog.LoadDefault()
                .FindBlessingAcquisitionConversation(_campaign.Blessings.LastAcquisitionContext);
            Assert.That(expected.RequiresHeldGods.Count, Is.EqualTo(2));
            Assert.That(_hud.CurrentGodConversation.Id, Is.EqualTo(expected.Dialogue.Id));
            yield return BlessingFlowTestSupport.FinishAcceptance(_campaign);
            CollectionAssert.AreEqual(completedStory, narrative.State.CompletedGodConversations);
            Assert.That(narrative.IsGodKnown(remaining[1]), Is.EqualTo(incomingNameKnown), "Extra exchanges do not reveal a name early.");
            Assert.That(_campaign.Blessings.Owned.Count, Is.EqualTo(3));
            _campaign.StartSeededRun(81222);
            yield return null;
            Assert.That(_campaign.Blessings.AcquisitionInteractions, Is.Empty);
            Assert.That(_campaign.Blessings.LastAcquisitionContext, Is.Null);
            Assert.That(_hud.AcquisitionDialogue, Is.False);
            Assert.That(_campaign.BlessingPresentationActive, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator CrossGodDialogueUsesAnAliasUntilTheHeldGodIsKnown()
        {
            _campaign.Blessings.CancelPending();
            var night = _campaign.Blessings.OpenOffer("spoiler-held", 21, BlessingGod.MutedNight);
            Assert.That(_campaign.Blessings.TryConfirm(night.RewardId, night.Candidates[0].Id), Is.True);
            _campaign.Blessings.OpenOffer("spoiler-joining", 22, BlessingGod.KindledSun);
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
            var narrative = EncounterProgress();
            Assert.That(narrative.IsGodKnown(BlessingGod.MutedNight), Is.False);
            _hud.BlessingView.AcceptButton.onClick.Invoke();
            yield return WaitForAcquisitionDialogue();
            _hud.BlessingView.AdvanceButton.onClick.Invoke();
            yield return null;
            var text = _hud.BlessingView.GetComponentsInChildren<TMP_Text>()
                .Single(label => label.name == "Introduction");
            var previous = GameLocalization.Language;
            try
            {
                PresentationSettings.SetLanguage(GameLanguage.SimplifiedChinese);
                yield return null;
                Assert.That(text.text, Does.Contain("留下寒意的那位").And.Not.Contain("缄夜"));
                PresentationSettings.SetLanguage(GameLanguage.English);
                yield return null;
                Assert.That(text.text, Does.Contain("the one who left the cold").And.Not.Contain("Muted Night"));
                Assert.That(narrative.RevealGod(BlessingGod.MutedNight), Is.True);
                yield return null;
                Assert.That(GameLocalization.Translate(text.text), Does.Contain("Muted Night"));
            }
            finally { PresentationSettings.SetLanguage(previous); }
        }

        [UnityTest] public IEnumerator SelectionCostReachingZeroSanDiscardsAcquisitionDialogueWithoutBlockingRestTransfer()
        {
            var firstGod = _campaign.Blessings.PendingOffer.God;
            Assert.That(_campaign.TryChooseBlessing(0), Is.True);
            yield return null;
            var joiningGod = System.Enum.GetValues(typeof(BlessingGod)).Cast<BlessingGod>().First(god => god != firstGod);
            var paidIndex = -1;
            for (var seed = 0; seed < 100; seed++)
            {
                var offer = _campaign.Blessings.OpenOffer("zero-san-acquisition-" + seed, seed, joiningGod);
                paidIndex = offer.Candidates.ToList().FindIndex(card => card.SelectionSanCost > 0);
                if (paidIndex >= 0) break;
                _campaign.Blessings.CancelPending();
            }
            Assert.That(paidIndex, Is.GreaterThanOrEqualTo(0));
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
            _campaign.PlayerSan.Initialize(100, 5);
            yield return null;
            _hud.CommitBlessingCard(paidIndex);
            Assert.That(_campaign.Blessings.Owned.Count, Is.EqualTo(2), "The existing clamped-cost transaction still succeeds.");
            Assert.That(_campaign.Blessings.AcquisitionInteractions.Count, Is.EqualTo(1));
            Assert.That(_campaign.SanCollapseActive, Is.True);
            Assert.That(_hud.BlessingPhase, Is.EqualTo(BlessingEncounterPhase.Hidden));
            Assert.That(_campaign.BlessingPresentationActive, Is.False);
            yield return null;
            yield return null;
            Assert.That(_campaign.CurrentRoom, Is.EqualTo("rest"));
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(20));
            Assert.That(_hud.AcquisitionDialogue, Is.False);
            Assert.That(_hud.BlessingView.IsVisible, Is.False);
            _campaign.StartSeededRun(81223);
            yield return null;
            Assert.That(_campaign.Blessings.AcquisitionInteractions, Is.Empty);
            Assert.That(_hud.AcquisitionDialogue, Is.False);
            Assert.That(_campaign.BlessingPresentationActive, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        private Whisper.Narrative.NarrativeProgressService EncounterProgress() => _campaign.Narrative?.CurrentGodProgress ??
            (Whisper.Narrative.NarrativeProgressService)typeof(CampaignHudController)
                .GetField("_localGodProgress", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .GetValue(_hud);

        private IEnumerator WaitForAcquisitionDialogue()
        {
            var deadline = Time.realtimeSinceStartup + 3f;
            while ((!_hud.AcquisitionDialogue || !_hud.BlessingView.AdvanceButton.interactable) && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(_hud.AcquisitionDialogue, Is.True);
            Assert.That(_hud.BlessingView.AdvanceButton.interactable, Is.True);
        }

        [UnityTest] public IEnumerator HeldEscapeDoesNotOpenSettingsAfterCancellingReward()
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Escape));
            yield return null;
            yield return null;
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            Assert.That(_campaign.PresentationMenuOpen, Is.False);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator MouseHoverBrowsesAndOneClickAcceptsThroughTheInputModule()
        {
            _mouse = InputSystem.AddDevice<Mouse>();
            var view = _hud.BlessingView;
            var before = _campaign.PlayerSan.Current;
            var offer = _campaign.Blessings.PendingOffer;
            Canvas.ForceUpdateCanvases();
            var target = (RectTransform)view.CardButtons[1].transform;
            var point = (Vector2)target.TransformPoint(target.rect.center);
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = point });
            yield return null;
            yield return null;
            Assert.That(_hud.SelectedBlessing, Is.EqualTo(1), "Hover moves the focus without claiming the card.");
            Assert.That(_campaign.Blessings.Owned, Is.Empty);
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(before));
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = point }.WithButton(MouseButton.Left));
            yield return null;
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = point });
            yield return null;
            Assert.That(_campaign.Blessings.Owned.Single().Id, Is.EqualTo(offer.Candidates[1].Id));
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(Mathf.Max(0, before - offer.Candidates[1].SelectionSanCost)));
            Assert.That(_campaign.PlayerInput.AttackPressed, Is.False);
            Assert.That(_campaign.PlayerInput.DashPressed, Is.False);
            yield return BlessingFlowTestSupport.FinishAcceptance(_campaign);
            Assert.That(Time.timeScale, Is.EqualTo(1));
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
        [UnityTest] public IEnumerator ASecondGiftFromTheSameGodStillBeginsWithDialogue()
        {
            var first = _campaign.Blessings.PendingOffer;
            Assert.That(_campaign.TryChooseBlessing(0), Is.True);
            yield return BlessingFlowTestSupport.FinishAcceptance(_campaign);
            var next = _campaign.Blessings.OpenOffer("second-gift-same-god", 20261021, first.God);
            yield return null;
            yield return null;
            Assert.That(next.God, Is.EqualTo(first.God));
            Assert.That(_hud.Binding.Offer, Is.SameAs(next));
            Assert.That(_hud.BlessingDialogue, Is.True, "Recognising a god does not skip the next encounter's speech.");
            Assert.That(_hud.BlessingPhase, Is.EqualTo(BlessingEncounterPhase.Dialogue));
            Assert.That(_hud.CurrentGodConversation, Is.Not.Null);
            Assert.That(_hud.CurrentGodConversation.Lines.Any(line => line.IsPlayer), Is.True,
                "The protagonist must respond within the divine exchange.");
            Assert.That(_campaign.Blessings.Owned.Count, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator DialogueWaitsForConfirmationAndHeldEnterCannotSkipTheProtagonistReply()
        {
            var god = _campaign.Blessings.PendingOffer.God;
            _campaign.Blessings.CancelPending();
            yield return null;
            _campaign.Blessings.OpenOffer("manual-divine-exchange", 20261021, god);
            yield return null;
            yield return new WaitForSecondsRealtime(DivineBlessingCanvasView.ChoiceTransitionDuration + .05f);
            var conversation = _hud.CurrentGodConversation;
            Assert.That(conversation.Lines.Count, Is.GreaterThan(1));
            Assert.That(_hud.CurrentGodDialogueIndex, Is.Zero);
            var firstText = _hud.CurrentGodDialogueLine.Text;
            yield return new WaitForSecondsRealtime(.4f);
            Assert.That(_hud.CurrentGodDialogueIndex, Is.Zero, "Dialogue must remain readable until the player confirms.");
            Assert.That(_hud.CurrentGodDialogueLine.Text, Is.EqualTo(firstText));

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Enter));
            yield return null;
            yield return null;
            yield return new WaitForSecondsRealtime(.4f);
            Assert.That(_hud.BlessingDialogue, Is.True);
            Assert.That(_hud.CurrentGodDialogueIndex, Is.EqualTo(1), "A held confirm advances only one conversational line.");
            Assert.That(_hud.CurrentGodDialogueLine.Text, Is.EqualTo(conversation.Lines[1].Text));
            Assert.That(_campaign.Blessings.Owned, Is.Empty);
            Assert.That(_hud.BlessingView.CardButtons.Any(button => button.gameObject.activeInHierarchy), Is.False);
            Assert.That(Time.timeScale, Is.Zero);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator EveryGodNameplateOmitsTheFormerDecorativeQuote()
        {
            foreach (BlessingGod god in System.Enum.GetValues(typeof(BlessingGod)))
            {
                _campaign.Blessings.CancelPending();
                yield return null;
                var offer = _campaign.Blessings.OpenOffer("nameplate-without-quote-" + god, 20261021, god);
                Assert.That(offer.God, Is.EqualTo(god));
                yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
                Assert.That(_hud.BlessingView.Root.GetComponentsInChildren<TMP_Text>(true)
                    .Any(text => text.name == "DeityQuote" && text.gameObject.activeInHierarchy && !string.IsNullOrEmpty(text.text)),
                    Is.False, "The nameplate must not expose a later conversation as a decorative quote for " + god + ".");
            }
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

        [UnityTest] public IEnumerator GamepadSettingsAdjustsValuesNavigatesAndReturnsWithoutDoubleSubmit()
        {
            _gamepad = InputSystem.AddDevice<Gamepad>();
            var musicBefore = PresentationSettings.MusicVolume;
            var shakeBefore = PresentationSettings.ScreenShake;
            _hud.OpenSettings();
            yield return null; yield return null;
            Assert.That(_hud.FocusedControlName, Is.EqualTo("masterVolume"));
            yield return TapPad(GamepadButton.DpadDown);
            Assert.That(_hud.FocusedControlName, Is.EqualTo("musicVolume"));
            yield return TapPad(musicBefore >= .05f ? GamepadButton.DpadLeft : GamepadButton.DpadRight);
            Assert.That(PresentationSettings.MusicVolume, Is.EqualTo(musicBefore + (musicBefore >= .05f ? -.05f : .05f)).Within(.001f));
            for (var i = 0; i < 4; i++) yield return TapPad(GamepadButton.DpadDown);
            Assert.That(_hud.FocusedControlName, Is.EqualTo("screenShake"));
            InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(GamepadButton.South));
            yield return null; yield return null; yield return null;
            Assert.That(PresentationSettings.ScreenShake, Is.EqualTo(!shakeBefore), "Holding confirm must toggle only once, including the native UI module.");
            InputSystem.QueueStateEvent(_gamepad, new GamepadState());
            yield return null;
            yield return TapPad(GamepadButton.East);
            Assert.That(_campaign.PresentationMenuOpen, Is.False);
            Assert.That(_campaign.BlessingChoiceOpen, Is.True, "Closing settings must return to the pending reward.");
            Assert.That(Time.timeScale, Is.Zero);
            PresentationSettings.SetMusicVolume(musicBefore);
            PresentationSettings.SetScreenShake(shakeBefore);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator GamepadSelectsRoomAndRestartsAfterDeathWithoutKeyboard()
        {
            _gamepad = InputSystem.AddDevice<Gamepad>();
            Assert.That(_campaign.TryChooseBlessing(0), Is.True);
            yield return null;
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            var destination = _campaign.RoomChoices[0];
            yield return null; yield return null;
            yield return TapPad(GamepadButton.South);
            Assert.That(_campaign.CurrentNodeId, Is.EqualTo(destination));
            Assert.That(_campaign.RoomChoiceOpen, Is.False);
            Assert.That(_campaign.PlayerInput.DashPressed, Is.False, "Room confirmation cannot become a dash.");
            _campaign.PlayerHealth.ApplyDamage(9999);
            yield return null; yield return null;
            Assert.That(_campaign.PlayerHealth.IsDead, Is.True);
            yield return TapPad(GamepadButton.South);
            Assert.That(_campaign.PlayerHealth.IsDead, Is.False);
            Assert.That(_campaign.CurrentRoom, Is.EqualTo("entrance"));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator HudReflectsActualDashChargeSkillAndProstheticCooldowns()
        {
            Assert.That(_campaign.TryChooseBlessing(0), Is.True);
            var rest = _campaign.Graph.Nodes.First(node => node.Kind == RoomKind.Rest);
            typeof(DrownedPortCampaign).GetMethod("EnterRoom", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(_campaign, new object[] { rest.Id });
            yield return null;
            var controller = _campaign.PlayerObject.GetComponent<PlayerController>();
            var attack = _campaign.PlayerObject.GetComponent<PlayerAttack>();
            Assert.That(controller.TryDash(Vector2.right), Is.True);
            yield return null;
            Assert.That(_hud.Root.Q<TMP_Text>("dashState").text, Does.Contain("1 / 2").And.Contain("回充"));
            yield return new WaitForSeconds(.25f);
            Assert.That(controller.TryDash(Vector2.left), Is.True);
            yield return null;
            Assert.That(_hud.Root.Q<TMP_Text>("dashState").text, Does.Contain("0 / 2"));
            controller.ResetForRun();
            Assert.That(attack.BeginSkillCharge(), Is.True);
            yield return null;
            Assert.That(_hud.Root.Q<TMP_Text>("skillState").text, Does.Contain("蓄力").And.Contain("%"));
            Assert.That(attack.ReleaseSkillCharge(), Is.True);
            yield return null;
            Assert.That(_hud.Root.Q<TMP_Text>("skillState").text, Does.Contain("冷却"));
            attack.CancelAttack();
            _campaign.Prosthetics.Bind(2, 0, 0);
            Assert.That(attack.TryProstheticSkill(), Is.True);
            yield return null;
            var rend = _hud.Root.Q<TMP_Text>("prostheticState");
            Assert.That(rend.gameObject.activeInHierarchy, Is.True);
            Assert.That(rend.text, Does.Contain("撕裂").And.Contain("冷却"));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator BossHudTracksHealthAndLatchedTrueFormAfterHealing()
        {
            _campaign.DebugPrepareBossBoundary(100);
            Assert.That(_campaign.TryTravelTo(RoomGraph.BossId), Is.True);
            _campaign.PlayerHealth.GrantInvulnerability(20);
            yield return null;
            var bossHealth = _campaign.ActiveBoss.GetComponent<Health>();
            Assert.That(_hud.Root.Q<RectTransform>("bossProgress").gameObject.activeInHierarchy, Is.True);
            Assert.That(_hud.Root.Q<TMP_Text>("bossName").text, Is.EqualTo("潮蚀主教"));
            Assert.That(_hud.Root.Q<RectTransform>("CombatActions").gameObject.activeInHierarchy, Is.False);
            Assert.That(_hud.Root.Q<RectTransform>("openSettings").gameObject.activeInHierarchy, Is.False);
            var rail = _hud.Root.Q<RectTransform>("bossHealthBar");
            var fill = (RectTransform)rail.Find("Fill");
            var chip = (RectTransform)rail.Find("DamageTrail");
            Assert.That(fill.anchorMax.x, Is.EqualTo(1));
            bossHealth.ApplyDamage(72);
            yield return null;
            Assert.That(fill.anchorMax.x, Is.EqualTo(.9f).Within(.001f));
            if (!CombatEffects.ReducedMotion)
                Assert.That(chip.anchorMax.x, Is.GreaterThan(fill.anchorMax.x));
            yield return new WaitForSeconds(.6f);
            Assert.That(chip.anchorMax.x, Is.EqualTo(fill.anchorMax.x).Within(.001f));
            bossHealth.ApplyDamage(418);
            yield return null;
            Assert.That(_campaign.ActiveBoss.Phase, Is.EqualTo(3));
            Assert.That(_hud.Root.Q<TMP_Text>("bossName").text, Is.EqualTo("潮蚀主教·真身"));
            Assert.That(fill.anchorMax.x, Is.EqualTo(2f / 3f).Within(.001f));
            Assert.That(chip.anchorMax.x, Is.EqualTo(fill.anchorMax.x).Within(.001f));
            yield return BishopPhaseTestSupport.SkipAll(_campaign);
            bossHealth.ApplyDamage(9999);
            yield return null;
            Assert.That(_hud.Root.Q<RectTransform>("bossProgress").gameObject.activeInHierarchy, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator GlobalCommandsSurviveMapChangesAndDisableWithTheComponent()
        {
            _gamepad = InputSystem.AddDevice<Gamepad>();
            var input = _campaign.PlayerInput;
            try
            {
                input.SwitchToGameplay();
                // These edge queries require a player update; Editor updates intentionally ignore InputActions.
                // Process each state synchronously so campaign UI consumers cannot change maps between assertions.
                InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(GamepadButton.Start));
                InputSystem.Update();
                Assert.That(input.PausePressed, Is.True, "Start remains available during gameplay.");
                input.SwitchToUi();
                InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(GamepadButton.Select));
                InputSystem.Update();
                Assert.That(input.ArchivesPressed, Is.True, "Select remains available while UI owns the active map.");
                Assert.That(input.AttackPressed, Is.False);
                Assert.That(input.Move, Is.EqualTo(Vector2.zero));
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.E, Key.Z, Key.X, Key.I, Key.R));
                InputSystem.Update();
                Assert.That(input.InteractPressed, Is.True, "E interaction");
                Assert.That(input.MistPressed, Is.True, "Z mist command");
                Assert.That(input.SacrificePressed, Is.True, "X sacrifice command");
                Assert.That(input.OwnedPressed, Is.True, "I owned-blessings command");
                Assert.That(input.RestartPressed, Is.True, "R restart command");
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
                InputSystem.QueueStateEvent(_gamepad, new GamepadState());
                InputSystem.Update();
                input.SwitchToGameplay();
                InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(GamepadButton.West).WithButton(GamepadButton.DpadLeft));
                InputSystem.Update();
                Assert.That(input.InteractPressed, Is.True, "West interaction after returning to gameplay");
                Assert.That(input.MistPressed, Is.True, "D-pad left mist command after returning to gameplay");
                input.SuppressGameplayThisFrame();
                Assert.That(input.AttackPressed, Is.False, "A UI interaction consumes the overlapping West attack.");
                input.enabled = false;
                Assert.That(input.GameplayActive || input.UiActive, Is.False);
                Assert.That(input.InteractPressed || input.PausePressed || input.MistPressed, Is.False,
                    "A disabled component cannot expose a previously pressed global command.");
            }
            finally
            {
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
                InputSystem.QueueStateEvent(_gamepad, new GamepadState());
                InputSystem.Update();
                input.enabled = true;
            }
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        private IEnumerator TapPad(GamepadButton button)
        {
            InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(button));
            yield return null;
            InputSystem.QueueStateEvent(_gamepad, new GamepadState());
            yield return null; yield return null;
        }
    }
}
