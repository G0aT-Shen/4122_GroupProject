using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using Whisper.Combat;
using Whisper.Core;
using Whisper.Enemy;
using Whisper.Player;
using Whisper.Blessings;
using Whisper.Presentation;
using Whisper.Narrative;
using Whisper.Prosthetics;

namespace Whisper.Levels
{
    /// <summary>Seeded floor graph rendered with independently selected artwork and authored markers.</summary>
    public sealed class DrownedPortCampaign : MonoBehaviour
    {
        public const string HomeTitle = "“家”";
        [Serializable] private sealed class Marker { public int[] screenFootPx; }
        [Serializable] private sealed class Markers
        {
            public Marker player, arrival, reward, sanRestore, vendor, chest, elite, bishop;
            public Marker[] enemies;
        }
        [Serializable] private sealed class Door { public string to, from; public int[] screenEdgePx, triggerSizePx; }
        [Serializable] private sealed class ObstaclePolygon { public string name; public Vector2[] points; }
        [Serializable] private sealed class RoomData
        {
            public string id, name, type;
            public int[] logicalSize, canvasPx, originPx;
            public Markers markers;
            public Door[] doors;
            public float artScale;
            public Vector2[] walkablePolygonPx;
            public ObstaclePolygon[] obstaclePolygonsPx;
        }
        private sealed class InterruptedRoom
        {
            public string NodeId;
            public RoomData Data;
            public TextAsset Metadata;
            public GameObject Root;
            public EncounterPlan Encounter;
            public int Wave;
            public bool UsesEntryAsExit, CoverArtwork;
            public Bounds ArtBounds;
            public Vector3 PlayerPosition, InteractionPosition;
            public Vector3 CameraPosition;
            public float CameraSize;
            public Rect CameraRect;
            public CourtyardPresentation Courtyard;
            public DrownedPortBoss Boss;
            public BlessingOffer Reward;
            public WorldBlessingPickup Pickup;
            public BoxCollider2D[] Exits;
            public Dictionary<Health, Action> Enemies;
        }

        [SerializeField] private GameObject[] roomPrefabs;
        [SerializeField] private TextAsset[] roomMetadata;
        [SerializeField] private TextAsset[] collisionCsv;
        [SerializeField] private GameObject player;
        [SerializeField] private GameObject enemyTemplate;
        [SerializeField] private Sprite drownedSprite;
        [SerializeField] private Sprite keeperSprite;
        [SerializeField] private Sprite bishopSprite;
        [SerializeField] private Camera roomCamera;
        [SerializeField] private int runSeed = 20261005;
        [Header("Encounter durability")]
        [SerializeField, Min(1)] private int normalEnemyHealth = 24;
        [SerializeField, Min(1)] private int eliteEnemyHealth = 96;
        [SerializeField, Min(1)] private int bossHealth = 720;

        private readonly Dictionary<string, int> _roomIndices = new();
        private readonly HashSet<string> _cleared = new();
        private readonly Dictionary<Health, Action> _livingEnemies = new();
        private readonly List<BoxCollider2D> _exitTriggers = new();
        private RoomData _room;
        private Vector3 _roomInteractionPosition;
        private bool _usesEntryAsExit;
        private GameObject _roomInstance;
        private Health _health;
        private SanState _san;
        private SanTransactions _sanTransactions;
        private RoomGraph _graph;
        private string _currentNodeId;
        private BlessingService _blessings;
        private BlessingOffer _preparedBlessingReward;
        private WorldBlessingPickup _blessingPickup;
        private bool _blessingPresentation;
        private PlayerController _controller;
        private PlayerAttack _attack;
        private PrototypeInput _input;
        private int _wave;
        private bool _choiceOpen, _bossVisible, _victory, _fallbackUsed;
        private bool _bossRecoveryOffered, _supplyOpen, _supplyProcessing;
        private bool _sanCollapseStarted;
        private float _sanCollapseRemaining;
        public bool SanCollapseActive { get; private set; }
        public float SanCollapseProgress => SanCollapseActive ? 1 - Mathf.Clamp01(_sanCollapseRemaining / SanGameplayRules.CollapseSeconds) : 0;
        public int SanCollapseCount { get; private set; }
        private InterruptedRoom _interruptedRoom;
        private readonly List<string> _visitedRestRooms = new();
        public bool SanRecoveryVisit { get; private set; }
        private int _nextDepartureSeed;
        private EncounterPlan _encounter;
        private string[] _choices = Array.Empty<string>();
        private string _notice = "";
        private float _noticeUntil;
        private readonly bool[] _keyHeld = new bool[13];
        private GUIStyle _hudTitleStyle, _hudValueStyle, _hudMutedStyle, _hintStyle, _cardDescriptionStyle, _noticeStyle;
        private Bounds _artBounds;
        private bool _coverArtwork;
        private CourtyardPresentation _courtyard;
        private FreeBlessingEffects _blessingEffects;
        private BlessingCombatRuntime _blessingRuntime;
        public BlessingCombatRuntime BlessingRuntime => _blessingRuntime;
        public CampaignStartMenu StartMenu { get; private set; }
        public HarborSoundscape Soundscape { get; private set; }
        public CampaignMusic Music { get; private set; }
        public DrownedPortBoss ActiveBoss { get; private set; }
        public BishopPhaseTransitions BossTransitions { get; private set; }
        public bool BossTransitionActive => BossTransitions != null && BossTransitions.Busy;
        public CampaignNarrativeBridge Narrative { get; private set; }
        public ProstheticCombatRuntime Prosthetics { get; private set; }
        public bool InHome => Narrative != null && Narrative.InHome;
        public Camera RoomCamera => roomCamera;
        public GameObject PlayerObject => player;
        public int RunSeed => runSeed;
        public int NextDepartureSeed => _nextDepartureSeed;
        public int RunCoins { get; private set; }
        public int TotalWaves => _encounter?.Waves.Count ?? 0;
        public string EncounterName => _encounter?.Name ?? "";
        public bool RoomSupplyOpen => _supplyOpen;
        public BlessingOffer PreparedBlessingReward => _preparedBlessingReward;
        public bool BlessingRewardReady => _preparedBlessingReward != null && !RoomCleared &&
            _blessings != null && !_blessings.IsClaimed(_currentNodeId);
        public bool BlessingPresentationActive => _blessingPresentation;
        public bool InRegularCombatRoom => !InHome && (CurrentRoom == "combat" || CurrentRoom == "elite");
        public bool UsesCompactRoomHud => !InHome && (InRegularCombatRoom || CurrentRoom == "entrance" || Victory);
        public bool RoomHasMist => _encounter?.HasRoomMist == true;
        public bool InBossFight => !InHome && CurrentRoom == "boss" && ActiveBoss != null && !RoomCleared && !Victory;
        public bool BossDialogueActive => Narrative?.BossDialogueActive ?? false;
        public IReadOnlyList<RoomSupplyOffer> SupplyOptions => RoomSupplyOffer.For(CurrentRoom);
        public event Action RoomSupplyChanged;
        public Vector3 RoomInteractionPosition => _room != null ? _roomInteractionPosition : player.transform.position;
        public bool RoomInteractionAvailable => !SanRecoveryVisit && !InHome && _room != null && !RoomCleared && !_health.IsDead &&
            (CurrentRoom == "rest" || CurrentRoom == "shop" || CurrentRoom == "treasure" ||
             BlessingRewardReady);
        public string RoomInteractionLabel => CurrentRoom switch
        {
            "rest" => "灯下休整", "shop" => "铜币交易", "treasure" => "选择箱中物资",
            "blessing" => "聆听神谕", _ => "领取战后赐福"
        };
        public Vector3 RoomCluePosition
        {
            get
            {
                var marker = CurrentRoom == "rest" ? _room?.markers?.sanRestore : _room?.markers?.reward;
                return marker?.screenFootPx != null ? (Vector3)ToWorld(marker.screenFootPx) : RoomInteractionPosition;
            }
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private bool _debugOpen;
        private string _debugSeedText = "20261005";
#endif

        // The preserved entrance metadata calls its type "entry". Gameplay services
        // use the canonical "entrance" kind, independently of the artwork id.
        public string CurrentRoom => _room == null ? null : _room.type == "entry" ? "entrance" :
            string.IsNullOrEmpty(_room.type) ? _room.id : _room.type;
        public string CurrentArtworkId => _room?.id;
        public TextAsset CurrentRoomMetadata { get; private set; }
        public GameObject CurrentRoomObject => _roomInstance;
        public string CurrentNodeId => _currentNodeId;
        public RoomGraph Graph => _graph;
        public BlessingService Blessings => _blessings;
        public Health PlayerHealth => _health;
        public SanState PlayerSan => _san;
        public PrototypeInput PlayerInput => _input;
        public bool RoomChoiceOpen => _choiceOpen;
        public string RoomTitle => InHome ? HomeTitle : _room?.name ?? "";
        public int Wave => _wave;
        public bool NoticeDuplicatesRoomHud { get; private set; }
        public string Notice => Time.unscaledTime < _noticeUntil ? _notice : "";
        public string InteractionHint
        {
            get
            {
                if (SanCollapseActive) return "声音沉进了水底……";
                if (SanRecoveryVisit) return "靠近出口按 E，返回中断的房间";
                if (InHome) return Narrative.Home?.InteractionHint ?? "";
                if (BlessingRewardReady && Vector2.Distance(player.transform.position, RoomInteractionPosition) <=
                    (CurrentRoom == "entrance" ? 1.75f : 1.6f)) return "E · 接受神明赐福";
                if (!string.IsNullOrEmpty(Narrative?.ClueInteractionHint)) return Narrative.ClueInteractionHint;
                if (PostVictoryInvestigation) return "R · 归岸";
                if (_courtyard != null && !string.IsNullOrEmpty(_courtyard.InteractionHint)) return _courtyard.InteractionHint;
                if (RoomCleared) return "靠近出口按 E 选择下一间房";
                if (BlessingRewardReady) return "靠近赐福，按 E 接受";
                return IsCombatRoom(CurrentRoom) ? "" : "靠近房间地点按 E 调查";
            }
        }
        private CampaignHudController _runtimeHud;
        private bool _presentationMenu;
        private int _presentationInputFrame = -1;
        public bool PresentationMenuOpen => _presentationMenu;
        public bool PresentationInputConsumed => _presentationInputFrame == Time.frameCount;
        public bool DebugPanelOpen
        {
            get
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                return _debugOpen;
#else
                return false;
#endif
            }
        }
        public event Action RunStarted;
        public IReadOnlyList<string> RoomChoices => Array.AsReadOnly(_choices);
        public bool BlessingChoiceOpen => _blessings?.PendingOffer != null;
        public bool Victory => _victory;
        public bool PostVictoryInvestigation { get; private set; }
        public bool RoomCleared => _currentNodeId != null && _cleared.Contains(_currentNodeId);
        public int ActiveEnemyCount => _livingEnemies.Count;
        public int ClearedNormalRooms
        {
            get
            {
                var count = 0;
                foreach (var id in _cleared)
                    if (_graph.GetNode(id).Kind != RoomKind.Entrance && _graph.GetNode(id).Kind != RoomKind.Boss) count++;
                return count;
            }
        }
        public bool BossChoiceVisible => _choiceOpen && _bossVisible;

        private void Awake()
        {
            _nextDepartureSeed = NewDepartureSeed(runSeed);
            if (player == null || enemyTemplate == null || roomCamera == null || roomPrefabs == null || roomMetadata == null || collisionCsv == null ||
                roomPrefabs.Length != roomMetadata.Length || roomPrefabs.Length != collisionCsv.Length || roomPrefabs.Length < 8)
            {
                Debug.LogError("Drowned Port campaign is missing room, player, enemy or camera references.", this);
                enabled = false;
                return;
            }
            _health = player.GetComponent<Health>();
            _san = player.GetComponent<SanState>();
            _controller = player.GetComponent<PlayerController>();
            _attack = player.GetComponent<PlayerAttack>();
            _input = player.GetComponent<PrototypeInput>();
            if (_health == null || _san == null || _controller == null || _attack == null || _input == null)
            {
                Debug.LogError("Drowned Port player is missing combat components.", player);
                enabled = false;
                return;
            }
            _sanTransactions = new SanTransactions(_san);
            for (var i = 0; i < roomMetadata.Length; i++)
            {
                if (roomMetadata[i] == null || roomPrefabs[i] == null) { enabled = false; return; }
                var data = JsonUtility.FromJson<RoomData>(roomMetadata[i].text);
                if (collisionCsv[i] == null && (data.walkablePolygonPx == null || data.walkablePolygonPx.Length < 3))
                {
                    enabled = false;
                    return;
                }
                var id = data.id;
                _roomIndices.Add(id, i);
            }
            _health.Died += OnPlayerDied;
            _san.SanChanged += OnSanChanged;
        }

        private void Start()
        {
            if (!enabled) return;
            BossTransitions = BishopPhaseTransitions.Install(this);
            Prosthetics = player.GetComponent<ProstheticCombatRuntime>();
            if (Prosthetics == null) Prosthetics = player.AddComponent<ProstheticCombatRuntime>();
            _blessingRuntime=player.GetComponent<BlessingCombatRuntime>();
            if(_blessingRuntime==null) _blessingRuntime=player.AddComponent<BlessingCombatRuntime>();
            _blessingEffects = player.GetComponent<FreeBlessingEffects>();
            if (_blessingEffects == null) _blessingEffects = player.AddComponent<FreeBlessingEffects>();
            if (NarrativeRuntimeOptions.Enabled)
            {
                _blessings = new BlessingService(BlessingCatalog.LoadDefault(), _san);
                Narrative = CampaignNarrativeBridge.Install(this);
                Narrative.ReturnHome();
            }
            else StartSeededRun(runSeed);
            Soundscape = HarborSoundscape.Install(this);
            Music = CampaignMusic.Install(this);
            _runtimeHud = CampaignHudController.Install(this);
            CampaignInteractionMarkers.Install(this);
            SanVisualFeedback.Install(this);
            RoomSupplyCanvas.Install(this);
            Narrative?.PresentationReady();
            StartMenu = CampaignStartMenu.Install(this);
        }

        private static int NewDepartureSeed(int previous)
        {
            var seed = Guid.NewGuid().GetHashCode();
            return seed == previous ? unchecked(seed + 1) : seed;
        }

        // The preview keeps this value until a departure succeeds. Explicit seeded runs do not change it.
        public bool StartNextDeparture()
        {
            if (Narrative != null && !InHome) return false;
            var seed = _nextDepartureSeed;
            if (!StartSeededRun(seed, false)) return false;
            _nextDepartureSeed = NewDepartureSeed(seed);
            return true;
        }

        public void StartSeededRun(int seed)
        {
            StartSeededRun(seed, false);
        }

        private bool StartSeededRun(int seed, bool debugRun)
        {
            if (_san == null || _health == null) throw new InvalidOperationException("Campaign is not initialized.");
            if (Narrative != null && !Narrative.BeginRun(debugRun)) return false;
            Narrative?.ApplyDepartureChart(seed);
            UnbindBlessings();
            _blessings = new BlessingService(BlessingCatalog.LoadDefault(), _san);
            _blessings.OfferChanged += OnBlessingOfferChanged;
            _blessings.SelectionConfirmed += OnBlessingSelected;
            Narrative?.BindBlessings(_blessings);
            _blessingRuntime?.Bind(_blessings,seed);
            _blessingEffects?.Bind(_blessings);
            _graph = RoomGraphGenerator.Generate(seed);
            runSeed = seed;
            _cleared.Clear();
            DiscardInterruptedRoom(); _visitedRestRooms.Clear(); SanRecoveryVisit = false;
            SanCollapseActive = false; _sanCollapseStarted = false; SanCollapseCount = 0;
            _victory = false; PostVictoryInvestigation = false; _fallbackUsed = false;
            RunCoins = 0;
            _presentationMenu = false;
            _blessingPresentation = false;
            Prosthetics?.Unbind();
            _health.Initialize(_health.BaseMaximum);
            var sanMaximum = Narrative != null ? Narrative.Progress.NextRunSanMaximum : 100;
            _san.Initialize(sanMaximum, sanMaximum);
            _controller.ResetForRun();
            _attack.ResetForRun();
            if (Narrative != null && !debugRun)
            {
                var prepared = Narrative.Progress.State;
                Prosthetics?.Bind(prepared.EquippedArm ? prepared.ProstheticArmLevel : 0,
                    prepared.EquippedLeg ? prepared.ProstheticLegLevel : 0,
                    prepared.EquippedHeart ? prepared.ProstheticHeartLevel : 0);
            }
            foreach (var visual in player.GetComponentsInChildren<CA01CharacterVisual>()) visual.ResetPreview();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _debugSeedText = seed.ToString(System.Globalization.CultureInfo.InvariantCulture);
#endif
            EnterRoom(RoomGraph.EntranceId);
            RunStarted?.Invoke();
            return true;
        }

        private void UnbindBlessings()
        {
            _blessingEffects?.Unbind();
            _blessingRuntime?.Unbind();
            if (_blessings == null) return;
            _blessings.OfferChanged -= OnBlessingOfferChanged;
            _blessings.SelectionConfirmed -= OnBlessingSelected;
            _blessings.CancelPending();
        }

        private void OnDisable()
        {
            DiscardInterruptedRoom();
            _blessingPresentation = false;
            ResetBlessingReward();
            Time.timeScale = 1;
            if (_health != null) _health.Died -= OnPlayerDied;
            if (_san != null) _san.SanChanged -= OnSanChanged;
            UnbindBlessings();
            UnsubscribeEnemies();
        }

        private void Update()
        {
            if (SanCollapseActive) return;
            var keyboard = Keyboard.current;
            // Track edges even while UI consumes the frame, so held confirm/back keys cannot leak out.
            var interact = _input.InteractPressed;
            var restart = _input.RestartPressed;
            var cancel = _input.PausePressed;
            if (PostVictoryInvestigation && restart) { Restart(); return; }
            var numberPressed = -1;
            for (var i = 0; i < 9; i++)
                if (Pressed(keyboard == null ? null : keyboard[(Key)((int)Key.Digit1 + i)], 3 + i)) numberPressed = i;
            if (BossTransitionActive) { ConsumePresentationInput(); return; }
            if (Narrative != null && Narrative.HandleInput(keyboard)) return;
            if (_room == null) return;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Pressed(keyboard?.f8Key, 12)) { _debugOpen = !_debugOpen; RefreshControls(); }
            if (_debugOpen) return;
#endif
            if (_presentationMenu || _blessingPresentation || BossDialogueActive || BossTransitionActive || RoomSupplyOpen || _presentationInputFrame == Time.frameCount) return;
            if (_health.IsDead || (_victory && !PostVictoryInvestigation))
            {
                if (restart) Restart();
                return;
            }
            if (BlessingChoiceOpen)
            {
                // Canvas owns browsing and explicit confirmation. Numeric keys never purchase a card.
                if (_runtimeHud != null && _runtimeHud.Ready) return;
                if (cancel) { _blessings.CancelPending(); _input.SuppressGameplayThisFrame(); }
                else if (numberPressed >= 0 && numberPressed < 3) TryChooseBlessing(numberPressed);
                return;
            }
            if (_choiceOpen)
            {
                if (cancel) { CloseChoice(); _input.SuppressGameplayThisFrame(); }
                else if (numberPressed >= 0 && numberPressed < _choices.Length) Choose(numberPressed);
                return;
            }
            if (cancel && _runtimeHud != null && _runtimeHud.Ready)
            {
                _runtimeHud.OpenSettings();
                return;
            }
            if (_input.OwnedPressed && _runtimeHud != null && _runtimeHud.Ready)
            {
                _runtimeHud.OpenOwned();
                return;
            }
            if (SanRecoveryVisit)
            {
                if (interact && IsNearExit()) TryOpenRoomChoice();
                return;
            }
            if (PostVictoryInvestigation)
            {
                if (interact) Narrative?.TryRoomClueInteraction();
                return;
            }
            if(_input.MistPressed) TryActivateBlessing("sun_break_mist");
            if(_input.SacrificePressed) TryActivateBlessing("maw_sacrifice");
            if (!interact) return;
            if (_courtyard != null && _courtyard.TryInteract()) return;
            if (!RoomCleared && TryRewardInteraction()) return;
            if (Narrative != null && Narrative.TryRoomClueInteraction()) return;
            if (RoomCleared && IsNearExit()) TryOpenRoomChoice();
        }

        private bool Pressed(ButtonControl key, int slot)
        {
            var down = key != null && key.isPressed;
            var pressed = down && !_keyHeld[slot];
            _keyHeld[slot] = down;
            return pressed;
        }

        private void EnterRoom(string id)
        {
            _blessingPresentation = false;
            ResetBlessingReward();
            CancelSupply();
            _blessings.CancelPending();
            CloseChoice();
            UnsubscribeEnemies();
            _exitTriggers.Clear();
            if (_roomInstance != null)
            {
                _roomInstance.SetActive(false);
                Destroy(_roomInstance);
            }
            StartCoroutine(BishopResources.UnloadAfterRoomChange());
            var node = _graph.GetNode(id);
            _encounter = EncounterPlan.Create(runSeed, node);
            _currentNodeId = id;
            if (node.Kind == RoomKind.Rest && !SanRecoveryVisit)
            { _visitedRestRooms.Remove(id); _visitedRestRooms.Add(id); }
            var templateId = CampaignRoomCatalog.ResolveArtworkId(_graph, node);
            if (!_roomIndices.TryGetValue(templateId, out var index)) throw new ArgumentException("Unknown room template " + templateId);
            CurrentRoomMetadata = roomMetadata[index];
            _room = JsonUtility.FromJson<RoomData>(CurrentRoomMetadata.text);
            // A single-door template reuses that doorway to advance to a new graph node.
            _usesEntryAsExit = true;
            if (_room.doors != null)
                foreach (var door in _room.doors)
                    if (!string.IsNullOrEmpty(door?.to)) { _usesEntryAsExit = false; break; }
            _roomInstance = Instantiate(roomPrefabs[index]);
            _roomInstance.name = _room.name + " (playable)";
            BuildCollisions(collisionCsv[index] != null ? collisionCsv[index].text : null);
            _courtyard = null;
            if (templateId == "entrance")
            {
                _courtyard = _roomInstance.AddComponent<CourtyardPresentation>();
                _courtyard.Initialize(this, player, _room.artScale);
            }
            var entry = _room.markers?.player;
            if (entry?.screenFootPx == null) entry = _room.markers?.arrival;
            player.transform.position = ToWorld(entry?.screenFootPx ?? new[] { _room.canvasPx[0] / 2, _room.canvasPx[1] / 2 });
            var interaction = CurrentRoom == "rest" ? _room.markers?.sanRestore :
                CurrentRoom == "shop" ? _room.markers?.vendor :
                CurrentRoom == "treasure" ? _room.markers?.chest : _room.markers?.reward;
            // Legacy combat rooms lack a reward marker. Their authored arrival is a fixed,
            // reachable fallback; subsequent movement must not move the reward or clue.
            _roomInteractionPosition = interaction?.screenFootPx != null
                ? (Vector3)ToWorld(interaction.screenFootPx) : player.transform.position;
            if (_courtyard != null)
                foreach (var point in _courtyard.InteractionPoints)
                    if (point.Id == "altar") { _roomInteractionPosition = point.Position; break; }
            player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            _blessingRuntime?.BeginRoom(id,_roomInstance.transform);
            var combatArtwork = _roomInstance.GetComponent<CombatRoomArtwork>();
            combatArtwork?.BindPlayer(player.transform, this);
            var expansionArtwork = _roomInstance.GetComponent<ExpansionRoomArtwork>();
            expansionArtwork?.BindPlayer(player.transform, CurrentRoom);
            _coverArtwork = node.Kind == RoomKind.Entrance || combatArtwork != null || expansionArtwork != null;
            roomCamera.rect = new Rect(0f, 0f, 1f, 1f);
            roomCamera.transform.position = new Vector3(0f, 0f, roomCamera.transform.position.z);
            if (_coverArtwork)
            {
                _artBounds = expansionArtwork != null ? expansionArtwork.ArtworkBounds : combatArtwork != null ? combatArtwork.ArtworkBounds :
                    _roomInstance.TryGetComponent<EntranceRoomArtwork>(out var artwork)
                    ? artwork.ArtworkBounds
                    : _roomInstance.transform.Find("ground").GetComponent<SpriteRenderer>().bounds;
                FrameArtwork(true);
            }
            else roomCamera.orthographicSize = _room.canvasPx[1] / 32f + 1.25f;
            if (RoomHasMist && !SanRecoveryVisit)
            {
                var half = ToWorld(new Vector2(_room.canvasPx[0], 0));
                var mistBounds = _coverArtwork ? _artBounds : new Bounds(Vector3.zero, (Vector3)half * 2);
                RoomMist.Create(_roomInstance.transform, mistBounds);
            }
            _wave = 0;
            _notice = "";
            RefreshControls();
            if (SanRecoveryVisit) return;
            if (templateId == ChapelPipeNetwork.RoomId)
                ChapelPipeNetwork.Install(_roomInstance, this, ToWorld, Narrative?.ListeningWindowClosed == true);
            Narrative?.RoomEntered(CurrentRoom, _currentNodeId);
            if (!RoomCleared && (node.Kind == RoomKind.Entrance || node.Kind == RoomKind.Blessing)) PrepareBlessingReward();
            else if (!RoomCleared && IsCombatRoom(CurrentRoom)) SpawnWave();
        }

        private void LateUpdate()
        {
            if (SanCollapseActive) UpdateSanCollapse();
            if (_coverArtwork && _roomInstance != null) FrameArtwork(false);
        }

        private void OnSanChanged(SanChange change)
        {
            if (change.Current != 0 || SanCollapseActive || _room == null || InHome || _health.IsDead || _victory) return;
            // A price/hit may still be resolving. Latch only; finish that transaction before touching its UI or rewards.
            SanCollapseActive = true;
            _sanCollapseStarted = false;
            _sanCollapseRemaining = SanGameplayRules.CollapseSeconds;
        }

        private void UpdateSanCollapse()
        {
            // Death and victory keep their existing settlement; a late San callback must never revive/interrupt them.
            if (_health.IsDead || _victory || InHome || _room == null)
            { SanCollapseActive = false; _sanCollapseStarted = false; RefreshControls(); return; }
            if (!_sanCollapseStarted)
            {
                _sanCollapseStarted = true;
                SanCollapseCount++;
                _blessingPresentation = false;
                CancelSupply();
                _blessings.CancelPending();
                CloseChoice();
                Narrative?.Presenter?.ClosePanel();
                _san.ChangeBy(SanGameplayRules.CollapseRecovery - _san.Current, SanChangeReason.Recovery, SanSource.CollapseRecovery);
                RunCoins = SanGameplayRules.ResourcesAfterCollapse(RunCoins);
                Narrative?.ApplySanCollapseLoss();
                SendCollapsedPlayerToRest();
                _health.GrantInvulnerability(1.25f);
                RefreshControls();
                ConsumePresentationInput();
                Say("声音沉进了水底……", SanGameplayRules.CollapseSeconds);
            }
            _sanCollapseRemaining -= Time.unscaledDeltaTime;
            if (_sanCollapseRemaining > 0) return;
            SanCollapseActive = false;
            _sanCollapseStarted = false;
            // The refuge only exposes its interrupted room; ordinary travel stays forward-only.
            RefreshControls();
            ConsumePresentationInput();
            Say(SanRecoveryVisit ? "奈特：灯还亮着……我得回到刚才的地方。" : "奈特：……还在灯下。", 4f);
        }

        private void SendCollapsedPlayerToRest()
        {
            if (SanRecoveryVisit || CurrentRoom == "rest") return;
            var destination = _visitedRestRooms.Count > 0 ? _visitedRestRooms[_visitedRestRooms.Count - 1] : null;
            if (destination == null)
                foreach (var node in _graph.Nodes)
                    if (node.Kind == RoomKind.Rest) { destination = node.Id; break; }
            destination ??= RoomGraph.EntranceId;
            _interruptedRoom = new InterruptedRoom
            {
                NodeId = _currentNodeId, Data = _room, Metadata = CurrentRoomMetadata, Root = _roomInstance,
                Encounter = _encounter, Wave = _wave, UsesEntryAsExit = _usesEntryAsExit, CoverArtwork = _coverArtwork,
                ArtBounds = _artBounds, PlayerPosition = player.transform.position, InteractionPosition = _roomInteractionPosition,
                CameraPosition = roomCamera.transform.position, CameraSize = roomCamera.orthographicSize, CameraRect = roomCamera.rect,
                Courtyard = _courtyard, Boss = ActiveBoss, Reward = _preparedBlessingReward, Pickup = _blessingPickup,
                Exits = _exitTriggers.ToArray(), Enemies = new Dictionary<Health, Action>(_livingEnemies)
            };
            _roomInstance.SetActive(false);
            _roomInstance = null; _preparedBlessingReward = null; _blessingPickup = null;
            SanRecoveryVisit = true;
            EnterRoom(destination);
            var landing = _room.markers?.sanRestore ?? _room.markers?.arrival ?? _room.markers?.player;
            if (landing?.screenFootPx != null) player.transform.position = ToWorld(landing.screenFootPx);
            player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
            if (_coverArtwork) FrameArtwork(true);
        }

        private bool ResumeInterruptedRoom()
        {
            var saved = _interruptedRoom;
            if (!SanRecoveryVisit || saved?.Root == null || SanCollapseActive) return false;
            _blessings.CancelPending(); CloseChoice(); ResetBlessingReward(); UnsubscribeEnemies();
            if (_roomInstance != null) { _roomInstance.SetActive(false); Destroy(_roomInstance); }
            _currentNodeId = saved.NodeId; _room = saved.Data; CurrentRoomMetadata = saved.Metadata;
            _roomInstance = saved.Root; _encounter = saved.Encounter; _wave = saved.Wave;
            _usesEntryAsExit = saved.UsesEntryAsExit; _coverArtwork = saved.CoverArtwork; _artBounds = saved.ArtBounds;
            _roomInteractionPosition = saved.InteractionPosition; _courtyard = saved.Courtyard; ActiveBoss = saved.Boss;
            _preparedBlessingReward = saved.Reward; _blessingPickup = saved.Pickup;
            _exitTriggers.Clear(); _exitTriggers.AddRange(saved.Exits);
            _livingEnemies.Clear();
            foreach (var pair in saved.Enemies)
                if (pair.Key != null && (!pair.Key.IsDead || pair.Key.GetComponent<HarborEnemy>()?.IsTransforming == true))
                { _livingEnemies.Add(pair.Key, pair.Value); pair.Key.Died += pair.Value; }
            SanRecoveryVisit = false; _interruptedRoom = null;
            player.transform.position = saved.PlayerPosition;
            roomCamera.transform.position = saved.CameraPosition; roomCamera.orthographicSize = saved.CameraSize; roomCamera.rect = saved.CameraRect;
            player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            _roomInstance.SetActive(true);
            BossTransitions?.Bind(ActiveBoss);
            ActiveBoss?.ResumeAfterSanCollapse();
            _blessingRuntime?.BeginRoom(_currentNodeId, _roomInstance.transform);
            foreach (var enemy in _livingEnemies.Keys) _blessingRuntime?.RegisterEnemy(enemy);
            _health.GrantInvulnerability(1.25f);
            Physics2D.SyncTransforms();
            if (_coverArtwork) FrameArtwork(true);
            RefreshControls(); ConsumePresentationInput();
            Say("奈特：这件事还没有结束。", 3f);
            return true;
        }

        private void DiscardInterruptedRoom()
        {
            if (_interruptedRoom?.Root != null) Destroy(_interruptedRoom.Root);
            _interruptedRoom = null;
        }

        private void FrameArtwork(bool snap)
        {
            // Cover the actual sprite, including the cathedral and after a window resize.
            // Containing the whole cathedral left wide empty bands on widescreen windows.
            var aspect = Mathf.Max(.01f, roomCamera.aspect);
            var halfHeight = Mathf.Min(_artBounds.extents.y, _artBounds.extents.x / aspect);
            roomCamera.orthographicSize = halfHeight;
            var halfWidth = halfHeight * aspect;
            var focus = roomCamera.transform.position;
            var foot = player.transform.position;
            // Follow only when the character approaches the viewport edge.
            var deadX = halfWidth * .55f;
            var deadY = halfHeight * .45f;
            var target = snap ? _artBounds.center : focus;
            target.x += Mathf.Sign(foot.x - target.x) * Mathf.Max(0f, Mathf.Abs(foot.x - target.x) - deadX);
            target.y += Mathf.Sign(foot.y - target.y) * Mathf.Max(0f, Mathf.Abs(foot.y - target.y) - deadY);
            focus = snap ? target : Vector3.Lerp(focus, target, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
            focus.x = Mathf.Clamp(focus.x, _artBounds.min.x + halfWidth, _artBounds.max.x - halfWidth);
            focus.y = Mathf.Clamp(focus.y, _artBounds.min.y + halfHeight, _artBounds.max.y - halfHeight);
            focus.z = roomCamera.transform.position.z;
            roomCamera.transform.position = focus;
        }

        private Vector2 ToWorld(int[] pixel)
        {
            return ToWorld(new Vector2(pixel[0], pixel[1]));
        }

        private Vector2 ToWorld(Vector2 pixel)
        {
            var scale = _room.artScale > 0f ? _room.artScale : 1f;
            return new Vector2((pixel.x - _room.canvasPx[0] * .5f) * scale / 16f,
                (_room.canvasPx[1] * .5f - pixel.y) * scale / 16f);
        }

        private void BuildCollisions(string csv)
        {
            var root = new GameObject("Walkable floor and obstacles");
            root.transform.SetParent(_roomInstance.transform, false);
            if (_room.walkablePolygonPx != null && _room.walkablePolygonPx.Length >= 3)
            {
                var authoredBoundary = root.AddComponent<EdgeCollider2D>();
                var points = new Vector2[_room.walkablePolygonPx.Length + 1];
                for (var i = 0; i < _room.walkablePolygonPx.Length; i++)
                    points[i] = ToWorld(_room.walkablePolygonPx[i]);
                points[points.Length - 1] = points[0];
                authoredBoundary.points = points;
                var navigationObstacles = new List<Vector2[]>();
                if (_room.obstaclePolygonsPx != null)
                    foreach (var data in _room.obstaclePolygonsPx)
                    {
                        if (data?.points == null || data.points.Length < 3) continue;
                        var obstacle = new GameObject(data.name);
                        obstacle.transform.SetParent(root.transform, false);
                        var polygon = obstacle.AddComponent<PolygonCollider2D>();
                        var footprint = new Vector2[data.points.Length];
                        for (var i = 0; i < footprint.Length; i++) footprint[i] = ToWorld(data.points[i]);
                        polygon.points = footprint;
                        navigationObstacles.Add(footprint);
                    }
                if (_room.id == ChapelPipeNetwork.RoomId)
                    ChapelPipeNetwork.AddBellFootprint(root.transform, ToWorld, navigationObstacles);
                if (IsCombatRoom(CurrentRoom) || _roomInstance.GetComponent<ExpansionRoomArtwork>() != null)
                {
                    var outer = new Vector2[_room.walkablePolygonPx.Length];
                    Array.Copy(points, outer, outer.Length);
                    _roomInstance.AddComponent<RoomNavigation2D>().Configure(outer, navigationObstacles.ToArray());
                }
                if (_room.doors != null)
                    foreach (var door in _room.doors)
                    {
                        if (door?.screenEdgePx == null || door.triggerSizePx == null || door.triggerSizePx.Length != 2) continue;
                        var navigationDoor = IsNavigationDoor(door);
                        var gate = new GameObject(navigationDoor ? "Room navigation exit" : "Front entry gate");
                        gate.transform.SetParent(root.transform, false);
                        gate.transform.position = ToWorld(door.screenEdgePx);
                        var trigger = gate.AddComponent<BoxCollider2D>();
                        trigger.isTrigger = true;
                        trigger.size = new Vector2(door.triggerSizePx[0], door.triggerSizePx[1]) * (_room.artScale > 0 ? _room.artScale : 1f) / 16f;
                        if (navigationDoor) _exitTriggers.Add(trigger);
                    }
                return;
            }
            if (string.IsNullOrEmpty(csv)) throw new InvalidOperationException("Room collision data is missing: " + CurrentRoom);
            var size = _room.logicalSize[0];
            var halfX = size - .35f;
            var halfY = size * .5f - .25f;
            var centerY = (_room.canvasPx[1] * .5f - (_room.originPx[1] + size * 8f)) / 16f;
            var boundary = root.AddComponent<EdgeCollider2D>();
            boundary.points = new[]
            {
                new Vector2(0, centerY + halfY), new Vector2(halfX, centerY),
                new Vector2(0, centerY - halfY), new Vector2(-halfX, centerY),
                new Vector2(0, centerY + halfY)
            };
            var blockedCells = new List<Vector2[]>();
            var rows = csv.Split(new[] {'\r', '\n'}, StringSplitOptions.RemoveEmptyEntries);
            for (var v = 1; v < rows.Length - 1; v++)
            {
                var columns = rows[v].Split(',');
                for (var u = 1; u < columns.Length - 1; u++)
                {
                    if (columns[u].Trim() != "1") continue;
                    // Artwork and metadata place props at the centre of each projected cell.
                    // The old corner position put every obstacle half a tile above its feet.
                    var pixel = new[] { _room.originPx[0] + 16 * (u - v),
                        _room.originPx[1] + 8 * (u + v + 1) };
                    var obstacle = new GameObject("Blocked cell " + u + "," + v);
                    obstacle.transform.SetParent(root.transform, false);
                    obstacle.transform.position = ToWorld(pixel);
                    // A low diamond follows the prop's visible footprint, leaving its
                    // tall sprite free to overlap the player in this projected view.
                    var footprint = obstacle.AddComponent<PolygonCollider2D>();
                    footprint.points = new[]
                    {
                        new Vector2(0, .38f), new Vector2(.9f, 0),
                        new Vector2(0, -.38f), new Vector2(-.9f, 0)
                    };
                    blockedCells.Add(Array.ConvertAll(footprint.points, point => point + (Vector2)obstacle.transform.position));
                }
            }
            if (IsCombatRoom(CurrentRoom))
                _roomInstance.AddComponent<RoomNavigation2D>().Configure(boundary.points, blockedCells.ToArray());
        }

        private static bool IsCombatRoom(string id) => id == "combat" || id == "elite" || id == "boss";

        private void SpawnWave()
        {
            if (_victory) return;
            _wave++;
            var boss = CurrentRoom == "boss";
            var elite = CurrentRoom == "elite";
            var count = _encounter.Waves[_wave - 1];
            var positions = boss ? new List<Vector2> { ToWorld(_room.markers.bishop.screenFootPx) } :
                FindWaveSpawns(count, elite && _wave == 1);
            ArrangeOpeningPatrol(positions);
            var clearPoints = RoomHasMist ? InteractionClearPoints() : null;
            for (var i = 0; i < positions.Count; i++)
            {
                var isElite = elite && _wave == 1 && i == 0;
                var enemy = CreateEncounterEnemy(positions[i],
                    boss ? bossHealth : isElite ? eliteEnemyHealth : normalEnemyHealth,
                    boss ? bishopSprite : isElite ? keeperSprite : drownedSprite, boss, isElite);
                var health = enemy.GetComponent<Health>();
                if (boss) enemy.name = "Drowned Bishop";
                else if (isElite)
                {
                    enemy.name = "金冠执事 · 一阶段";
                    enemy.AddComponent<HarborEnemy>().Configure("gold", _health);
                }
                else
                {
                    var kind = _encounter.EnemyKind(_wave, i);
                    enemy.name = kind switch { "drowned" => "溺名者", "echo" => "雾礁应声者", "mother" => "海德拉产卵母体", _ => "蹼裔幼体" };
                    if (kind == "webbed") WebbedJuvenileAttack.TryAttach(enemy, _health);
                    else enemy.AddComponent<HarborEnemy>().Configure(kind, _health, kind == "mother" ? SpawnDreamMaggot : null);
                }
                RegisterEncounterEnemy(health);
                MistRevealRoomContent.ConfigureEnemy(_roomInstance.transform, health, _health, _wave, i,
                    RoomHasMist, _currentNodeId, clearPoints);
                if (boss)
                {
                    ActiveBoss = enemy.AddComponent<DrownedPortBoss>();
                    ActiveBoss.Initialize(_health);
                    BossTransitions?.Bind(ActiveBoss);
                }
                else if (_wave > 1) EnemyArrivalCue.Begin(enemy);
            }
            if (positions.Count == 0) { AdvanceClearedWave(); return; }
            Say(boss ? "潮蚀主教苏醒了" : _encounter.Name + " · 第 " + _wave + "/" + TotalWaves + " 波", 2.2f, boss || _wave == 1);
        }

        private void ArrangeOpeningPatrol(List<Vector2> positions)
        {
            if (positions.Count != _encounter.Waves[_wave - 1]) return;
            // One representative encounter: melee pressure in front, ranged casters and the mother behind it.
            // All positions already passed the same navigation, arrival-clearance and collision checks.
            var origin = (Vector2)player.transform.position;
            positions.Sort((a, b) => (a - origin).sqrMagnitude.CompareTo((b - origin).sqrMagnitude));
            var sorted = positions.ToArray();
            if (!_encounter.IsOpeningPatrol)
            {
                int near = 0, far = sorted.Length - 1;
                for (int i = 0; i < positions.Count; i++)
                {
                    var kind = _encounter.EnemyKind(_wave, i);
                    positions[i] = kind == "echo" || kind == "mother" ? sorted[far--] : sorted[near++];
                }
                return;
            }
            var order = _wave == 1 ? new[] { 1, 3, 2, 0 } : new[] { 4, 3, 0, 1, 2 };
            for (var i = 0; i < order.Length; i++) positions[i] = sorted[order[i]];
        }

        private List<Vector2> FindWaveSpawns(int count, bool includesElite)
        {
            var random = _encounter.SpawnRandom(_wave);
            var markers = new List<Marker>(_room.markers.enemies ?? Array.Empty<Marker>());
            if (includesElite) markers.Add(_room.markers.elite);
            var anchors = new List<Vector2>();
            foreach (var marker in markers)
                if (marker?.screenFootPx != null) anchors.Add(ToWorld(marker.screenFootPx));
            var result = new List<Vector2>(count);
            if (anchors.Count == 0) return result;
            var nav = _roomInstance.GetComponent<RoomNavigation2D>();
            var playerPosition = (Vector2)player.transform.position;
            var reserved = InteractionClearPoints();
            var colliders = new Collider2D[16];
            var filter = new ContactFilter2D { useTriggers = false };
            var path = new List<Vector2>();
            Physics2D.SyncTransforms();
            for (int slot = 0; slot < count; slot++)
            {
                // Try offsets around authored positions, then widen the search before falling back to the anchors.
                int first = random.Next(anchors.Count);
                for (int attempt = 0; attempt < 84 + anchors.Count; attempt++)
                {
                    var anchor = anchors[(first + attempt) % anchors.Count];
                    float angle = (float)random.NextDouble() * 2 * Mathf.PI;
                    float distance = attempt < 42 ? Mathf.Lerp(.25f, 2.2f, (float)random.NextDouble()) :
                        attempt < 84 ? Mathf.Lerp(1f, 4f, (float)random.NextDouble()) : 0f;
                    var point = anchor + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                    var center = point + Vector2.up * .08f;
                    const float radius = .5f;
                    float playerClearance = attempt < 42 ? 2.4f : 1.35f;
                    if ((point - playerPosition).sqrMagnitude < playerClearance * playerClearance ||
                        result.Exists(other => (other - point).sqrMagnitude < 1.15f * 1.15f) ||
                        Array.Exists(reserved, other => (other - point).sqrMagnitude < .95f * .95f)) continue;
                    if (nav != null && (!nav.IsWalkable(center, radius) ||
                        !nav.TryFindPath(center, playerPosition, radius, path))) continue;
                    if (Physics2D.OverlapCircle(center, radius, filter, colliders) != 0) continue;
                    result.Add(point);
                    break;
                }
            }
            return result;
        }

        private GameObject CreateEncounterEnemy(Vector2 position, int maximum, Sprite sprite, bool boss, bool elite)
        {
            var enemy = Instantiate(enemyTemplate, _roomInstance.transform);
            enemy.transform.position = new Vector3(position.x, position.y, enemyTemplate.transform.position.z);
            if (enemy.TryGetComponent<SpriteRenderer>(out var renderer))
            {
                renderer.sprite = sprite;
                renderer.color = Color.white;
            }
            enemy.SetActive(true);
            enemy.GetComponent<Health>().Initialize(maximum);
            enemy.GetComponent<EnemyChaser>()?.ConfigureSanAwareness(_san, !boss);
            enemy.GetComponent<ContactDamage>()?.SetElite(boss || elite);
            if (boss) enemy.transform.localScale *= 2f;
            return enemy;
        }

        private void RegisterEncounterEnemy(Health health)
        {
            Action handler = () => OnEnemyDied(health);
            _livingEnemies.Add(health, handler);
            health.Died += handler;
            _blessingRuntime?.RegisterEnemy(health);
        }

        private Health SpawnDreamMaggot(HarborEnemy mother, Vector2 position)
        {
            if (_roomInstance == null || mother.transform.parent != _roomInstance.transform ||
                !mother.IsProducing || !_livingEnemies.ContainsKey(mother.GetComponent<Health>())) return null;
            var nav = _roomInstance.GetComponent<RoomNavigation2D>();
            const float radius = .18f;
            for (int i = 0; i < 13; i++)
            {
                float angle = i * Mathf.PI / 3f;
                float distance = i == 0 ? 0 : i <= 6 ? .48f : .84f;
                var candidate = position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                var centre = candidate + Vector2.up * .08f;
                if (nav != null && nav.IsConfigured && !nav.IsWalkable(centre, radius)) continue;
                var colliders = Physics2D.OverlapCircleAll(centre, radius);
                if (Array.Exists(colliders, collider => !collider.isTrigger)) continue;
                var enemy = CreateEncounterEnemy(candidate, Mathf.Max(1, normalEnemyHealth / 3), drownedSprite, false, false);
                enemy.name = "拉莱耶梦蛆";
                enemy.AddComponent<SummonedEnemy>();
                enemy.AddComponent<HarborEnemy>().Configure("dream", _health);
                var health = enemy.GetComponent<Health>();
                RegisterEncounterEnemy(health);
                return health;
            }
            return null;
        }

        private Vector2[] InteractionClearPoints()
        {
            var points = new List<Vector2>();
            // Only authored locations protect a clear area; missing markers do not add a player-relative zone.
            if (_room.markers?.reward?.screenFootPx != null)
                points.Add(ToWorld(_room.markers.reward.screenFootPx));
            if (_room.markers?.sanRestore?.screenFootPx != null)
                points.Add(ToWorld(_room.markers.sanRestore.screenFootPx));
            if (_room.doors != null)
                foreach (var door in _room.doors)
                    if (IsNavigationDoor(door) && door.screenEdgePx != null) points.Add(ToWorld(door.screenEdgePx));
            return points.ToArray();
        }

        private void OnEnemyDied(Health enemy)
        {
            if (!_livingEnemies.TryGetValue(enemy, out var handler)) return;
            if (enemy.TryGetComponent<HarborEnemy>(out var actor) && actor.BeginTransformation()) return;
            enemy.Died -= handler;
            _livingEnemies.Remove(enemy);
            _blessingRuntime?.UnregisterEnemy(enemy);
            enemy.gameObject.SetActive(false);
            if (enemy.TryGetComponent<SummonedEnemy>(out _)) Destroy(enemy.gameObject);
            if (_livingEnemies.Count > 0) return;
            AdvanceClearedWave();
        }

        private void AdvanceClearedWave()
        {
            if (CurrentRoom == "boss") { Narrative?.BossDefeated(); PrepareBlessingReward(); return; }
            if (_wave < TotalWaves) SpawnWave();
            else { Narrative?.CombatCleared(CurrentRoom); PrepareBlessingReward(); }
        }

        private void UnsubscribeEnemies()
        {
            BossTransitions?.Unbind();
            ActiveBoss = null;
            foreach (var pair in _livingEnemies) if (pair.Key != null) pair.Key.Died -= pair.Value;
            _livingEnemies.Clear();
        }

        private bool TryRewardInteraction()
        {
            if (_blessingPresentation || BossDialogueActive) return false;
            if (RoomCleared) return false;
            if (CurrentRoom == "entrance" && _courtyard != null) return false;
            if (CurrentRoom == "entrance" || (IsCombatRoom(CurrentRoom) && ActiveEnemyCount == 0))
                return Vector2.Distance(player.transform.position, RoomInteractionPosition) <= 1.6f && OpenBlessingReward();
            Marker marker = CurrentRoom switch
            {
                "blessing" => _room.markers.reward,
                "rest" => _room.markers.sanRestore,
                "shop" => _room.markers.vendor,
                "treasure" => _room.markers.chest,
                _ => null
            };
            if (marker?.screenFootPx == null || Vector2.Distance(player.transform.position, ToWorld(marker.screenFootPx)) > 1.6f) return false;
            switch (CurrentRoom)
            {
                case "blessing": return OpenBlessingReward();
                case "rest": _health.Heal(8); break;
                case "shop":
                case "treasure": return OpenRoomSupply();
            }
            ClearRoom();
            return true;
        }

        private void ClearRoom()
        {
            if (!_cleared.Add(_currentNodeId)) return;
            ResetBlessingReward();
            Narrative?.RoomCleared(CurrentRoom, _currentNodeId);
            switch (CurrentRoom)
            {
                case "combat": RunCoins += 3; break;
                case "elite": RunCoins += 5; _sanTransactions.EliteKilled(); break;
                case "rest": _sanTransactions.Rested(); break;
                case "boss":
                    _victory = true;
                    _controller.SetControlsEnabled(false);
                    _attack.SetControlsEnabled(false);
                    _input.SwitchToUi();
                    Say("潮蚀主教已被击败", 10f);
                    return;
            }
            Say("房间已完成，靠近出口按 E", 3.5f, true);
        }

        public bool OpenRoomSupply()
        {
            if (SanRecoveryVisit || SanCollapseActive || _supplyProcessing || _blessingPresentation || BossDialogueActive || BossTransitionActive || _room == null || RoomCleared || _health.IsDead || _victory ||
                _choiceOpen || BlessingChoiceOpen || _presentationMenu || SupplyOptions.Count == 0 ||
                Vector2.Distance(player.transform.position, RoomInteractionPosition) > 1.6f) return false;
            _supplyOpen = true;
            RefreshControls();
            ConsumePresentationInput();
            RoomSupplyChanged?.Invoke();
            return true;
        }

        public bool CanChooseSupply(string id)
        {
            if (SanCollapseActive || !_supplyOpen || _supplyProcessing || RoomCleared || _health.IsDead || _victory) return false;
            foreach (var offer in SupplyOptions)
                if (offer.Id == id)
                    return RunCoins >= offer.CoinCost && _san.Current >= offer.SanCost &&
                        (offer.HealthGain == 0 || _health.ExactCurrent < _health.Max) &&
                        (offer.SanGain == 0 || _san.Current < _san.Maximum);
            return false;
        }

        public bool TryChooseSupply(string id)
        {
            if (!CanChooseSupply(id)) return false;
            RoomSupplyOffer selected = null;
            foreach (var offer in SupplyOptions) if (offer.Id == id) { selected = offer; break; }
            _supplyProcessing = true;
            _supplyOpen = false;
            try
            {
                RunCoins += selected.CoinGain - selected.CoinCost;
                if (selected.SanCost > 0) _san.ChangeBy(-selected.SanCost, SanChangeReason.Blessing);
                if (selected.HealthGain > 0) _health.Heal(selected.HealthGain);
                if (selected.SanGain > 0) _san.ChangeBy(selected.SanGain, SanChangeReason.Recovery, SanSource.Sedative);
                ClearRoom();
                Say(selected.Id == "leave" ? "物资留在原处，出口已开启" : "已选择「" + selected.Title + "」，本房物资已结算", 3.5f);
            }
            finally { _supplyProcessing = false; }
            ConsumePresentationInput();
            RefreshControls();
            RoomSupplyChanged?.Invoke();
            return true;
        }

        public void CancelSupply()
        {
            if (!_supplyOpen) return;
            _supplyOpen = false;
            ConsumePresentationInput();
            RefreshControls();
            RoomSupplyChanged?.Invoke();
        }

        private bool IsNavigationDoor(Door door) => door != null &&
            (!string.IsNullOrEmpty(door.to) || (_usesEntryAsExit && !string.IsNullOrEmpty(door.from)));

        private bool IsNearExit()
        {
            if (_exitTriggers.Count > 0)
            {
                foreach (var trigger in _exitTriggers)
                    if (trigger != null && Vector2.Distance(trigger.ClosestPoint(player.transform.position), player.transform.position) <= .3f) return true;
                return false;
            }
            if (_room.doors == null) return false;
            foreach (var door in _room.doors)
                if (IsNavigationDoor(door) && door.screenEdgePx != null &&
                    Vector2.Distance(player.transform.position, ToWorld(door.screenEdgePx)) <= 2.3f)
                    return true;
            return false;
        }

        private void ResetBlessingReward()
        {
            _preparedBlessingReward = null;
            if (_blessingPickup != null)
            {
                _blessingPickup.gameObject.SetActive(false);
                Destroy(_blessingPickup.gameObject);
                _blessingPickup = null;
            }
        }

        private bool PrepareBlessingReward()
        {
            if (_room == null || RoomCleared || _health.IsDead || _victory || _choiceOpen || RoomSupplyOpen) return false;
            var eligible = CurrentRoom == "entrance" || CurrentRoom == "blessing" ||
                (IsCombatRoom(CurrentRoom) && ActiveEnemyCount == 0 && _wave >= TotalWaves);
            if (!eligible) return false;
            var prayer = _currentNodeId == RoomGraph.EntranceId && Narrative != null && !Narrative.IsDebugRun
                ? Narrative.Progress.State.SelectedPrayer : null;
            _preparedBlessingReward = _blessings.PrepareOffer(_currentNodeId, _graph.GetNode(_currentNodeId).RewardSeed, prayer);
            if (_preparedBlessingReward == null)
            {
                ClearRoom();
                if (!_victory) Say("本轮赐福已全部获得，出口已开启", 3.5f);
            }
            else if (_blessingPickup == null)
                _blessingPickup = WorldBlessingPickup.Create(this, _roomInstance.transform, _preparedBlessingReward, RoomInteractionPosition);
            return true;
        }

        public bool OpenBlessingReward()
        {
            if (SanRecoveryVisit || SanCollapseActive || _presentationMenu || _blessingPresentation || BossDialogueActive || BossTransitionActive || (Narrative?.MenuOpen ?? false) ||
                !PrepareBlessingReward()) return false;
            if (_preparedBlessingReward == null) return true;
            _blessings.OpenOffer(_currentNodeId, _preparedBlessingReward.Seed);
            ConsumePresentationInput();
            return true;
        }

        public bool TryChooseBlessing(int index)
        {
            var offer = _blessings?.PendingOffer;
            var confirmed = !SanCollapseActive && !_presentationMenu && !(Narrative?.Presenter?.MenuOpen ?? false) && offer != null && index >= 0 && index < offer.Candidates.Count &&
                _blessings.TryConfirm(offer.RewardId, offer.Candidates[index].Id);
            if (confirmed) _input.SuppressGameplayThisFrame();
            return confirmed;
        }

        public bool TryActivateBlessing(string id)
        {
            if(_victory || SanRecoveryVisit || SanCollapseActive || _presentationMenu || _blessingPresentation || BossDialogueActive || BossTransitionActive || RoomSupplyOpen || _blessingRuntime==null || ! _blessingRuntime.Has(id) || BlessingChoiceOpen || _choiceOpen) return false;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(_debugOpen) return false;
#endif
            if(!_blessingRuntime.TryActivate(id))
            { Say(id=="maw_sacrifice"?"献祭需要10 San，且每房最多3层":"破雾之光本房已使用",2f); return false; }
            Say(id=="maw_sacrifice"?"献祭 · 本房 "+_blessingRuntime.SacrificeStacks+"/3 层":"破雾之光 · 本房显形，回复6 San",2.5f);
            return true;
        }

        private void OnBlessingOfferChanged(BlessingOffer offer)
        {
            RefreshControls();
        }

        private void OnBlessingSelected(BlessingSelection selection)
        {
            if (selection.RewardId != _currentNodeId) return;
            ClearRoom();
            if (!_victory) Say("已获得「" + selection.Definition.Name + "」" +
                (CurrentRoom == "combat" ? " · 打捞铜币 +3" : CurrentRoom == "elite" ? " · 打捞铜币 +5" : ""), 3.5f);
        }

        public bool TryOpenRoomChoice()
        {
            if (SanRecoveryVisit)
            {
                if (SanCollapseActive || _presentationMenu || _health.IsDead || _interruptedRoom == null || (Narrative?.MenuOpen ?? false)) return false;
                _bossVisible = _bossRecoveryOffered = false;
                _choices = new[] { _interruptedRoom.NodeId };
                _choiceOpen = true; RefreshControls(); return true;
            }
            if (SanCollapseActive || _presentationMenu || _blessingPresentation || BossDialogueActive || BossTransitionActive || RoomSupplyOpen || (Narrative?.Presenter?.MenuOpen ?? false) || _room == null || !RoomCleared || _health.IsDead || _victory || BlessingChoiceOpen) return false;
            if (_choiceOpen) return true;
            // Reserve the one recovery until the player commits to the Boss. Opening a menu or
            // continuing deeper must never spend the only guaranteed exit from the floor.
            _bossRecoveryOffered = ClearedNormalRooms >= BossEntryPolicy.MinimumClearedRooms && _san.Current < 40 &&
                _san.Maximum >= 40 && !_fallbackUsed && !_graph.HasReachableUnusedRest(_currentNodeId, _cleared);
            var node = _graph.GetNode(_currentNodeId);
            _bossVisible = (BossEntryPolicy.Capture(ClearedNormalRooms, () => _san.Current).CanEnter || _bossRecoveryOffered) && node.Kind != RoomKind.Entrance;
            var choices = new List<string>();
            // Leaving a room is final: only uncleared successors remain selectable.
            foreach (var neighbor in node.Neighbors)
            {
                var next = _graph.GetNode(neighbor);
                if (next.Kind == RoomKind.Boss || next.Depth <= node.Depth || _cleared.Contains(neighbor)) continue;
                choices.Add(neighbor);
            }
            if (_bossVisible) choices.Add(RoomGraph.BossId);
            _choices = choices.ToArray();
            _choiceOpen = true;
            RefreshControls();
            return true;
        }

        private void CloseChoice()
        {
            _choiceOpen = false;
            _bossRecoveryOffered = false;
            RefreshControls();
        }

        public void CancelRoomChoice() => CloseChoice();
        public string ChoiceName(string nodeId)
        {
            if (SanRecoveryVisit && _interruptedRoom?.NodeId == nodeId) return "返回中断处 · " + _interruptedRoom.Data.name;
            var name = RoomName(nodeId);
            if (_graph.GetNode(nodeId).Depth == 5)
            {
                var kind = _graph.GetNode(nodeId).Kind;
                name += kind == RoomKind.Combat || kind == RoomKind.Elite ? " · 高风险战斗" : " · 补给路线";
            }
            if (nodeId == RoomGraph.BossId && _bossRecoveryOffered) name += " · 回稳至40后挑战";
            if (Narrative?.HasRouteIntelFor(runSeed) != true) return name;
            var node = _graph.GetNode(nodeId);
            var successors = new List<string>();
            foreach (var id in node.Neighbors)
                if (_graph.GetNode(id).Depth > node.Depth && !_cleared.Contains(id)) successors.Add(RoomName(id));
            return name + (successors.Count > 0 ? "  ·  后续：" + string.Join(" / ", successors) : "  ·  路线终点");
        }
        public void RestartRun() { if (Narrative != null) Narrative.RequestReturnHome(); else StartSeededRun(runSeed); }

        public bool BeginPostVictoryInvestigation()
        {
            if (!_victory || PostVictoryInvestigation || InHome || CurrentRoom != "boss" || !RoomCleared ||
                _health == null || _health.IsDead || SanCollapseActive || _blessingPresentation || BossDialogueActive || BossTransitionActive || BlessingChoiceOpen ||
                _presentationMenu || RoomSupplyOpen || (Narrative?.MenuOpen ?? false)) return false;
            PostVictoryInvestigation = true;
            ConsumePresentationInput();
            RefreshControls();
            return true;
        }
        public void ConsumePresentationInput()
        {
            _presentationInputFrame = Time.frameCount;
            _input.SuppressGameplayThisFrame();
        }
        public void SetPresentationMenu(bool open)
        {
            _presentationMenu = open;
            RefreshControls();
        }

        public void SetBlessingPresentation(bool active)
        {
            _blessingPresentation = active;
            RefreshControls();
            if (active) ConsumePresentationInput();
        }

        public void RefreshNarrativeControls() => RefreshControls();

        public Transform PrepareHomeWorld()
        {
            DiscardInterruptedRoom(); SanRecoveryVisit = false;
            SanCollapseActive = false; _sanCollapseStarted = false;
            _blessingPresentation = false;
            ResetBlessingReward();
            CancelSupply();
            _blessings?.CancelPending();
            UnbindBlessings();
            UnsubscribeEnemies();
            _choiceOpen = false;
            _choices = Array.Empty<string>();
            _exitTriggers.Clear();
            if (_roomInstance != null) { _roomInstance.SetActive(false); Destroy(_roomInstance); }
            StartCoroutine(BishopResources.UnloadAfterRoomChange());
            _roomInstance = new GameObject(HomeTitle + " · 海员检疫站");
            _room = null; _currentNodeId = null; CurrentRoomMetadata = null; _courtyard = null;
            _wave = 0; _encounter = null; RunCoins = 0; _victory = false; PostVictoryInvestigation = false; _presentationMenu = false; _coverArtwork = false;
            Prosthetics?.Unbind();
            _health.Initialize(_health.BaseMaximum);
            var maximum = Narrative != null ? Narrative.Progress.NextRunSanMaximum : 100;
            _san.Initialize(maximum, maximum);
            _controller.ResetForRun(); _attack.ResetForRun();
            _blessingRuntime?.Bind(null, runSeed);
            _blessings = new BlessingService(BlessingCatalog.LoadDefault(), _san);
            foreach (var visual in player.GetComponentsInChildren<CA01CharacterVisual>()) visual.ResetPreview();
            RefreshControls();
            return _roomInstance.transform;
        }

        public string DisplayGodName(BlessingGod god) => Narrative != null ? Narrative.DisplayGodName(god) : BlessingCatalog.GodName(god);

        private void RefreshControls()
        {
            var paused = SanCollapseActive || _presentationMenu || _blessingPresentation || BossDialogueActive || BossTransitionActive || RoomSupplyOpen || _choiceOpen || BlessingChoiceOpen || (Narrative?.MenuOpen ?? false) || (Narrative?.MovieSequenceActive ?? false);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            paused |= _debugOpen;
#endif
            Time.timeScale = paused ? 0 : 1;
            if (_controller == null || _health == null) return;
            var gameplay = !paused && !_health.IsDead && (!_victory || PostVictoryInvestigation) && !(Narrative?.Travelling ?? false);
            _controller.SetControlsEnabled(gameplay);
            _attack.SetControlsEnabled(gameplay && !InHome && !SanRecoveryVisit && !_victory);
            if (gameplay) _input.SwitchToGameplay(); else _input.SwitchToUi();
        }

        private void Choose(int index)
        {
            if (!_choiceOpen || index < 0 || index >= _choices.Length) return;
            RequestTravelTo(_choices[index]);
        }

        public bool RequestTravelTo(string nodeId)
        {
            if ((Narrative?.Travelling ?? false) || !CanTravelTo(nodeId)) return false;
            if (Narrative?.PresentRoomTravel(nodeId) == true) return true;
            return TryTravelTo(nodeId);
        }

        internal void PreloadTravelEnemyTextures(string nodeId)
        {
            if (SanRecoveryVisit || !CanTravelTo(nodeId) || _graph.GetNode(nodeId).Kind != RoomKind.Combat) return;
            // Ordinary first waves alternate drowned and echo, with a webbed juvenile in the final slot.
            HarborEnemyFrames.PreloadTexture("drowned");
            HarborEnemyFrames.PreloadTexture("echo");
            HarborEnemyFrames.PreloadTexture("webbed");
        }

        public bool TryTravelTo(string nodeId)
        {
            if (!CanTravelTo(nodeId)) return false;
            if (SanRecoveryVisit) return _interruptedRoom?.NodeId == nodeId && ResumeInterruptedRoom();
            if (nodeId == RoomGraph.BossId && _san.Current < 40)
            {
                if (!_bossRecoveryOffered || _fallbackUsed) return false;
                _fallbackUsed = true;
                _sanTransactions.FallbackToBossThreshold();
                if (_san.Current < 40) return false;
            }
            EnterRoom(nodeId);
            _input.SuppressGameplayThisFrame();
            return true;
        }
        private bool CanTravelTo(string nodeId)
        {
            if (_victory || SanCollapseActive || _presentationMenu || _blessingPresentation || BossDialogueActive || BossTransitionActive ||
                (Narrative?.Presenter?.MenuOpen ?? false) || !_choiceOpen || _health.IsDead || Array.IndexOf(_choices, nodeId) < 0) return false;
            if (SanRecoveryVisit) return _interruptedRoom?.NodeId == nodeId;
            if (_cleared.Contains(nodeId) || _graph.GetNode(nodeId).Depth <= _graph.GetNode(_currentNodeId).Depth) return false;
            return nodeId != RoomGraph.BossId || _san.Current >= 40 || (_bossRecoveryOffered && !_fallbackUsed);
        }

        private void OnPlayerDied()
        {
            SanCollapseActive = false; _sanCollapseStarted = false;
            _blessingPresentation = false;
            ResetBlessingReward();
            CancelSupply();
            Narrative?.PlayerDied();
            _blessings.CancelPending();
            CloseChoice();
            _controller.SetControlsEnabled(false);
            _attack.SetControlsEnabled(false);
            _input.SwitchToUi();
        }

        private void Restart()
        {
            RestartRun();
        }

        private void Say(string message, float seconds, bool duplicatesRoomHud = false)
        {
            NoticeDuplicatesRoomHud = duplicatesRoomHud;
            _notice = message;
            _noticeUntil = Time.unscaledTime + seconds;
        }

        public void ShowNotice(string message, float seconds = 3f) => Say(message, seconds);

        private void OnGUI()
        {
            if (_room == null || _health == null) return;
            if (_runtimeHud != null && _runtimeHud.Ready && _runtimeHud.isActiveAndEnabled)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (_debugOpen)
                {
                    var debugScale = CrispHud.Begin();
                    DrawDebugPanel(Screen.width / debugScale, 16, 18);
                    CrispHud.End();
                }
#endif
                return;
            }
            if (_hudTitleStyle == null)
            {
                _hudTitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
                _hudTitleStyle.normal.textColor = new Color(.94f, .79f, .49f);
                _hudValueStyle = new GUIStyle(GUI.skin.label) { fontSize = 20 };
                _hudValueStyle.normal.textColor = new Color(.94f, .92f, .85f);
                _hudMutedStyle = new GUIStyle(GUI.skin.label) { fontSize = 16 };
                _hudMutedStyle.normal.textColor = new Color(.8f, .84f, .82f);
                _hintStyle = new GUIStyle(_hudValueStyle) { alignment = TextAnchor.MiddleCenter };
                _cardDescriptionStyle = new GUIStyle(_hudMutedStyle) { wordWrap = true };
                _noticeStyle = new GUIStyle(_cardDescriptionStyle) { alignment = TextAnchor.MiddleCenter };
            }
            var scale = CrispHud.Begin();
            var viewWidth = Screen.width / scale;
            var viewHeight = Screen.height / scale;
            var safe = Screen.safeArea;
            var left = safe.xMin / scale + 18f;
            var top = (Screen.height - safe.yMax) / scale + 16f;
            var right = (Screen.width - safe.xMax) / scale + 18f;
            var bottom = safe.yMin / scale + 16f;
            var hudWidth = Mathf.Min(340f, viewWidth - left - right);
            CrispHud.Box(new Rect(left, top, hudWidth, 142f), GUIContent.none);
            CrispHud.Label(new Rect(left + 14f, top + 7f, hudWidth - 28f, 23f), "潮蚀教区 · " + _room.name, _hudTitleStyle);
            CrispHud.Label(new Rect(left + 14f, top + 34f, hudWidth - 28f, 23f),
                "HP " + _health.Current + "/" + _health.Max + "    San " + _san.Current + "/" + _san.Maximum, _hudValueStyle);
            CrispHud.Bar(new Rect(left + 14f, top + 63f, (hudWidth - 36f) * .5f, 5f), _health.ExactCurrent / _health.Max, new Color(.7f, .32f, .28f));
            CrispHud.Bar(new Rect(left + 22f + (hudWidth - 36f) * .5f, top + 63f, (hudWidth - 36f) * .5f, 5f), (float)_san.Current / _san.Maximum, new Color(.35f, .64f, .56f));
            CrispHud.Label(new Rect(left + 14f, top + 78f, hudWidth - 28f, 24f), RoomCleared ? "出口已开启 · 靠近按 E" : IsCombatRoom(CurrentRoom) ?
                "第 " + _wave + " 波 · 敌人 " + ActiveEnemyCount : "调查房间内的地点", _hudMutedStyle);
            var dashStatus=$"冲刺 {_controller.DashCharges}/{_controller.MaxDashCharges}";
            if (_controller.DashRechargeRemaining>0) dashStatus+=$" · {_controller.DashRechargeRemaining:0.0}s";
            var skillStatus=_attack.IsCharging?$"蓄力 {_attack.ChargeProgress:P0}":_attack.SkillCooldownRemaining>0?$"Q {_attack.SkillCooldownRemaining:0.0}s":"Q 就绪";
            CrispHud.Label(new Rect(left+14f,top+108f,hudWidth-28f,24f),dashStatus+"    "+skillStatus,_hudMutedStyle);

            if (_health.IsDead || (_victory && !PostVictoryInvestigation && !_blessingPresentation))
            {
                var title = _victory ? "潮蚀主教已被击败 · 通关" : "CA-01 倒下了";
                CrispHud.Box(new Rect(viewWidth / 2f - 200, viewHeight / 2f - 55, 400, _victory ? 160 : 110), title);
                if (CrispHud.Button(new Rect(viewWidth / 2f - 85, viewHeight / 2f - 3, 170, 38), Narrative != null ? "R · 回“家”" : "R · 重新开始")) Restart();
                if (_victory && CrispHud.Button(new Rect(viewWidth / 2f - 85, viewHeight / 2f + 43, 170, 38), "调查遗留物")) BeginPostVictoryInvestigation();
            }
            else if (_choiceOpen)
            {
                var w = Mathf.Min(380f, viewWidth - left - right);
                var h = 95f + _choices.Length * 48f;
                var x = viewWidth / 2f - w / 2f;
                var y = viewHeight / 2f - h / 2f;
                CrispHud.Box(new Rect(x, y, w, h), "选择下一间房 · Esc 返回");
                for (var i = 0; i < _choices.Length; i++)
                    if (CrispHud.Button(new Rect(x + 26, y + 44 + 48 * i, w - 52, 38), (i + 1) + " · " + RoomName(_choices[i]))) Choose(i);
            }
            else
            {
                var controlsWidth = Mathf.Min(520f, viewWidth - left - right);
                var controlsY = viewHeight - bottom - 33f;
                CrispHud.Box(new Rect(left, controlsY, controlsWidth, 33f), GUIContent.none);
                CrispHud.Label(new Rect(left + 11f, controlsY + 6f, controlsWidth - 22f, 22f),
                    "WASD移动 · 按住J/左键连击 · 空格冲刺 · Q蓄力", _hudMutedStyle);
                var hint = RoomCleared ? IsNearExit() ? "E · 选择下一间房" : "前往出口" :
                    CurrentRoom == "entrance" ? "靠近中央祭印 · E 调查" :
                    (IsCombatRoom(CurrentRoom) && ActiveEnemyCount == 0) ? "E · 领取赐福" :
                    IsCombatRoom(CurrentRoom) ? "" : "靠近发光地点并按 E";
                if (_courtyard != null && !string.IsNullOrEmpty(_courtyard.InteractionHint)) hint = _courtyard.InteractionHint;
                var hintWidth = Mathf.Min(340f, viewWidth - left - right);
                var hintX = viewWidth / 2f - hintWidth / 2f;
                var hintY = viewHeight - bottom - 48f;
                if (hintX < left + controlsWidth + 12f) hintY = controlsY - 54f;
                if (!string.IsNullOrEmpty(hint))
                {
                    CrispHud.Box(new Rect(hintX, hintY, hintWidth, 42f), GUIContent.none);
                    CrispHud.Label(new Rect(hintX + 8f, hintY + 6f, hintWidth - 16f, 30f), hint, _hintStyle);
                }
            }
            if (Time.unscaledTime < _noticeUntil)
            {
                var noticeWidth = Mathf.Min(660f, viewWidth - left - right);
                var noticeY=_controller.ControlsEnabled ? Mathf.Max(top+146f,viewHeight-bottom-176f) : top+(_blessings.Owned.Count>0?266f:146f);
                CrispHud.Box(new Rect((viewWidth - noticeWidth) * .5f, noticeY, noticeWidth, 66f), GUIContent.none);
                CrispHud.Label(new Rect((viewWidth - noticeWidth) * .5f + 12f, noticeY+7f, noticeWidth - 24f, 52f), _notice, _noticeStyle);
            }
            if (_blessings.Owned.Count > 0)
            {
                var held = "赐福 " + _blessings.Owned.Count + " 项 · ";
                for (var i = 0; i < _blessings.HeldGods.Count; i++)
                    held += (i == 0 ? "" : " / ") + DisplayGodName(_blessings.HeldGods[i]);
                CrispHud.Label(new Rect(left + 14f, top + 147f, Mathf.Min(430f, viewWidth - left - right), 24f), held, _hudMutedStyle);
                DrawBlessingActions(left,top+173f,Mathf.Min(360f,viewWidth-left-right));
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_debugOpen) DrawDebugPanel(viewWidth, top, right);
#endif
            CrispHud.End();
        }

        private void DrawBlessingActions(float left,float y,float width)
        {
            if(_blessingRuntime==null) return;
            var status="";
            if(_blessingRuntime.Shield>0) status="护盾 "+_blessingRuntime.Shield.ToString("0.#");
            if(_blessingRuntime.IsHidden) status+=" · 潜行";
            if(_blessingRuntime.DashDefenseActive) status+=" · 闪避减伤";
            if(_blessingRuntime.NextCriticalReady) status+=" · 下击必暴击";
            if(status.Length>0)
            { CrispHud.Label(new Rect(left+14,y,width-28,38),status.Trim(' ','·'),_cardDescriptionStyle); y+=39; }
            if(_blessingRuntime.Has("sun_break_mist"))
            {
                var enabled=GUI.enabled;
                GUI.enabled=enabled && !BlessingChoiceOpen && !_choiceOpen && _controller.ControlsEnabled && !_blessingRuntime.RoomRevealed;
                bool pressed=CrispHud.Button(new Rect(left,y,width,29),_blessingRuntime.RoomRevealed?"Z · 破雾之光 · 本房已用":"Z · 破雾之光 · 显形并回复6 San");
                GUI.enabled=enabled; if(pressed) TryActivateBlessing("sun_break_mist"); y+=34;
            }
            if(_blessingRuntime.Has("maw_sacrifice"))
            {
                var enabled=GUI.enabled;
                GUI.enabled=enabled && !BlessingChoiceOpen && !_choiceOpen && _controller.ControlsEnabled && _san.Current>=10 && _blessingRuntime.SacrificeStacks<3;
                bool pressed=CrispHud.Button(new Rect(left,y,width,29),"X · 献祭 · 10 San · 本房 "+_blessingRuntime.SacrificeStacks+"/3 层");
                GUI.enabled=enabled; if(pressed) TryActivateBlessing("maw_sacrifice");
            }
        }

        private string RoomName(string id)
        {
            var node = _graph.GetNode(id);
            var template = CampaignRoomCatalog.ResolveArtworkId(_graph, node);
            var name = _roomIndices.TryGetValue(template, out var index) ?
                JsonUtility.FromJson<RoomData>(roomMetadata[index].text).name : template;
            return name;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public void DebugPrepareBossBoundary(int san)
        {
            if (!StartSeededRun(runSeed, true)) return;
            _blessings.CancelPending();
            _cleared.Add(RoomGraph.EntranceId);
            for (var i = 0; i < 3; i++) _cleared.Add(_graph.MainPath[i]);
            EnterRoom(_graph.MainPath[2]);
            _san.Initialize(100, san);
            TryOpenRoomChoice();
        }

        public void DebugDefeatEncounter()
        {
            Narrative?.SuppressDebugProgress();
            BossTransitions?.Unbind();
            for (var wave = 0; wave < 3 && _livingEnemies.Count > 0; wave++)
                foreach (var enemy in new List<Health>(_livingEnemies.Keys))
                {
                    enemy.GetComponent<HarborEnemy>()?.FinishTransformationForDebugClear();
                    enemy.ApplyDamage(int.MaxValue);
                    if (enemy.GetComponent<HarborEnemy>()?.IsTransforming == true)
                    {
                        enemy.GetComponent<HarborEnemy>().FinishTransformationForDebugClear();
                        enemy.ApplyDamage(int.MaxValue);
                    }
                }
        }

        private void DrawDebugPanel(float viewWidth, float top, float right)
        {
            var x = viewWidth - right - 280f;
            CrispHud.Box(new Rect(x, top, 280f, 280f), "联调工具 · F8关闭");
            CrispHud.Label(new Rect(x + 12, top + 28, 256, 22), "地图 seed（同值可复现）");
            _debugSeedText = CrispHud.TextField(new Rect(x + 12, top + 54, 160, 26), _debugSeedText);
            if (CrispHud.Button(new Rect(x + 180, top + 54, 86, 26), "重开") && int.TryParse(_debugSeedText, out var seed)) StartSeededRun(seed, true);
            if (CrispHud.Button(new Rect(x + 12, top + 90, 254, 28), "第三房结算 · San=39")) DebugPrepareBossBoundary(39);
            if (CrispHud.Button(new Rect(x + 12, top + 126, 254, 28), "第三房结算 · San=40")) DebugPrepareBossBoundary(40);
            if (CrispHud.Button(new Rect(x + 12, top + 162, 254, 28), "击败当前遭遇（测试用）")) DebugDefeatEncounter();
            if (CrispHud.Button(new Rect(x + 12, top + 198, 78, 28), "燧日演示")) _blessingEffects?.PreviewGod(BlessingGod.KindledSun);
            if (CrispHud.Button(new Rect(x + 100, top + 198, 78, 28), "缄夜演示")) _blessingEffects?.PreviewGod(BlessingGod.MutedNight);
            if (CrispHud.Button(new Rect(x + 188, top + 198, 78, 28), "噬渊演示")) _blessingEffects?.PreviewGod(BlessingGod.DevouringMaw);
            CrispHud.Label(new Rect(x + 12, top + 242, 254, 22), "节点：" + _currentNodeId + " / 已清 " + ClearedNormalRooms);
        }
#endif
    }
}
