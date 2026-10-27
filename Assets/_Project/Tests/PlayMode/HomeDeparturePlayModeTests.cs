using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Whisper.Levels;
using Whisper.Narrative;
using Whisper.Player;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    /// <summary>The production scene and disposable profile exercise the complete ferry transition.</summary>
    public sealed class HomeDeparturePlayModeTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity";
        private DrownedPortCampaign _campaign;
        private CampaignNarrativeBridge _bridge;
        private Scene _scene;
        private string _profileDirectory, _profilePath, _previousPath;
        private bool _previousEnabled;
        private int _runStarts;
        private Rigidbody2D Body => _campaign.PlayerObject.GetComponent<Rigidbody2D>();
        private PlayerController Controller => _campaign.PlayerObject.GetComponent<PlayerController>();
        private HomeDepartureSequence Departure => _bridge.Departure;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            _previousEnabled = NarrativeRuntimeOptions.Enabled;
            _previousPath = NarrativeRuntimeOptions.ProfilePathOverride;
            _profileDirectory = Path.Combine(Path.GetTempPath(), "WhisperHomeDepartureTests", Guid.NewGuid().ToString("N"));
            _profilePath = Path.Combine(_profileDirectory, "progress.json");
            NarrativeRuntimeOptions.Enabled = true;
            NarrativeRuntimeOptions.ProfilePathOverride = _profilePath;
            Time.timeScale = 1;
            var load = SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return Until(() => load.isDone, 30, "Playable scene loading");
            _scene = SceneManager.GetActiveScene();
            yield return Until(() =>
            {
                _campaign = UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>();
                return _campaign != null && _campaign.Narrative?.Departure != null;
            }, 8, "Narrative and ferry installation");
            _bridge = _campaign.Narrative;
            _runStarts = 0;
            _campaign.RunStarted += CountRun;
            Assert.That(_bridge.InHome, Is.True);
            Assert.That(Departure.Phase, Is.EqualTo(HomeDepartureSequence.DeparturePhase.Idle));
            Assert.That(_bridge.Progress.State.ActiveRunId, Is.Empty);
        }

        private void CountRun() => _runStarts++;

        [UnityTest]
        public IEnumerator PierApproachRendersTheWholeHeroAheadOfTheOpaqueQuay()
        {
            var home=_bridge.Home;
            var player=_campaign.PlayerObject;
            Controller.enabled=false;
            var point=home.ToWorld(new Vector2(1198.22f,672.88f));
            player.transform.position=point; Body.position=point; Body.linearVelocity=Vector2.zero;
            Physics2D.SyncTransforms();
            yield return null; yield return null;
            Assert.That(Vector2.Distance(Body.position,point), Is.LessThan(.02f), "Keep the actual screenshot's pier position.");
            var hero=player.GetComponentInChildren<CA01CharacterVisual>().GetComponent<SpriteRenderer>();
            var strips=home.transform.Find("quay_east").GetComponentsInChildren<SpriteRenderer>();
            Assert.That(strips.Length,Is.GreaterThan(1));
            foreach(var strip in strips)
            {
                Assert.That(strip.color.a,Is.EqualTo(1));
                Assert.That(strip.sortingOrder,Is.LessThan(player.GetComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder));
            }
            var camera=_campaign.RoomCamera;
            var oldPosition=camera.transform.position; var oldSize=camera.orthographicSize;
            var target=camera.targetTexture; var active=RenderTexture.active;
            var texture=new RenderTexture(640,480,24);
            Texture2D final=null,hidden=null,reference=null,empty=null;
            try
            {
                camera.transform.position=new Vector3(point.x,point.y+.7f,oldPosition.z);
                camera.orthographicSize=2.7f; camera.targetTexture=texture;
                final=ReadCamera(camera,texture);
                hero.enabled=false; hidden=ReadCamera(camera,texture);
                foreach(var strip in strips) strip.enabled=false;
                hero.enabled=true; reference=ReadCamera(camera,texture);
                hero.enabled=false; empty=ReadCamera(camera,texture);
                var rendered=final.GetPixels32(); var background=hidden.GetPixels32();
                var referenceHero=reference.GetPixels32(); var referenceBackground=empty.GetPixels32();
                int possible=0,visible=0;
                for(var i=0;i<rendered.Length;i++)
                {
                    if(!Different(referenceHero[i],referenceBackground[i])) continue;
                    possible++;
                    if(Different(rendered[i],background[i])) visible++;
                }
                Assert.That(possible,Is.GreaterThan(150),"The real imported hero must contribute visible camera pixels.");
                Assert.That(visible,Is.GreaterThanOrEqualTo(possible*.95f),"The quay must not erase the legs of a hero standing in front.");
                TestContext.WriteLine("Hero pixels visible with quay: "+visible+" / without quay: "+possible);
                var output=Path.GetFullPath("Logs/HomeQuayDepth"); Directory.CreateDirectory(output);
                File.WriteAllBytes(output+"/pier-front.png",final.EncodeToPNG());
                File.WriteAllBytes(output+"/pier-without-quay-reference.png",reference.EncodeToPNG());
            }
            finally
            {
                hero.enabled=true;
                foreach(var strip in strips) strip.enabled=true;
                camera.targetTexture=target; camera.transform.position=oldPosition; camera.orthographicSize=oldSize;
                RenderTexture.active=active;
                foreach(var image in new[]{final,hidden,reference,empty}) if(image!=null) UnityEngine.Object.Destroy(image);
                UnityEngine.Object.Destroy(texture); Controller.enabled=true;
            }
        }

        private static Texture2D ReadCamera(Camera camera,RenderTexture target)
        {
            camera.Render(); RenderTexture.active=target;
            var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,target.width,target.height),0,0); image.Apply(); return image;
        }
        private static bool Different(Color32 a,Color32 b) =>
            Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g)+Mathf.Abs(a.b-b.b)>8;

        [UnityTest]
        public IEnumerator OrdinaryDeparturesUseTheirPreviewAndExplicitSeedsRemainReproducible()
        {
            var firstPreview = _campaign.NextDepartureSeed;
            Assert.That(_campaign.NextDepartureSeed, Is.EqualTo(firstPreview));
            Assert.That(_campaign.StartNextDeparture(), Is.True);
            Assert.That(_campaign.Graph.Seed, Is.EqualTo(firstPreview));
            _bridge.ReturnHome();
            var nextPreview = _campaign.NextDepartureSeed;
            Assert.That(nextPreview, Is.Not.EqualTo(firstPreview));
            Assert.That(_campaign.StartNextDeparture(), Is.True);
            Assert.That(_campaign.Graph.Seed, Is.EqualTo(nextPreview));
            var reserved = _campaign.NextDepartureSeed;
            _campaign.StartSeededRun(-732);
            var firstCards = _campaign.PreparedBlessingReward.Candidates.Select(card => card.Id).ToArray();
            var firstRoute = _campaign.Graph.Nodes.Select(node => node.Kind).ToArray();
            _campaign.StartSeededRun(-732);
            Assert.That(_campaign.Graph.Nodes.Select(node => node.Kind), Is.EqualTo(firstRoute));
            Assert.That(_campaign.PreparedBlessingReward.Candidates.Select(card => card.Id), Is.EqualTo(firstCards));
            Assert.That(_campaign.NextDepartureSeed, Is.EqualTo(reserved), "Explicit replay must not consume the ordinary departure preview.");
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Teardown()
        {
            try
            {
                Time.timeScale = 1;
                if (_campaign != null) _campaign.RunStarted -= CountRun;
                if (_scene.IsValid() && _scene.isLoaded)
                {
                    SceneManager.SetActiveScene(SceneManager.CreateScene("Ferry test cleanup"));
                    var unload = SceneManager.UnloadSceneAsync(_scene);
                    if (unload != null) yield return Until(() => unload.isDone, 20, "Ferry scene cleanup");
                }
            }
            finally
            {
                NarrativeRuntimeOptions.Enabled = _previousEnabled;
                NarrativeRuntimeOptions.ProfilePathOverride = _previousPath;
                if (!string.IsNullOrEmpty(_profileDirectory) && Directory.Exists(_profileDirectory)) Directory.Delete(_profileDirectory, true);
                Time.timeScale = 1;
            }
        }

        [UnityTest]
        public IEnumerator BoardingReachesConversationWithoutBeginningARunAndClosingReturnsToDock()
        {
            var home = _bridge.Home;
            var boat = home.Boat.position;
            var ferryman = home.Ferryman.position;
            yield return BoardThroughStation();
            Assert.That(_bridge.InHome, Is.True);
            Assert.That(_campaign.Graph, Is.Null);
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            Assert.That(_runStarts, Is.Zero);
            Assert.That(_bridge.Progress.State.ActiveRunId, Is.Empty);
            Assert.That(new NarrativeProgressStore(_profilePath).Load().ActiveRunId, Is.Empty);
            Assert.That(Vector2.Distance(_campaign.PlayerObject.transform.position, home.SeatPoint), Is.LessThan(.02f));
            Assert.That(Body.simulated, Is.False);
            Assert.That(Controller.ControlsEnabled, Is.False);
            Assert.That(_campaign.PlayerInput.UiActive, Is.True);

            _bridge.Facilities.Close();
            yield return Until(() => !Departure.Busy, 4, "Disembarking after closing the conversation");
            yield return null;
            Assert.That(_bridge.InHome, Is.True);
            Assert.That(Body.simulated, Is.True);
            Assert.That(Controller.ControlsEnabled, Is.True);
            Assert.That(_campaign.PlayerInput.GameplayActive, Is.True);
            Assert.That(home.InteractionsEnabled, Is.True);
            Assert.That(Vector2.Distance(_campaign.PlayerObject.transform.position, home.BoardingPoint), Is.LessThan(.03f));
            Assert.That(Vector3.Distance(home.Boat.position, boat), Is.LessThan(.001f));
            Assert.That(Vector3.Distance(home.Ferryman.position, ferryman), Is.LessThan(.001f));
            Assert.That(_runStarts, Is.Zero);
        }

        [UnityTest]
        public IEnumerator CancellingDuringBoardingRestoresPhysicsInputAndDockWithoutStartingRun()
        {
            var home = _bridge.Home;
            var callbackCount = 0;
            Assert.That(Departure.Board(() => callbackCount++), Is.True);
            Assert.That(Departure.Board(() => callbackCount++), Is.False, "The boarding operation must reject duplicates.");
            Assert.That(Body.simulated, Is.False);
            Assert.That(_campaign.PlayerInput.UiActive, Is.True);
            yield return new WaitForSecondsRealtime(.1f);
            Departure.Cancel();
            yield return null;
            Assert.That(Departure.Phase, Is.EqualTo(HomeDepartureSequence.DeparturePhase.Idle));
            Assert.That(Body.simulated, Is.True);
            Assert.That(Controller.ControlsEnabled, Is.True, "Cancel must refresh controls after clearing the travelling state.");
            Assert.That(_campaign.PlayerInput.GameplayActive, Is.True);
            Assert.That(home.InteractionsEnabled, Is.True);
            Assert.That(Vector2.Distance(_campaign.PlayerObject.transform.position, home.BoardingPoint), Is.LessThan(.03f));
            Assert.That(callbackCount, Is.Zero);
            Assert.That(_runStarts, Is.Zero);
            Assert.That(_bridge.Progress.State.ActiveRunId, Is.Empty);
        }

        [UnityTest]
        public IEnumerator DisablingBridgeDuringConversationRestoresPlayerWithoutStartingDisembarkation()
        {
            yield return BoardThroughStation();
            var boardingTransitions = 0;
            Departure.PhaseChanged += phase =>
            {
                if (phase == HomeDepartureSequence.DeparturePhase.Boarding) boardingTransitions++;
            };
            Assert.That(_bridge.Facilities.MenuOpen, Is.True);
            Assert.That(Body.simulated, Is.False);

            // Disabling the parent also closes the facility Canvas. Its MenuChanged callback
            // must not launch a new coroutine on this now-inactive departure component.
            _bridge.gameObject.SetActive(false);
            yield return null;
            Assert.That(Departure.isActiveAndEnabled, Is.False);
            Assert.That(_bridge.Facilities.MenuOpen, Is.False);
            Assert.That(Departure.Phase, Is.EqualTo(HomeDepartureSequence.DeparturePhase.Idle));
            Assert.That(boardingTransitions, Is.Zero, "Closing a disabled Canvas must not enter disembarkation.");
            Assert.That(Body.simulated, Is.True);
            Assert.That(Controller.ControlsEnabled, Is.True);
            Assert.That(_campaign.PlayerInput.GameplayActive, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(1));

            Assert.That(Departure.Board(null), Is.False);
            Assert.That(Departure.Depart(), Is.False);
            Departure.Disembark();
            yield return new WaitForSecondsRealtime(.75f);
            Assert.That(Departure.Phase, Is.EqualTo(HomeDepartureSequence.DeparturePhase.Idle));
            Assert.That(boardingTransitions, Is.Zero);
            Assert.That(_runStarts, Is.Zero);
            Assert.That(_bridge.Progress.State.ActiveRunId, Is.Empty);
            Assert.That(Body.simulated, Is.True);
            Assert.That(_campaign.PlayerInput.GameplayActive, Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DisablingCrossingAfterPlayerDestructionDoesNotAccessItsTransform()
        {
            yield return BoardThroughStation();
            var departure = Departure;
            Assert.That(departure.AwaitingDeparture, Is.True);

            // Force the scene-unload order that previously threw in RestoreActors:
            // the native player Transform is gone while the home and bridge still exist.
            // DestroyImmediate makes that order deterministic without advancing a frame
            // through gameplay code whose entire player is intentionally being removed.
            UnityEngine.Object.DestroyImmediate(_campaign.PlayerObject);
            _bridge.gameObject.SetActive(false);
            Assert.That(departure.Phase, Is.EqualTo(HomeDepartureSequence.DeparturePhase.Idle));
            Assert.That(_runStarts, Is.Zero);
            Assert.That(_bridge.Progress.State.ActiveRunId, Is.Empty);

            // Teardown the rest of the production hierarchy before its next Update.
            UnityEngine.Object.Destroy(_campaign.gameObject);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DepartCommitsOneRunAtArrivalAndReturningHomeResetsTheFerry()
        {
            var home = _bridge.Home;
            var restBoat = home.Boat.position;
            var restFerryman = home.Ferryman.position;
            yield return BoardThroughStation();
            // Exercise the actual Canvas command; repeated clicks and direct requests cannot
            // create another crossing while the first one is sailing.
            yield return null;
            var button = _bridge.Facilities.View.Buttons.FirstOrDefault(candidate =>
                candidate.GetComponentInChildren<TextMeshProUGUI>().text == "请鸦启程");
            Assert.That(button, Is.Not.Null);
            Assert.That(button.interactable, Is.True);
            button.onClick.Invoke();
            button.onClick.Invoke();
            Assert.That(Departure.Phase, Is.EqualTo(HomeDepartureSequence.DeparturePhase.Sailing));
            Assert.That(Departure.Depart(), Is.False);
            Assert.That(_bridge.Progress.State.ActiveRunId, Is.Empty, "The run must not commit before the sailing arrival.");
            Assert.That(_runStarts, Is.Zero);

            yield return Until(() => !_bridge.InHome && !Departure.Busy, 8, "Sailing arrival");
            Assert.That(_campaign.CurrentNodeId, Is.EqualTo(RoomGraph.EntranceId));
            Assert.That(_campaign.BlessingRewardReady, Is.True, "The first blessing waits in the courtyard for a world interaction.");
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            Assert.That(_campaign.Graph, Is.Not.Null);
            Assert.That(Body.simulated, Is.True);
            Assert.That(_runStarts, Is.EqualTo(1));
            Assert.That(Departure.CompletedCrossings, Is.EqualTo(1));
            var runId = _bridge.Progress.State.ActiveRunId;
            Assert.That(runId, Is.Not.Empty);
            Assert.That(new NarrativeProgressStore(_profilePath).Load().ActiveRunId, Is.EqualTo(runId));
            Assert.That(Departure.Depart(), Is.False);
            // Include the final fade before returning to prevent a previous crossing coroutine
            // from overlapping the next home setup.
            yield return new WaitForSecondsRealtime(.7f);
            Assert.That(_runStarts, Is.EqualTo(1));
            Assert.That(_bridge.Progress.State.ActiveRunId, Is.EqualTo(runId));

            _bridge.ReturnHome();
            yield return Until(() => _bridge.InHome && _bridge.Home != null, 4, "Returning home");
            yield return null;
            var returned = _bridge.Home;
            Assert.That(Departure.Phase, Is.EqualTo(HomeDepartureSequence.DeparturePhase.Idle));
            Assert.That(Vector3.Distance(returned.Boat.position, restBoat), Is.LessThan(.001f));
            Assert.That(Vector3.Distance(returned.Ferryman.position, restFerryman), Is.LessThan(.001f));
            Assert.That(Quaternion.Angle(returned.OarPivot.localRotation, Quaternion.identity), Is.LessThan(.01f));
            Assert.That(returned.InteractionsEnabled, Is.True);
            Assert.That(Body.simulated, Is.True);
            Assert.That(_campaign.PlayerInput.GameplayActive, Is.True);
            Assert.That(_bridge.Progress.State.ActiveRunId, Is.Empty);
            Assert.That(_bridge.Progress.State.SettledRunIds.Count(id => id == runId), Is.EqualTo(1));

            returned.Boat.position += Vector3.right;
            returned.Ferryman.position += Vector3.up;
            returned.PoseFerry(27);
            returned.InteractionsEnabled = false;
            returned.ResetFerry();
            Assert.That(Vector3.Distance(returned.Boat.position, restBoat), Is.LessThan(.001f));
            Assert.That(Vector3.Distance(returned.Ferryman.position, restFerryman), Is.LessThan(.001f));
            Assert.That(Quaternion.Angle(returned.OarPivot.localRotation, Quaternion.identity), Is.LessThan(.01f));
            Assert.That(returned.InteractionsEnabled, Is.True);
            Assert.That(_runStarts, Is.EqualTo(1));
        }

        private IEnumerator BoardThroughStation()
        {
            _campaign.PlayerObject.transform.position = _bridge.Home.FindStation("pier");
            Body.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
            Assert.That(_bridge.Home.TryInteract(), Is.True);
            Assert.That(Departure.Phase, Is.EqualTo(HomeDepartureSequence.DeparturePhase.Boarding));
            Assert.That(_bridge.Home.TryInteract(), Is.False, "Home interactions are suspended during boarding.");
            Assert.That(_bridge.Progress.State.ActiveRunId, Is.Empty);
            yield return Until(() => Departure.AwaitingDeparture && _bridge.Facilities.MenuOpen, 8, "Boarding and seated conversation");
            Assert.That(_bridge.Facilities.ConversationOpen, Is.True);
            yield return null;
            yield return new WaitForSecondsRealtime(.21f);
            _bridge.Facilities.ConversationView.ContinueButton.onClick.Invoke();
            yield return Until(() => _bridge.Facilities.View.IsOpen, 3, "Ferryman preparation details after conversation");
            yield return new WaitForSecondsRealtime(.21f);
        }

        private static IEnumerator Until(Func<bool> predicate, float timeout, string operation)
        {
            var deadline = Time.realtimeSinceStartup + timeout;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return new WaitForSecondsRealtime(.02f);
            Assert.That(predicate(), Is.True, operation + " exceeded its realtime timeout.");
        }
    }
}
