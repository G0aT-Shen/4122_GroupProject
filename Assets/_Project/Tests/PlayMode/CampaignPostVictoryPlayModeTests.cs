using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Whisper.Blessings;
using Whisper.Core;
using Whisper.Levels;
using Whisper.Narrative;
using Whisper.Player;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    /// <summary>Real reward settlement, victory UI, walkable evidence and disposable disk saves.</summary>
    public sealed class CampaignPostVictoryPlayModeTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity";
        private DrownedPortCampaign _campaign;
        private CampaignNarrativeBridge _bridge;
        private CampaignHudController _hud;
        private Scene _scene;
        private Keyboard _keyboard;
        private string _profileDirectory;
        private bool _previousEnabled;
        private string _previousProfilePath;
        private InputSettings.BackgroundBehavior _background;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _editorInput;
#endif
        private BlessingGod _firstGod;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            _previousEnabled = NarrativeRuntimeOptions.Enabled;
            _previousProfilePath = NarrativeRuntimeOptions.ProfilePathOverride;
            _profileDirectory = Path.Combine(Path.GetTempPath(), "WhisperPostVictoryPlayMode", Guid.NewGuid().ToString("N"));
            NarrativeRuntimeOptions.Enabled = true;
            NarrativeRuntimeOptions.ProfilePathOverride = Path.Combine(_profileDirectory, "home-progress.json");
            Time.timeScale = 1;
            _background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            _editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return LoadPlayable();
        }

        [UnityTearDown]
        public IEnumerator Teardown()
        {
            Time.timeScale = 1;
            if (_scene.IsValid() && _scene.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("Post victory integration cleanup"));
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            NarrativeRuntimeOptions.Enabled = _previousEnabled;
            NarrativeRuntimeOptions.ProfilePathOverride = _previousProfilePath;
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            InputSystem.settings.backgroundBehavior = _background;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
#endif
            if (!string.IsNullOrEmpty(_profileDirectory) && Directory.Exists(_profileDirectory))
                Directory.Delete(_profileDirectory, true);
            Time.timeScale = 1;
        }

        private IEnumerator LoadPlayable()
        {
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null; yield return null;
            _scene = SceneManager.GetActiveScene();
            _campaign = UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>();
            Assert.That(_campaign, Is.Not.Null);
            _bridge = _campaign.Narrative;
            _hud = _campaign.GetComponentInChildren<CampaignHudController>();
            Assert.That(_bridge, Is.Not.Null);
            Assert.That(_hud, Is.Not.Null);
            Assert.That(_hud.Ready, Is.True);
        }

        private static IEnumerator Until(Func<bool> predicate, float timeout, string operation)
        {
            var deadline = Time.realtimeSinceStartup + timeout;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(predicate(), Is.True, operation + " exceeded its realtime timeout.");
        }

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
            yield return null; yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null; yield return null;
        }

        private void At(Vector3 position)
        {
            _campaign.PlayerObject.transform.position = position;
            _campaign.PlayerObject.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
        }

        private static int CheapestCard(BlessingOffer offer) => Enumerable.Range(0, offer.Candidates.Count)
            .Where(index => offer.Candidates[index].Id != "night_slumber")
            .OrderBy(index => offer.Candidates[index].SelectionSanCost).First();

        private static void Submit(Button button)
        {
            Assert.That(button, Is.Not.Null);
            Assert.That(button.gameObject.activeInHierarchy, Is.True);
            Assert.That(button.interactable, Is.True);
            button.onClick.Invoke();
        }

        private GameObject EndShade => _hud.Root.Q<Image>("modalShade").gameObject;

        private Button InvestigationButton() => _hud.Root.GetComponentsInChildren<Button>(true)
            .FirstOrDefault(button => button.gameObject.activeInHierarchy &&
                button.GetComponentInChildren<TMP_Text>(true)?.text == "调查遗留物");

        // Select a deterministic fixture through production offer logic. The actual run still
        // has to complete both conversations and commit both real Canvas card buttons.
        private static int SeedWithSecondGodAtBoss()
        {
            var probe = new GameObject("Post victory seed probe");
            try
            {
                var san = probe.AddComponent<SanState>();
                var cards = BlessingCatalog.LoadDefault();
                for (var seed = 1; seed <= 64; seed++)
                {
                    san.Initialize(100, 100);
                    var graph = RoomGraphGenerator.Generate(seed);
                    var service = new BlessingService(cards, san);
                    var first = service.OpenOffer(RoomGraph.EntranceId, graph.GetNode(RoomGraph.EntranceId).RewardSeed);
                    Assert.That(service.TryConfirm(first.RewardId, first.Candidates[CheapestCard(first)].Id), Is.True);
                    var boss = service.PrepareOffer(RoomGraph.BossId, graph.GetNode(RoomGraph.BossId).RewardSeed);
                    if (boss != null && boss.God != first.God) return seed;
                }
            }
            finally { UnityEngine.Object.Destroy(probe); }
            Assert.Fail("No deterministic second-god Boss reward fixture was found.");
            return 1;
        }

        private void EnterBoss()
        {
            typeof(DrownedPortCampaign).GetMethod("EnterRoom", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_campaign, new object[] { RoomGraph.BossId });
            _campaign.PlayerHealth.GrantInvulnerability(999f);
        }

        private IEnumerator DefeatLiveEncounter()
        {
            for (var pass = 0; pass < 4 && _campaign.ActiveEnemyCount > 0; pass++)
            {
                var enemies = _campaign.CurrentRoomObject.GetComponentsInChildren<Health>()
                    .Where(health => health != _campaign.PlayerHealth && !health.IsDead).ToArray();
                Assert.That(enemies, Is.Not.Empty);
                foreach (var enemy in enemies) enemy.ApplyDamage(int.MaxValue);
                yield return BishopPhaseTestSupport.SkipAll(_campaign);
            }
            Assert.That(_campaign.ActiveEnemyCount, Is.Zero);
        }

        private IEnumerator ReachBossReward()
        {
            _campaign.StartSeededRun(SeedWithSecondGodAtBoss());
            _campaign.PlayerHealth.GrantInvulnerability(999f);
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
            _firstGod = _campaign.Blessings.PendingOffer.God;
            Submit(_hud.BlessingView.CardButtons[CheapestCard(_campaign.Blessings.PendingOffer)]);
            yield return BlessingFlowTestSupport.FinishAcceptance(_campaign);
            EnterBoss();
            yield return null;
            yield return DefeatLiveEncounter();
            yield return null;
            Assert.That(_campaign.Victory, Is.False, "The Boss reward must settle before victory.");
            Assert.That(_campaign.BlessingRewardReady, Is.True);
            Assert.That(_campaign.BeginPostVictoryInvestigation(), Is.False);
        }

        private IEnumerator WinBoss()
        {
            yield return ReachBossReward();
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
            Assert.That(_campaign.Blessings.PendingOffer.God, Is.Not.EqualTo(_firstGod));
            Submit(_hud.BlessingView.CardButtons[CheapestCard(_campaign.Blessings.PendingOffer)]);
            yield return BlessingFlowTestSupport.FinishAcceptance(_campaign);
            yield return null; yield return null;
            Assert.That(_campaign.Victory, Is.True);
        }

        private IEnumerator BeginInvestigationThroughVictoryUi()
        {
            yield return Until(() => EndShade.activeInHierarchy && InvestigationButton() != null, 2, "Victory investigation command");
            Submit(InvestigationButton());
            yield return null; yield return null;
            Assert.That(_campaign.PostVictoryInvestigation, Is.True);
            Assert.That(EndShade.activeInHierarchy, Is.False);
        }

        [UnityTest]
        public IEnumerator VictoryInvestigationWaitsForAcquisitionDialogueAndKeepsWalkingWithoutCombatOrRespawn()
        {
            Assert.That(_campaign.BeginPostVictoryInvestigation(), Is.False);
            yield return ReachBossReward();
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
            Assert.That(_campaign.Blessings.PendingOffer.God, Is.Not.EqualTo(_firstGod));
            Submit(_hud.BlessingView.CardButtons[CheapestCard(_campaign.Blessings.PendingOffer)]);
            Assert.That(_campaign.Victory, Is.True);
            Assert.That(_hud.BlessingPhase, Is.EqualTo(BlessingEncounterPhase.Acquired));
            Assert.That(_campaign.BeginPostVictoryInvestigation(), Is.False);
            yield return null;
            Assert.That(EndShade.activeInHierarchy, Is.False, "Victory must not cover acquisition feedback.");
            yield return Until(() => _hud.AcquisitionDialogue, 3, "Real second-god acquisition conversation");
            Assert.That(_campaign.BlessingPresentationActive, Is.True);
            Assert.That(EndShade.activeInHierarchy, Is.False, "Victory must not cover the subsequent conversation.");
            Assert.That(InvestigationButton(), Is.Null);
            Assert.That(_campaign.BeginPostVictoryInvestigation(), Is.False);
            yield return BlessingFlowTestSupport.FinishAcceptance(_campaign);
            yield return null; yield return null;
            Assert.That(_campaign.PlayerObject.GetComponent<PlayerController>().ControlsEnabled, Is.False);
            yield return BeginInvestigationThroughVictoryUi();

            Assert.That(_campaign.Victory, Is.True);
            Assert.That(_campaign.PlayerObject.GetComponent<PlayerController>().ControlsEnabled, Is.True);
            Assert.That(_campaign.PlayerInput.GameplayActive, Is.True);
            var attack = _campaign.PlayerObject.GetComponent<PlayerAttack>();
            Assert.That(attack.TryAttack(Time.time), Is.False);
            Assert.That(attack.TrySkill(), Is.False);
            Assert.That(_campaign.TryActivateBlessing("maw_sacrifice"), Is.False);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.False);
            Assert.That(_campaign.TryTravelTo(RoomGraph.EntranceId), Is.False);
            var wave = _campaign.Wave;
            typeof(DrownedPortCampaign).GetMethod("SpawnWave", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_campaign, null);
            Assert.That(_campaign.Wave, Is.EqualTo(wave));
            Assert.That(_campaign.ActiveEnemyCount, Is.Zero);

            var navigation = _campaign.CurrentRoomObject.GetComponent<RoomNavigation2D>();
            var origin = (Vector2)_campaign.PlayerObject.transform.position;
            var directions = new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down };
            var keys = new[] { Key.D, Key.A, Key.W, Key.S };
            var direction = Array.FindIndex(directions, step => navigation.HasLineOfSight(origin, origin + step, .38f));
            Assert.That(direction, Is.GreaterThanOrEqualTo(0), "The victory arrival point needs room to walk.");
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys[direction]));
            yield return new WaitForSecondsRealtime(.18f);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null; yield return null;
            Assert.That(Vector2.Distance(origin, _campaign.PlayerObject.transform.position), Is.GreaterThan(.05f));
            Assert.That(_campaign.ActiveEnemyCount, Is.Zero);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator InvestigationReturnKeyWorksWithArchiveOpenAndResetsForNextRun()
        {
            yield return WinBoss();
            yield return BeginInvestigationThroughVictoryUi();
            var state = _bridge.Progress.State;
            var pages = state.OraclePages;
            var residue = state.DeepResidue;
            var deaths = state.DeathCount;
            var settlements = state.SettledRunIds.Count;
            _bridge.OpenArchives();
            yield return null;
            Assert.That(_bridge.Presenter.MenuOpen, Is.True);
            Assert.That(_campaign.PlayerInput.GameplayActive, Is.False);
            yield return Press(Key.R);
            yield return FinishMovies();
            Assert.That(_campaign.InHome, Is.True);
            Assert.That(_campaign.PostVictoryInvestigation, Is.False);
            Assert.That(_campaign.Victory, Is.False);
            Assert.That(_bridge.Presenter.MenuOpen, Is.False);
            Assert.That(_bridge.Progress.State.OraclePages, Is.EqualTo(pages));
            Assert.That(_bridge.Progress.State.DeepResidue, Is.EqualTo(residue));
            Assert.That(_bridge.Progress.State.DeathCount, Is.EqualTo(deaths));
            Assert.That(_bridge.Progress.State.SettledRunIds.Count, Is.EqualTo(settlements));
            _campaign.StartSeededRun(5);
            yield return null;
            Assert.That(_campaign.PostVictoryInvestigation, Is.False);
            Assert.That(_campaign.Victory, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator PostVictoryCluesStayReachableAndFixedAndCloseTheWindowOnlyAtTheFinalEvidence()
        {
            var catalog = InvestigationCatalog.LoadDefault(NarrativeCatalog.LoadDefault());
            var oldArchives = new HashSet<string> { NarrativeCatalog.ClocktowerSketch, NarrativeCatalog.CatchLedger,
                NarrativeCatalog.MissingRegister, NarrativeCatalog.MedicalNotes, NarrativeCatalog.ChapelMargin };
            var newIds = catalog.Clues.Where(clue => !oldArchives.Contains(clue.Id)).Select(clue => clue.Id).ToArray();
            Assert.That(newIds.Length, Is.EqualTo(12));
            yield return WinBoss();
            foreach (var id in newIds) Assert.That(_bridge.Progress.HasArchive(id), Is.False, id);
            yield return BeginInvestigationThroughVictoryUi();
            var navigation = _campaign.CurrentRoomObject.GetComponent<RoomNavigation2D>();
            Assert.That(navigation.IsConfigured, Is.True);
            var hardware = _campaign.CurrentRoomObject.GetComponent<ChapelPipeNetwork>();
            Assert.That(hardware, Is.Not.Null, "The cathedral contains hardware before any evidence is collected.");
            Assert.That(hardware.UsesPaintedPipework, Is.True);
            Assert.That(hardware.PipeRunCount, Is.Zero, "The selected map already contains its copper network.");
            Assert.That(hardware.Bell.GetComponent<SpriteRenderer>().sprite.texture.isReadable, Is.True,
                "The silhouette occluder samples the bell's alpha.");
            Assert.That(hardware.Bell.GetComponent<EntranceLayerOccluder>(), Is.Not.Null);
            Assert.That(hardware.Mechanism.PipeSource, Is.Not.Null, "The unsealed pipe exists on the first victory.");
            var stoneBase = hardware.Bell.position + Vector3.up * .55f;
            Assert.That(navigation.IsWalkable(stoneBase, .38f), Is.False, "A* must avoid the bell's stone base.");
            Assert.That(Physics2D.OverlapPointAll(stoneBase).Any(collider => collider.name == "钟座石基碰撞"), Is.True,
                "Physics and navigation must share the same footprint.");
            var path = new List<Vector2>();
            GameObject seal = null;
            var secondDeparture = false;
            var collected = new HashSet<string>();

            // Every prerequisite is picked up through its real prop, including the five
            // confiscated legacy pages that make a missed branch recoverable after victory.
            for (var pass = 0; pass < catalog.Clues.Count + 1 && !_bridge.ListeningWindowClosed; pass++)
            {
                _bridge.RefreshInvestigationClues();
                var points = _bridge.InvestigationPoints.ToArray();
                if (points.Length == 0 && !secondDeparture)
                {
                    Assert.That(_bridge.Progress.State.CanInvestigateLateEvidence, Is.False);
                    Assert.That(_bridge.Progress.HasArchive(InvestigationCatalog.FatherDeathRecord), Is.False);
                    Assert.That(_bridge.ListeningWindowClosed, Is.False, "First victory cannot resolve the entire mystery.");
                    Assert.That(_bridge.ExamineEvidence(InvestigationCatalog.FatherDeathRecord), Is.False);
                    _campaign.RestartRun();
                    yield return FinishMovies();
                    _bridge.Facilities.Open("study");
                    yield return FinishMovies();
                    yield return new WaitForSecondsRealtime(.2f);
                    _bridge.Presenter.Archives.RecordButton(CampaignNarrativeBridge.ReviewArchiveId).onClick.Invoke();
                    yield return new WaitForSecondsRealtime(.2f);
                    var review = _bridge.Presenter.Archives.Root.GetComponentsInChildren<Button>()
                        .Single(button => button.GetComponentInChildren<TMP_Text>(true)?.text == "摊开手记背页");
                    using (var locked = new FileStream(NarrativeRuntimeOptions.ProfilePathOverride, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                    {
                        Submit(review);
                        Assert.That(_bridge.Progress.State.InvestigationReviewed, Is.False);
                    }
                    yield return new WaitForSecondsRealtime(.2f);
                    review = _bridge.Presenter.Archives.Root.GetComponentsInChildren<Button>()
                        .Single(button => button.GetComponentInChildren<TMP_Text>(true)?.text == "摊开手记背页");
                    Submit(review);
                    Assert.That(_bridge.Progress.State.InvestigationReviewed, Is.True);
                    Assert.That(_bridge.Progress.State.CanInvestigateLateEvidence, Is.False);
                    _bridge.Facilities.Close();
                    yield return LoadPlayable();
                    Assert.That(_bridge.Progress.State.InvestigationReviewed, Is.True);
                    Assert.That(_bridge.Progress.State.CanInvestigateLateEvidence, Is.False);
                    yield return WinBoss();
                    Assert.That(_bridge.Progress.State.DeathCount, Is.Zero, "No deliberate death is needed.");
                    Assert.That(_bridge.Progress.State.CanInvestigateLateEvidence, Is.True);
                    yield return BeginInvestigationThroughVictoryUi();
                    secondDeparture = true;
                    navigation = _campaign.CurrentRoomObject.GetComponent<RoomNavigation2D>();
                    hardware = _campaign.CurrentRoomObject.GetComponent<ChapelPipeNetwork>();
                    _bridge.RefreshInvestigationClues();
                    points = _bridge.InvestigationPoints.ToArray();
                }
                Assert.That(points, Is.Not.Empty, "The prepared second investigation must have a reachable next prop.");
                if (newIds.Any(id => id != InvestigationCatalog.FinalSeal && !_bridge.Progress.HasArchive(id)))
                    Assert.That(points.Any(point => point.Clue.Id == InvestigationCatalog.FinalSeal), Is.False,
                        "The physical closing action cannot appear ahead of the human evidence chain.");

                var anchors = points.ToDictionary(point => point.Clue.Id, point => point.Position);
                At(_campaign.RoomInteractionPosition);
                _bridge.RefreshInvestigationClues();
                foreach (var point in points)
                {
                    Assert.That(point.Object, Is.Not.Null, point.Clue.Id);
                    Assert.That(Vector2.Distance(point.Position, _campaign.RoomInteractionPosition), Is.GreaterThanOrEqualTo(3.8f), point.Clue.Id);
                    Assert.That(point.Object.GetComponent<SpriteRenderer>()?.sprite, Is.Not.Null, point.Clue.Id);
                    Assert.That(navigation.IsWalkable(point.Position, .38f), Is.True, point.Clue.Id);
                    Assert.That(navigation.TryFindPath(_campaign.PlayerObject.transform.position, point.Position, .38f, path), Is.True, point.Clue.Id);
                    Assert.That(Vector3.Distance(anchors[point.Clue.Id], point.Position), Is.LessThan(.001f), point.Clue.Id);
                    Assert.That(Vector3.Distance(point.Object.transform.position, point.Position), Is.LessThan(.001f), point.Clue.Id);
                    if (hardware.TryGetAnchor(point.Clue.Id, out var hardwareAnchor))
                        Assert.That(point.Position, Is.EqualTo(hardwareAnchor), "Physical hardware never follows a generic clue offset.");
                }
                _bridge.TryRoomClueInteraction(); // The old chapel note may open here; the new props must stay distant.
                foreach (var point in points) Assert.That(_bridge.Progress.HasArchive(point.Clue.Id), Is.False, point.Clue.Id);
                yield return CloseArchive();

                foreach (var point in points.OrderBy(point => point.Clue.ClosesListeningWindow))
                {
                    if (point.Clue.ClosesListeningWindow)
                    {
                        Assert.That(newIds.Where(id => id != InvestigationCatalog.FinalSeal).All(_bridge.Progress.HasArchive), Is.True);
                        seal = point.Object;
                    }
                    At(point.Position);
                    if (point.Clue.ClosesListeningWindow)
                    {
                        // An exclusive disk lock makes the transaction fail. A later normal
                        // progress flush must never grant a receipt without the physical action.
                        using (var locked = new FileStream(NarrativeRuntimeOptions.ProfilePathOverride,
                            FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                        {
                            Assert.That(_bridge.TryRoomClueInteraction(), Is.True);
                            Assert.That(_bridge.ListeningWindowClosed, Is.False);
                            Assert.That(seal.GetComponent<InvestigationArtifactView>().IsClosing, Is.False);
                        }
                        typeof(CampaignNarrativeBridge).GetMethod("FlushEarnedProgress", BindingFlags.Instance | BindingFlags.NonPublic)
                            .Invoke(_bridge, null);
                        Assert.That(_bridge.ListeningWindowClosed, Is.False,
                            "Only retrying the mechanism may commit the final physical action.");
                    }
                    Assert.That(_bridge.TryRoomClueInteraction(), Is.True, point.Clue.Id);
                    Assert.That(_bridge.Progress.HasArchive(point.Clue.Id), Is.True, point.Clue.Id);
                    Assert.That(collected.Add(point.Clue.Id), Is.True, "A prop may commit only once: " + point.Clue.Id);
                    yield return CloseArchive();
                    if (point.Clue.ClosesListeningWindow)
                    {
                        var view = seal.GetComponent<InvestigationArtifactView>();
                        var door = view.HumanDoor.localPosition;
                        var plate = view.CopperPlate.localPosition;
                        var weight = view.Counterweight.localPosition;
                        Assert.That(view.IsClosing, Is.True);
                        Assert.That(_bridge.Presenter.MenuOpen, Is.False, "The archive must not cover the closing motion.");
                        _hud.OpenSettings();
                        yield return null;
                        yield return Until(() => view.SealClosed, 2, "Copper plate closing");
                        Assert.That(_campaign.PresentationMenuOpen, Is.True);
                        Assert.That(_bridge.Presenter.MenuOpen, Is.False, "The result must wait for the player's settings panel.");
                        Assert.That(view.CopperPlate.localPosition.y, Is.LessThan(plate.y - .8f));
                        Assert.That(view.Counterweight.localPosition.y, Is.LessThan(weight.y - 1f));
                        Assert.That(view.HumanDoor.localPosition, Is.EqualTo(door), "The riveted human door never opens.");
                        Assert.That(seal.GetComponent<SpriteRenderer>().sprite, Is.SameAs(Resources.Load<Sprite>("Investigation/Mechanism/frame")));
                        Assert.That(view.CopperPlate.GetComponent<SpriteRenderer>().sprite, Is.SameAs(Resources.Load<Sprite>("Investigation/Mechanism/plate")));
                        Assert.That(view.Counterweight.GetComponent<SpriteRenderer>().sprite, Is.SameAs(Resources.Load<Sprite>("Investigation/Mechanism/weight")));
                        Assert.That(view.HumanDoor.GetComponent<SpriteRenderer>().sprite, Is.SameAs(Resources.Load<Sprite>("Investigation/Mechanism/door")));
                        Assert.That(seal.GetComponentsInChildren<SpriteRenderer>().Length, Is.EqualTo(7));
                        Assert.That(seal.transform.localScale.y, Is.EqualTo(1).Within(.001f));
                        Assert.That(view.PipeSource, Is.Not.Null);
                        Assert.That(view.PipeSource.isPlaying, Is.False);
                        _hud.Root.Q<Button>("modalCancel").onClick.Invoke();
                        yield return Until(() => _bridge.Presenter.MenuOpen, 2, "Closure archive after settings");
                        yield return CloseArchive();
                    }
                    yield return null;
                    Assert.That(hardware.Bell, Is.Not.Null, "Investigating a marker must preserve the actual bell.");
                    Assert.That(hardware.Manifold, Is.Not.Null);
                    Assert.That(hardware.Lamp, Is.Not.Null);
                    Assert.That(hardware.Mechanism, Is.Not.Null, "Availability refresh must preserve the listening window.");
                }
            }

            Assert.That(secondDeparture, Is.True);
            Assert.That(seal, Is.Not.Null);
            Assert.That(_bridge.ListeningWindowClosed, Is.True);
            foreach (var id in newIds) Assert.That(_bridge.Progress.HasArchive(id), Is.True, id);
            Assert.That(_bridge.Progress.State.Archives.Count(id => id == InvestigationCatalog.FinalSeal), Is.EqualTo(1));
            Assert.That(_bridge.InvestigationPoints, Is.Empty);
            var sealPosition = seal.transform.position;
            At(sealPosition);
            Assert.That(_bridge.TryRoomClueInteraction(), Is.False, "A closed window cannot be collected twice.");
            yield return new WaitForSecondsRealtime(.7f);
            Assert.That(seal.transform.localScale.y, Is.EqualTo(1).Within(.001f));

            _campaign.RestartRun();
            yield return FinishMovies();
            Assert.That(_campaign.InHome, Is.True);
            foreach (var id in newIds) Assert.That(_bridge.Progress.HasArchive(id), Is.True, id);
            yield return LoadPlayable();
            foreach (var id in newIds) Assert.That(_bridge.Progress.HasArchive(id), Is.True, "Reloaded " + id);
            Assert.That(_bridge.ListeningWindowClosed, Is.True);
            _campaign.StartSeededRun(5);
            EnterBoss();
            _bridge.RefreshInvestigationClues();
            var restored = _campaign.CurrentRoomObject.GetComponentsInChildren<InvestigationArtifactView>()
                .Where(view => view.SealClosed).ToArray();
            Assert.That(restored.Length, Is.EqualTo(1));
            Assert.That(restored[0].GetComponent<SpriteRenderer>().sprite, Is.SameAs(Resources.Load<Sprite>("Investigation/Mechanism/frame")));
            Assert.That(restored[0].CopperPlate.GetComponent<SpriteRenderer>().sprite, Is.SameAs(Resources.Load<Sprite>("Investigation/Mechanism/plate")));
            Assert.That(restored[0].IsClosing, Is.False);
            Assert.That(restored[0].PipeSource, Is.Null, "A reloaded sealed window never starts a new resonance source.");
            Assert.That(restored[0].GetComponentsInChildren<SpriteRenderer>().Length, Is.EqualTo(7));
            Assert.That(_bridge.InvestigationPoints, Is.Empty);
            Assert.That(_bridge.Progress.State.Archives.Count(id => id == InvestigationCatalog.FinalSeal), Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator EveryBossPhaseUsesTheKnownStageAndDoesNotChangeMidEncounter()
        {
            _bridge.Progress.BeginRun("prior-victory");
            _bridge.Progress.RecordBossDefeated();
            _bridge.Progress.EndRun(NarrativeRunEndReason.Victory);
            foreach (var stage in new[] { NarrativeStoryStage.FirstVictory, NarrativeStoryStage.FatherDeath, NarrativeStoryStage.Sealed })
            {
                if (stage == NarrativeStoryStage.FatherDeath) _bridge.Progress.CollectArchive(InvestigationCatalog.FatherDeathRecord);
                if (stage == NarrativeStoryStage.Sealed) _bridge.Progress.CollectArchive(InvestigationCatalog.FinalSeal);
                _campaign.StartSeededRun(5);
                yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
                Submit(_hud.BlessingView.CardButtons[CheapestCard(_campaign.Blessings.PendingOffer)]);
                yield return BlessingFlowTestSupport.FinishAcceptance(_campaign);
                EnterBoss();
                yield return null; yield return null;
                var prefix = stage == NarrativeStoryStage.FirstVictory ? "repeat" : stage == NarrativeStoryStage.FatherDeath ? "knowndeath" : "sealed";
                Assert.That(_bridge.CurrentLineId, Is.EqualTo(stage == NarrativeStoryStage.FatherDeath ? "boss_return_01" : "boss_multirun_" + prefix + "arrival_01"));
                var health = _campaign.ActiveBoss.GetComponent<Health>();
                health.ApplyDamage(health.Max / 3 + 1);
                yield return BishopPhaseTestSupport.SkipAll(_campaign);
                yield return null; yield return null;
                Assert.That(_bridge.CurrentLineId, Is.EqualTo("boss_multirun_" + prefix + "phase2_01"));
                health.ApplyDamage(int.MaxValue);
                yield return BishopPhaseTestSupport.SkipAll(_campaign);
                yield return null; yield return null;
                Assert.That(_bridge.CurrentLineId, Is.EqualTo("boss_multirun_" + prefix + "trueform_01"));
                health.ApplyDamage(int.MaxValue);
                yield return BishopPhaseTestSupport.SkipAll(_campaign);
                yield return null; yield return null;
                Assert.That(_bridge.CurrentLineId, Is.EqualTo("boss_multirun_" + prefix + "defeated_01"));
                Assert.That(_bridge.Presenter.BossPortraitPlaceholder.texture.name, Is.EqualTo("bishop-phase-3"));
                Assert.That(_bridge.Presenter.BossPortraitPlaceholder.isActiveAndEnabled, Is.True);
                _campaign.RestartRun();
                yield return null; yield return null;
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator CompletedAcquisitionExchangeRepeatsOnNextDepartureAndLateFactsOverrideIt()
        {
            string firstId = null;
            for (var visit = 0; visit < 4; visit++)
            {
                if (visit == 2) _bridge.Progress.CollectArchive(InvestigationCatalog.FatherDeathRecord);
                if (visit == 3) _bridge.Progress.CollectArchive(InvestigationCatalog.FinalSeal);
                yield return ReachBossReward();
                yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
                Submit(_hud.BlessingView.CardButtons[CheapestCard(_campaign.Blessings.PendingOffer)]);
                yield return Until(() => _hud.AcquisitionDialogue, 3, "Acquisition dialogue");
                if (visit == 0) firstId = _hud.CurrentGodConversation.Id;
                var suffix = visit == 0 ? "" : visit == 1 ? "_repeat" : visit == 2 ? "_father_death" : "_sealed";
                Assert.That(_hud.CurrentGodConversation.Id, Is.EqualTo(firstId + suffix));
                yield return BlessingFlowTestSupport.FinishAcceptance(_campaign);
                Assert.That(_bridge.Progress.State.CompletedAcquisitionExchanges, Does.Contain(firstId));
                _campaign.RestartRun();
                yield return null; yield return null;
                yield return LoadPlayable();
            }
            LogAssert.NoUnexpectedReceived();
        }

        private IEnumerator FinishMovies()
        {
            var deadline = Time.realtimeSinceStartup + 4;
            while (_bridge.MovieSequenceActive && Time.realtimeSinceStartup < deadline)
            { _bridge.Movies.Skip(); yield return null; }
            Assert.That(_bridge.MovieSequenceActive, Is.False, "The real movie must release the next clue interaction.");
        }

        private IEnumerator CloseArchive()
        {
            yield return FinishMovies();
            _bridge.Presenter.ClosePanel();
            _campaign.RefreshNarrativeControls();
            _bridge.RefreshInvestigationClues();
        }

        [UnityTest]
        public IEnumerator BossAndNateExchangeWordsAtActualPhasesWithTheirPortraits()
        {
            _campaign.StartSeededRun(5);
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
            Submit(_hud.BlessingView.CardButtons[CheapestCard(_campaign.Blessings.PendingOffer)]);
            yield return BlessingFlowTestSupport.FinishAcceptance(_campaign);
            EnterBoss();
            yield return null; yield return null;
            Assert.That(_bridge.CurrentLineId, Is.EqualTo("boss_arrival_01"));
            Assert.That(_bridge.Presenter.BossPortraitPlaceholder.texture.name, Is.EqualTo("bishop-phase-1"));
            Assert.That(_bridge.Presenter.BossPortraitPlaceholder.isActiveAndEnabled, Is.True);
            Assert.That(_bridge.Presenter.BossPortraitPlaceholder.transform.parent.gameObject.activeInHierarchy, Is.True);
            Assert.That(_campaign.PlayerObject.GetComponent<PlayerController>().ControlsEnabled, Is.False);
            Assert.That(Time.timeScale, Is.Zero, "Boss dialogue pauses combat until the exchange is finished.");
            yield return new WaitForSecondsRealtime(DivineBlessingCanvasView.ChoiceTransitionDuration + .03f);
            Submit(_bridge.Presenter.BossContinueButton);
            yield return null; yield return null;
            Assert.That(_bridge.CurrentLineId, Is.EqualTo("boss_arrival_02"));
            Assert.That(_bridge.Presenter.BossPortraitPlaceholder.texture,
                Is.SameAs(Resources.Load<Texture2D>(DivineBlessingCanvasView.PlayerPortraitResource)));

            _bridge.OpenArchives();
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(_bridge.CurrentLineId, Is.EqualTo("boss_arrival_02"), "A hidden dialogue must not consume reading time.");
            yield return CloseArchive();
            yield return null;
            _hud.OpenSettings();
            yield return null;
            Assert.That(_bridge.Presenter.BossContinueButton.gameObject.activeInHierarchy, Is.False);
            _bridge.Presenter.BossContinueButton.onClick.Invoke(); // A stale callback must not skip a hidden line.
            yield return null;
            _hud.Root.Q<Button>("modalCancel").onClick.Invoke();
            yield return null;
            Assert.That(_bridge.CurrentLineId, Is.EqualTo("boss_arrival_02"));
            _hud.OpenOwned();
            yield return null;
            Assert.That(_bridge.Presenter.BossContinueButton.gameObject.activeInHierarchy, Is.False);
            _hud.Root.Q<Button>("modalCancel").onClick.Invoke();
            yield return null;
            var health = _campaign.ActiveBoss.GetComponent<Health>();
            health.ApplyDamage(health.Max / 3 + 1);
                yield return BishopPhaseTestSupport.SkipAll(_campaign);
            yield return null; yield return null;
            Assert.That(_campaign.ActiveBoss.Phase, Is.EqualTo(2));
            Assert.That(_bridge.CurrentLineId, Is.EqualTo("boss_phase2_01"));
            health.ApplyDamage(int.MaxValue);
                yield return BishopPhaseTestSupport.SkipAll(_campaign);
            yield return null; yield return null;
            Assert.That(_campaign.ActiveBoss.Phase, Is.EqualTo(3));
            Assert.That(_bridge.CurrentLineId, Is.EqualTo("boss_trueform_01"));
            health.ApplyDamage(int.MaxValue);
                yield return BishopPhaseTestSupport.SkipAll(_campaign);
            yield return null; yield return null;
            Assert.That(_bridge.CurrentLineId, Is.EqualTo("boss_defeated_01"));
            Assert.That(_campaign.BlessingRewardReady, Is.True);
            _campaign.RestartRun();
            yield return Until(() => _bridge.InHome && !_bridge.Travelling, 5, "Boss return-home transition");
            yield return null;
            Assert.That(_bridge.CurrentLineId, Is.Null, "Boss words cannot follow the player home.");
            _campaign.StartSeededRun(6);
            EnterBoss();
            _campaign.PlayerHealth.Initialize(_campaign.PlayerHealth.Max);
            _campaign.ActiveBoss.GetComponent<Health>().ApplyDamage(_campaign.ActiveBoss.GetComponent<Health>().Max / 3 + 1);
            yield return BishopPhaseTestSupport.SkipAll(_campaign);
            _campaign.PlayerHealth.ApplyDamage(int.MaxValue);
            yield return null; yield return null;
            Assert.That(_campaign.PlayerHealth.IsDead, Is.True);
            Assert.That(_bridge.CurrentLineId, Does.Not.StartWith("boss_"),
                "A same-frame phase change must not repopulate Boss words after player death.");
            LogAssert.NoUnexpectedReceived();
        }
    }
}
