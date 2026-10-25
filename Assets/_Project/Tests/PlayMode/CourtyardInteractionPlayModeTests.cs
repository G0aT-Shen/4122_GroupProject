using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Whisper.Levels;
using Whisper.Player;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    public sealed class CourtyardInteractionPlayModeTests
    {
        private DrownedPortCampaign _campaign;
        private GameObject _player;
        private Keyboard _keyboard;
        private Scene _scene;
        private InputSettings.BackgroundBehavior _background;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _editorInput;
#endif
        [UnitySetUp]
        public IEnumerator Setup()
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
            _player = GameObject.Find("Player");
        }
        [UnityTearDown]
        public IEnumerator Teardown()
        {
            Time.timeScale = 1;
            if (_scene.IsValid() && _scene.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("Courtyard Test Cleanup"));
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            InputSystem.settings.backgroundBehavior = _background;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
#endif
        }
        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
            yield return null; yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null; yield return null;
        }
        private void AtPixel(float x, float y)
        {
            _player.transform.position = new Vector2(x - 640, 410 - y) * (.4292683f / 16f);
            _player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
        }
        private IEnumerator AcceptFirstReward()
        {
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
            var offer = _campaign.Blessings.PendingOffer;
            Assert.That(offer, Is.Not.Null);
            var san = _campaign.PlayerSan.Current;
            var owned = _campaign.Blessings.Owned.Count;
            yield return Press(Key.Digit1);
            Assert.That(_campaign.Blessings.PendingOffer, Is.SameAs(offer), "Numeric keys browse without accepting a reward.");
            Assert.That(_campaign.BlessingChoiceOpen, Is.True);
            Assert.That(_campaign.Blessings.Owned.Count, Is.EqualTo(owned));
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(san));
            yield return Press(Key.Enter);
            yield return BlessingFlowTestSupport.FinishAcceptance(_campaign);
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            Assert.That(_campaign.RoomCleared, Is.True);
        }
        [UnityTest]
        public IEnumerator ArrivalIsWalkableAndTheSameWorldGiftOnlyOpensWhenENearbyIsPressed()
        {
            var offer = _campaign.PreparedBlessingReward;
            Assert.That(offer, Is.Not.Null);
            Assert.That(_campaign.BlessingRewardReady, Is.True);
            Assert.That(_campaign.Blessings.PendingOffer, Is.Null);
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.That(_player.GetComponent<PlayerController>().ControlsEnabled, Is.True);
            Assert.That(_campaign.PlayerInput.GameplayActive, Is.True);
            var position = _player.transform.position;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.D));
            yield return new WaitForSeconds(.15f);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            Assert.That(Vector2.Distance(position, _player.transform.position), Is.GreaterThan(.05f),
                "A prepared reward must leave actual movement enabled.");
            _player.transform.position = _campaign.RoomInteractionPosition + Vector3.left * 4f;
            _player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
            yield return Press(Key.E);
            Assert.That(_campaign.Blessings.PendingOffer, Is.Null, "A distant interaction cannot collect the ground reward.");
            _campaign.PlayerSan.Initialize(100, 32);
            _player.transform.position = _campaign.RoomInteractionPosition;
            Physics2D.SyncTransforms();
            yield return Press(Key.E);
            Assert.That(_campaign.Blessings.PendingOffer, Is.SameAs(offer));
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(_campaign.PlayerInput.GameplayActive, Is.False);
            var hud = _campaign.GetComponentInChildren<CampaignHudController>();
            Assert.That(hud.BlessingDialogue, Is.True, "Interacting enters divine dialogue before the candidates.");
            Assert.That(_campaign.Blessings.Owned, Is.Empty, "The opening E press cannot also confirm a card.");
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
            Assert.That(hud.BlessingPhase, Is.EqualTo(BlessingEncounterPhase.Choosing));
            yield return Press(Key.Escape);
            Assert.That(_campaign.Blessings.PendingOffer, Is.Null);
            Assert.That(_campaign.BlessingRewardReady, Is.True);
            Assert.That(_campaign.PreparedBlessingReward, Is.SameAs(offer));
            Assert.That(Time.timeScale, Is.EqualTo(1));
            yield return Press(Key.E);
            Assert.That(_campaign.Blessings.PendingOffer, Is.SameAs(offer));
            Assert.That(hud.BlessingDialogue, Is.False, "An already heard gift resumes its choices without replaying speech.");
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(32));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator CanceledRewardRequiresAltarAndLockedGateCannotTravel()
        {
            _campaign.OpenBlessingReward();
            _campaign.Blessings.CancelPending();
            yield return Press(Key.E);
            Assert.That(_campaign.BlessingChoiceOpen, Is.False, "E in empty space must not claim a distant altar.");
            AtPixel(873, 385);
            yield return Press(Key.E);
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            Assert.That(_campaign.RoomChoices.Count, Is.Zero, "The locked door cannot skip the entrance reward.");
            AtPixel(644, 485);
            yield return Press(Key.E);
            Assert.That(_campaign.BlessingChoiceOpen, Is.True, "The nearby world altar must reopen the canceled offer.");
            yield return AcceptFirstReward();
            Assert.That(_campaign.RoomCleared, Is.True);
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
        }
        [UnityTest]
        public IEnumerator ClearedGateTravelsAndDisposesCourtyardPresentation()
        {
            yield return AcceptFirstReward();
            var node = _campaign.CurrentNodeId;
            AtPixel(873, 385);
            yield return Press(Key.E);
            Assert.That(_campaign.RoomChoices.Count, Is.GreaterThan(0));
            yield return Press(Key.Digit1);
            Assert.That(_campaign.CurrentNodeId, Is.Not.EqualTo(node));
            Assert.That(Object.FindAnyObjectByType<CourtyardPresentation>(), Is.Null,
                "Water, lamps and occluders must leave with the courtyard rather than leaking across rooms.");
            Assert.That(Time.timeScale, Is.EqualTo(1));
        }
    }
}
