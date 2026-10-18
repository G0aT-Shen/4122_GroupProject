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

namespace Whisper.Levels
{
    /// <summary>Seeded floor graph rendered with the eight exported room templates and markers.</summary>
    public sealed class DrownedPortCampaign : MonoBehaviour
    {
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
        private GameObject _roomInstance;
        private Health _health;
        private SanState _san;
        private SanTransactions _sanTransactions;
        private RoomGraph _graph;
        private string _currentNodeId;
        private BlessingService _blessings;
        private PlayerController _controller;
        private PlayerAttack _attack;
        private PrototypeInput _input;
        private int _wave;
        private bool _choiceOpen, _bossVisible, _victory, _fallbackUsed;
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
        public HarborSoundscape Soundscape { get; private set; }
        public CampaignMusic Music { get; private set; }
        public DrownedPortBoss ActiveBoss { get; private set; }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private bool _debugOpen;
        private string _debugSeedText = "20261005";
#endif

        public string CurrentRoom => _room?.id;
        public string CurrentNodeId => _currentNodeId;
        public RoomGraph Graph => _graph;
        public BlessingService Blessings => _blessings;
        public Health PlayerHealth => _health;
        public SanState PlayerSan => _san;
        public PrototypeInput PlayerInput => _input;
        public bool RoomChoiceOpen => _choiceOpen;
        public string RoomTitle => _room?.name ?? "";
        public int Wave => _wave;
        public string Notice => Time.unscaledTime < _noticeUntil ? _notice : "";
        public string InteractionHint => _courtyard != null && !string.IsNullOrEmpty(_courtyard.InteractionHint)
            ? _courtyard.InteractionHint : RoomCleared ? "靠近后门按 E 选择下一间房" :
                IsCombatRoom(_room?.id) ? "击败所有敌人，领取战后赐福" : "靠近房间地点按 E 调查";
        private CampaignHudController _runtimeHud;
        private bool _presentationMenu;
        private int _presentationInputFrame = -1;
        public bool PresentationMenuOpen => _presentationMenu;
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
            if (player == null || enemyTemplate == null || roomCamera == null || roomPrefabs == null || roomMetadata == null || collisionCsv == null ||
                roomPrefabs.Length != roomMetadata.Length || roomPrefabs.Length != collisionCsv.Length || roomPrefabs.Length != 8)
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
        }

        private void Start()
        {
            if (!enabled) return;
            _blessingRuntime=player.GetComponent<BlessingCombatRuntime>();
            if(_blessingRuntime==null) _blessingRuntime=player.AddComponent<BlessingCombatRuntime>();
            _blessingEffects = player.GetComponent<FreeBlessingEffects>();
            if (_blessingEffects == null) _blessingEffects = player.AddComponent<FreeBlessingEffects>();
            StartSeededRun(runSeed);
            Soundscape = HarborSoundscape.Install(this);
            Music = CampaignMusic.Install(this);
            _runtimeHud = CampaignHudController.Install(this);
        }

        public void StartSeededRun(int seed)
        {
            if (_san == null || _health == null) throw new InvalidOperationException("Campaign is not initialized.");
            UnbindBlessings();
            _blessings = new BlessingService(BlessingCatalog.LoadDefault(), _san);
            _blessings.OfferChanged += OnBlessingOfferChanged;
            _blessings.SelectionConfirmed += OnBlessingSelected;
            _blessingRuntime?.Bind(_blessings,seed);
            _blessingEffects?.Bind(_blessings);
            _graph = RoomGraphGenerator.Generate(seed);
            runSeed = seed;
            _cleared.Clear();
            _victory = false; _fallbackUsed = false;
            _presentationMenu = false;
            _health.Initialize(_health.Max);
            _san.Initialize(100, 100);
            _controller.ResetForRun();
            _attack.ResetForRun();
            foreach (var visual in player.GetComponentsInChildren<CA01CharacterVisual>()) visual.ResetPreview();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _debugSeedText = seed.ToString(System.Globalization.CultureInfo.InvariantCulture);
#endif
            EnterRoom(RoomGraph.EntranceId);
            RunStarted?.Invoke();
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
            Time.timeScale = 1;
            if (_health != null) _health.Died -= OnPlayerDied;
            UnbindBlessings();
            UnsubscribeEnemies();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || _room == null) return;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Pressed(keyboard.f8Key, 12)) { _debugOpen = !_debugOpen; RefreshControls(); }
            if (_debugOpen) return;
#endif
            var interact = Pressed(keyboard.eKey, 0);
            var restart = Pressed(keyboard.rKey, 1);
            var cancel = Pressed(keyboard.escapeKey, 2);
            var numberPressed = -1;
            for (var i = 0; i < 9; i++)
                if (Pressed(keyboard[(Key)((int)Key.Digit1 + i)], 3 + i)) numberPressed = i;
            if (_presentationMenu || _presentationInputFrame == Time.frameCount) return;
            if (_health.IsDead || _victory)
            {
                if (restart) Restart();
                return;
            }
            if (BlessingChoiceOpen)
            {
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
            if(keyboard.zKey.wasPressedThisFrame) TryActivateBlessing("sun_break_mist");
            if(keyboard.xKey.wasPressedThisFrame) TryActivateBlessing("maw_sacrifice");
            if (!interact) return;
            if (_courtyard != null && _courtyard.TryInteract()) return;
            if (!RoomCleared && TryRewardInteraction()) return;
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
            _blessings.CancelPending();
            CloseChoice();
            UnsubscribeEnemies();
            _exitTriggers.Clear();
            if (_roomInstance != null)
            {
                _roomInstance.SetActive(false);
                Destroy(_roomInstance);
            }
            var node = _graph.GetNode(id);
            _currentNodeId = id;
            var templateId = RoomGraph.TemplateId(node.Kind);
            if (!_roomIndices.TryGetValue(templateId, out var index)) throw new ArgumentException("Unknown room template " + templateId);
            _room = JsonUtility.FromJson<RoomData>(roomMetadata[index].text);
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
            player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            _blessingRuntime?.BeginRoom(id,_roomInstance.transform);
            var combatArtwork = _roomInstance.GetComponent<CombatRoomArtwork>();
            combatArtwork?.BindPlayer(player.transform, this);
            _coverArtwork = node.Kind == RoomKind.Entrance || combatArtwork != null;
            roomCamera.rect = new Rect(0f, 0f, 1f, 1f);
            roomCamera.transform.position = new Vector3(0f, 0f, roomCamera.transform.position.z);
            if (_coverArtwork)
            {
                _artBounds = combatArtwork != null ? combatArtwork.ArtworkBounds :
                    _roomInstance.TryGetComponent<EntranceRoomArtwork>(out var artwork)
                    ? artwork.ArtworkBounds
                    : _roomInstance.transform.Find("ground").GetComponent<SpriteRenderer>().bounds;
                FrameArtwork(true);
            }
            else roomCamera.orthographicSize = _room.canvasPx[1] / 32f + 1.25f;
            _wave = 0;
            _notice = "";
            RefreshControls();
            if (!RoomCleared && node.Kind == RoomKind.Entrance) OpenBlessingReward();
            else if (!RoomCleared && IsCombatRoom(templateId)) SpawnWave();
        }

        private void LateUpdate()
        {
            if (_coverArtwork && _roomInstance != null) FrameArtwork(false);
        }

        private void FrameArtwork(bool snap)
        {
            // Cover the actual sprite, including after a window resize.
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
                    }
                if (_room.doors != null)
                    foreach (var door in _room.doors)
                    {
                        if (door?.screenEdgePx == null || door.triggerSizePx == null || door.triggerSizePx.Length != 2) continue;
                        var gate = new GameObject(string.IsNullOrEmpty(door.to) ? "Front entry gate" : "Back exit to " + door.to);
                        gate.transform.SetParent(root.transform, false);
                        gate.transform.position = ToWorld(door.screenEdgePx);
                        var trigger = gate.AddComponent<BoxCollider2D>();
                        trigger.isTrigger = true;
                        trigger.size = new Vector2(door.triggerSizePx[0], door.triggerSizePx[1]) * _room.artScale / 16f;
                        if (!string.IsNullOrEmpty(door.to)) _exitTriggers.Add(trigger);
                    }
                return;
            }
            if (string.IsNullOrEmpty(csv)) throw new InvalidOperationException("Room collision data is missing: " + _room.id);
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
                }
            }
        }

        private static bool IsCombatRoom(string id) => id == "combat" || id == "elite" || id == "boss";

        private void SpawnWave()
        {
            _wave++;
            var boss = _room.id == "boss";
            var elite = _room.id == "elite";
            var count = boss ? 1 : elite ? (_wave == 1 ? 3 : 4) : (_wave == 1 ? 3 : 4);
            var markers = _room.markers.enemies;
            for (var i = 0; i < count; i++)
            {
                var enemy = Instantiate(enemyTemplate, _roomInstance.transform);
                enemy.name = boss ? "Drowned Bishop" : elite && _wave == 1 && i == 0 ? "Bell Keeper" : "Drowned " + _wave + "-" + (i + 1);
                var marker = boss ? _room.markers.bishop : elite && _wave == 1 && i == 0
                    ? _room.markers.elite : markers[i % markers.Length];
                enemy.transform.position = ToWorld(marker.screenFootPx);
                var appearance = enemy.GetComponent<SpriteRenderer>();
                if (appearance != null)
                {
                    appearance.sprite = boss ? bishopSprite : elite && _wave == 1 && i == 0 ? keeperSprite : drownedSprite;
                    appearance.color = Color.white;
                }
                enemy.SetActive(true);
                var health = enemy.GetComponent<Health>();
                health.Initialize(boss ? bossHealth : elite && _wave == 1 && i == 0 ? eliteEnemyHealth : normalEnemyHealth);
                if (boss || elite && _wave == 1 && i == 0) enemy.transform.localScale *= boss ? 2f : 1.45f;
                var contact = enemy.GetComponent<ContactDamage>();
                if (contact != null) contact.SetElite(boss || elite && _wave == 1 && i == 0);
                Action handler = () => OnEnemyDied(health);
                _livingEnemies.Add(health, handler);
                health.Died += handler;
                _blessingRuntime?.RegisterEnemy(health);
                if (boss)
                {
                    ActiveBoss = enemy.AddComponent<DrownedPortBoss>();
                    ActiveBoss.Initialize(_health);
                }
            }
            Say(boss ? "潮蚀主教苏醒了" : "第 " + _wave + " 波敌人来袭", 2.2f);
        }

        private void OnEnemyDied(Health enemy)
        {
            if (!_livingEnemies.TryGetValue(enemy, out var handler)) return;
            enemy.Died -= handler;
            _livingEnemies.Remove(enemy);
            enemy.gameObject.SetActive(false);
            if (_livingEnemies.Count > 0) return;
            if (_room.id == "boss") { OpenBlessingReward(); return; }
            if (_wave < 2) SpawnWave();
            else OpenBlessingReward();
        }

        private void UnsubscribeEnemies()
        {
            ActiveBoss = null;
            foreach (var pair in _livingEnemies) if (pair.Key != null) pair.Key.Died -= pair.Value;
            _livingEnemies.Clear();
        }

        private bool TryRewardInteraction()
        {
            if (_room.id == "entrance" && _courtyard != null) return false;
            if (_room.id == "entrance" || (IsCombatRoom(_room.id) && ActiveEnemyCount == 0)) return OpenBlessingReward();
            Marker marker = _room.id switch
            {
                "blessing" => _room.markers.reward,
                "rest" => _room.markers.sanRestore,
                "shop" => _room.markers.vendor,
                "treasure" => _room.markers.chest,
                _ => null
            };
            if (marker?.screenFootPx == null || Vector2.Distance(player.transform.position, ToWorld(marker.screenFootPx)) > 1.6f) return false;
            switch (_room.id)
            {
                case "blessing": return OpenBlessingReward();
                case "rest": _health.Heal(8); break;
                case "shop": _health.Heal(4); break;
                case "treasure": _health.Heal(6); break;
            }
            ClearRoom();
            return true;
        }

        private void ClearRoom()
        {
            if (!_cleared.Add(_currentNodeId)) return;
            switch (_room.id)
            {
                case "elite": _sanTransactions.EliteKilled(); break;
                case "rest": _sanTransactions.Rested(); break;
                case "boss":
                    _victory = true;
                    _controller.SetControlsEnabled(false);
                    _attack.SetControlsEnabled(false);
                    _input.SwitchToUi();
                    Say("潮蚀主教已被击败", 10f);
                    return;
            }
            Say("房间已完成，靠近后门按 E", 3.5f);
        }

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
                if (!string.IsNullOrEmpty(door.to) && door.screenEdgePx != null &&
                    Vector2.Distance(player.transform.position, ToWorld(door.screenEdgePx)) <= 2.3f)
                    return true;
            return false;
        }

        public bool OpenBlessingReward()
        {
            if (_room == null || RoomCleared || _health.IsDead || _victory || _choiceOpen) return false;
            var eligible = _room.id == "entrance" || _room.id == "blessing" ||
                (IsCombatRoom(_room.id) && ActiveEnemyCount == 0 && _wave >= (_room.id == "boss" ? 1 : 2));
            if (!eligible) return false;
            if (_blessings.OpenOffer(_currentNodeId, _graph.GetNode(_currentNodeId).RewardSeed) == null)
            {
                ClearRoom();
                if (!_victory) Say("本轮赐福已全部获得，后门已开启", 3.5f);
            }
            return true;
        }

        public bool TryChooseBlessing(int index)
        {
            var offer = _blessings?.PendingOffer;
            var confirmed = !_presentationMenu && offer != null && index >= 0 && index < offer.Candidates.Count &&
                _blessings.TryConfirm(offer.RewardId, offer.Candidates[index].Id);
            if (confirmed) _input.SuppressGameplayThisFrame();
            return confirmed;
        }

        public bool TryActivateBlessing(string id)
        {
            if(_presentationMenu || _blessingRuntime==null || ! _blessingRuntime.Has(id) || BlessingChoiceOpen || _choiceOpen) return false;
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
            if (!_victory) Say("已获得「" + selection.Definition.Name + "」", 3.5f);
        }

        public bool TryOpenRoomChoice()
        {
            if (_presentationMenu || _room == null || !RoomCleared || _health.IsDead || _victory || BlessingChoiceOpen) return false;
            if (_choiceOpen) return true;
            if (ClearedNormalRooms >= BossEntryPolicy.MinimumClearedRooms && _san.Current < 40 &&
                !_fallbackUsed && !_graph.HasReachableUnusedRest(_currentNodeId, _cleared))
            {
                _fallbackUsed = true;
                _sanTransactions.FallbackToBossThreshold();
            }
            var node = _graph.GetNode(_currentNodeId);
            _bossVisible = BossEntryPolicy.Capture(ClearedNormalRooms, () => _san.Current).CanEnter && node.Kind != RoomKind.Entrance;
            var choices = new List<string>();
            // Forward choices precede cleared backtracking rooms; the boss is always last.
            for (var pass = 0; pass < 2; pass++)
                foreach (var neighbor in node.Neighbors)
                {
                    var next = _graph.GetNode(neighbor);
                    if (next.Kind == RoomKind.Boss || (next.Depth <= node.Depth ? 1 : 0) != pass) continue;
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
            RefreshControls();
        }

        public void CancelRoomChoice() => CloseChoice();
        public string ChoiceName(string nodeId) => RoomName(nodeId);
        public void RestartRun() => StartSeededRun(runSeed);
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

        private void RefreshControls()
        {
            var paused = _presentationMenu || _choiceOpen || BlessingChoiceOpen;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            paused |= _debugOpen;
#endif
            Time.timeScale = paused ? 0 : 1;
            if (_controller == null || _health == null) return;
            var gameplay = !paused && !_health.IsDead && !_victory;
            _controller.SetControlsEnabled(gameplay);
            _attack.SetControlsEnabled(gameplay);
            if (gameplay) _input.SwitchToGameplay(); else _input.SwitchToUi();
        }

        private void Choose(int index)
        {
            if (!_choiceOpen || index < 0 || index >= _choices.Length) return;
            TryTravelTo(_choices[index]);
        }

        public bool TryTravelTo(string nodeId)
        {
            if (_presentationMenu || !_choiceOpen || _health.IsDead || Array.IndexOf(_choices, nodeId) < 0) return false;
            EnterRoom(nodeId);
            _input.SuppressGameplayThisFrame();
            return true;
        }

        private void OnPlayerDied()
        {
            _blessings.CancelPending();
            CloseChoice();
            _controller.SetControlsEnabled(false);
            _attack.SetControlsEnabled(false);
            _input.SwitchToUi();
        }

        private void Restart()
        {
            StartSeededRun(runSeed);
        }

        private void Say(string message, float seconds)
        {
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
            CrispHud.Label(new Rect(left + 14f, top + 78f, hudWidth - 28f, 24f), RoomCleared ? "后门已开启 · 靠近按 E" : IsCombatRoom(_room.id) ?
                "第 " + _wave + " 波 · 敌人 " + ActiveEnemyCount : "调查房间内的地点", _hudMutedStyle);
            var dashStatus=$"冲刺 {_controller.DashCharges}/{_controller.MaxDashCharges}";
            if (_controller.DashRechargeRemaining>0) dashStatus+=$" · {_controller.DashRechargeRemaining:0.0}s";
            var skillStatus=_attack.IsCharging?$"蓄力 {_attack.ChargeProgress:P0}":_attack.SkillCooldownRemaining>0?$"Q {_attack.SkillCooldownRemaining:0.0}s":"Q 就绪";
            CrispHud.Label(new Rect(left+14f,top+108f,hudWidth-28f,24f),dashStatus+"    "+skillStatus,_hudMutedStyle);

            if (_health.IsDead || _victory)
            {
                var title = _victory ? "潮蚀主教已被击败 · 通关" : "CA-01 倒下了";
                CrispHud.Box(new Rect(viewWidth / 2f - 200, viewHeight / 2f - 55, 400, 110), title);
                if (CrispHud.Button(new Rect(viewWidth / 2f - 85, viewHeight / 2f - 3, 170, 38), "R · 重新开始")) Restart();
            }
            else if (BlessingChoiceOpen)
            {
                var offer = _blessings.PendingOffer;
                var w = Mathf.Min(550f, viewWidth - left - right);
                var h = 330f;
                var x = viewWidth / 2f - w / 2f;
                var y = viewHeight / 2f - h / 2f;
                CrispHud.Box(new Rect(x, y, w, h), BlessingCatalog.GodName(offer.God) + " · 选择一项赐福");
                for (var i = 0; i < offer.Candidates.Count; i++)
                {
                    var card = offer.Candidates[i];
                    var rarity = card.Rarity == BlessingRarity.Common ? "普通" : card.Rarity == BlessingRarity.Rare ? "稀有" : "传说";
                    if (CrispHud.Button(new Rect(x + 20, y + 36 + 84 * i, w - 40, 36),
                        (i + 1) + " · " + card.Name + " · " + rarity + " · 选择消耗 " + card.SelectionSanCost + " San"))
                        TryChooseBlessing(i);
                    CrispHud.Label(new Rect(x + 24, y + 74 + 84 * i, w - 48, 38), card.Description, _cardDescriptionStyle);
                }
                if (CrispHud.Button(new Rect(x + 20, y + h - 32, w - 40, 24), "Esc · 暂不领取")) _blessings.CancelPending();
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
                var hint = RoomCleared ? IsNearExit() ? "E · 选择下一间房" : "前往上方后门" :
                    _room.id == "entrance" ? "靠近中央祭印 · E 调查" :
                    (IsCombatRoom(_room.id) && ActiveEnemyCount == 0) ? "E · 领取赐福" :
                    IsCombatRoom(_room.id) ? "击败所有敌人" : "靠近发光地点并按 E";
                if (_courtyard != null && !string.IsNullOrEmpty(_courtyard.InteractionHint)) hint = _courtyard.InteractionHint;
                var hintWidth = Mathf.Min(340f, viewWidth - left - right);
                var hintX = viewWidth / 2f - hintWidth / 2f;
                var hintY = viewHeight - bottom - 48f;
                if (hintX < left + controlsWidth + 12f) hintY = controlsY - 54f;
                CrispHud.Box(new Rect(hintX, hintY, hintWidth, 42f), GUIContent.none);
                CrispHud.Label(new Rect(hintX + 8f, hintY + 6f, hintWidth - 16f, 30f), hint, _hintStyle);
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
                    held += (i == 0 ? "" : " / ") + BlessingCatalog.GodName(_blessings.HeldGods[i]);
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
            var template = RoomGraph.TemplateId(node.Kind);
            var name = _roomIndices.TryGetValue(template, out var index) ?
                JsonUtility.FromJson<RoomData>(roomMetadata[index].text).name : template;
            return name + (_cleared.Contains(id) ? "（已完成，可回溯）" : "");
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public void DebugPrepareBossBoundary(int san)
        {
            StartSeededRun(runSeed);
            _blessings.CancelPending();
            _cleared.Add(RoomGraph.EntranceId);
            for (var i = 0; i < 3; i++) _cleared.Add(_graph.MainPath[i]);
            EnterRoom(_graph.MainPath[2]);
            _san.Initialize(100, san);
            TryOpenRoomChoice();
        }

        public void DebugDefeatEncounter()
        {
            for (var wave = 0; wave < 3 && _livingEnemies.Count > 0; wave++)
                foreach (var enemy in new List<Health>(_livingEnemies.Keys)) enemy.ApplyDamage(int.MaxValue);
        }

        private void DrawDebugPanel(float viewWidth, float top, float right)
        {
            var x = viewWidth - right - 280f;
            CrispHud.Box(new Rect(x, top, 280f, 280f), "联调工具 · F8关闭");
            CrispHud.Label(new Rect(x + 12, top + 28, 256, 22), "地图 seed（同值可复现）");
            _debugSeedText = CrispHud.TextField(new Rect(x + 12, top + 54, 160, 26), _debugSeedText);
            if (CrispHud.Button(new Rect(x + 180, top + 54, 86, 26), "重开") && int.TryParse(_debugSeedText, out var seed)) StartSeededRun(seed);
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
