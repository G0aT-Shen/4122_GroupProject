using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using Whisper.Combat;
using Whisper.Core;
using Whisper.Player;

namespace Whisper.Levels
{
    /// <summary>Playable vertical slice driven by the eight exported room images and markers.</summary>
    public sealed class DrownedPortCampaign : MonoBehaviour
    {
        [Serializable] private sealed class Marker { public int[] screenFootPx; }
        [Serializable] private sealed class Markers
        {
            public Marker player, arrival, reward, sanRestore, vendor, chest, elite, bishop;
            public Marker[] enemies;
        }
        [Serializable] private sealed class Door { public string to, from; public int[] screenEdgePx; }
        [Serializable] private sealed class RoomData
        {
            public string id, name, type;
            public int[] logicalSize, canvasPx, originPx;
            public Markers markers;
            public Door[] doors;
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

        private readonly Dictionary<string, int> _roomIndices = new();
        private readonly HashSet<string> _cleared = new();
        private readonly Dictionary<Health, Action> _livingEnemies = new();
        private RoomData _room;
        private GameObject _roomInstance;
        private Health _health;
        private SanState _san;
        private PlayerController _controller;
        private PlayerAttack _attack;
        private PrototypeInput _input;
        private int _wave;
        private bool _choiceOpen, _bossVisible, _victory, _fallbackUsed;
        private string[] _choices = Array.Empty<string>();
        private string _notice = "";
        private float _noticeUntil;
        private readonly bool[] _keyHeld = new bool[12];

        public string CurrentRoom => _room?.id;
        public bool RoomCleared => _room != null && _cleared.Contains(_room.id);
        public int ActiveEnemyCount => _livingEnemies.Count;
        public int ClearedNormalRooms
        {
            get
            {
                var count = 0;
                foreach (var id in _cleared) if (id != "entrance" && id != "boss") count++;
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
            for (var i = 0; i < roomMetadata.Length; i++)
            {
                if (roomMetadata[i] == null || roomPrefabs[i] == null || collisionCsv[i] == null) { enabled = false; return; }
                var id = JsonUtility.FromJson<RoomData>(roomMetadata[i].text).id;
                _roomIndices.Add(id, i);
            }
            _health.Died += OnPlayerDied;
        }

        private void Start() { if (enabled) EnterRoom("entrance"); }

        private void OnDisable()
        {
            Time.timeScale = 1;
            if (_health != null) _health.Died -= OnPlayerDied;
            UnsubscribeEnemies();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || _room == null) return;
            var interact = Pressed(keyboard.eKey, 0);
            var restart = Pressed(keyboard.rKey, 1);
            var cancel = Pressed(keyboard.escapeKey, 2);
            var numberPressed = -1;
            for (var i = 0; i < 9; i++)
                if (Pressed(keyboard[(Key)((int)Key.Digit1 + i)], 3 + i)) numberPressed = i;
            if (_health.IsDead || _victory)
            {
                if (restart) Restart();
                return;
            }
            if (_choiceOpen)
            {
                if (cancel) CloseChoice();
                else if (numberPressed >= 0 && numberPressed < _choices.Length) Choose(numberPressed);
                return;
            }
            if (!interact) return;
            if (!RoomCleared && TryRewardInteraction()) return;
            if (RoomCleared && IsNearExit()) OpenChoice();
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
            CloseChoice();
            UnsubscribeEnemies();
            if (_roomInstance != null)
            {
                _roomInstance.SetActive(false);
                Destroy(_roomInstance);
            }
            if (!_roomIndices.TryGetValue(id, out var index)) throw new ArgumentException("Unknown room " + id);
            _room = JsonUtility.FromJson<RoomData>(roomMetadata[index].text);
            _roomInstance = Instantiate(roomPrefabs[index]);
            _roomInstance.name = _room.name + " (playable)";
            BuildCollisions(collisionCsv[index].text);
            var entry = _room.markers?.player;
            if (entry?.screenFootPx == null) entry = _room.markers?.arrival;
            player.transform.position = ToWorld(entry?.screenFootPx ?? new[] { _room.canvasPx[0] / 2, _room.canvasPx[1] / 2 });
            player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            roomCamera.orthographicSize = _room.canvasPx[1] / 32f + 1.25f;
            _wave = 0;
            _notice = "";
            _controller.SetControlsEnabled(true);
            _attack.SetControlsEnabled(true);
            _input.SwitchToGameplay();
            if (id == "entrance") ClearRoom();
            else if (!RoomCleared && IsCombatRoom(id)) SpawnWave();
        }

        private Vector2 ToWorld(int[] pixel)
        {
            return new Vector2((pixel[0] - _room.canvasPx[0] * .5f) / 16f,
                (_room.canvasPx[1] * .5f - pixel[1]) / 16f);
        }

        private void BuildCollisions(string csv)
        {
            var root = new GameObject("Walkable floor and obstacles");
            root.transform.SetParent(_roomInstance.transform, false);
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
                health.Initialize(boss ? 36 : elite && _wave == 1 && i == 0 ? 18 : 6);
                if (boss || elite && _wave == 1 && i == 0) enemy.transform.localScale *= boss ? 2f : 1.45f;
                Action handler = () => OnEnemyDied(health);
                _livingEnemies.Add(health, handler);
                health.Died += handler;
                if (boss) enemy.AddComponent<DrownedPortBoss>().Initialize(_health);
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
            if (_room.id == "boss") { _victory = true; Say("潮蚀主教已被击败", 10f); return; }
            if (_wave < 2) SpawnWave();
            else ClearRoom();
        }

        private void UnsubscribeEnemies()
        {
            foreach (var pair in _livingEnemies) if (pair.Key != null) pair.Key.Died -= pair.Value;
            _livingEnemies.Clear();
        }

        private bool TryRewardInteraction()
        {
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
                case "blessing": _health.Heal(5); break;
                case "rest": _health.Heal(8); break;
                case "shop": _health.Heal(4); break;
                case "treasure": _health.Heal(6); break;
            }
            ClearRoom();
            return true;
        }

        private void ClearRoom()
        {
            if (!_cleared.Add(_room.id)) return;
            switch (_room.id)
            {
                case "combat": _san.ChangeBy(-10, SanChangeReason.Environment); break;
                case "blessing": _san.ChangeBy(-10, SanChangeReason.Blessing); break;
                case "elite": _san.ChangeBy(-41, SanChangeReason.Environment); break;
                case "rest": _san.ChangeBy(30, SanChangeReason.Recovery); break;
            }
            Say("房间已完成，前往出口按 E", 3.5f);
        }

        private bool IsNearExit()
        {
            if (_room.doors == null) return false;
            foreach (var door in _room.doors)
                if (door.screenEdgePx != null && Vector2.Distance(player.transform.position, ToWorld(door.screenEdgePx)) <= 2.3f)
                    return true;
            return false;
        }

        private void OpenChoice()
        {
            _bossVisible = BossEntryPolicy.Capture(ClearedNormalRooms, () => _san.Current).CanEnter &&
                (_room.id == "elite" || _room.id == "rest" || _room.id == "shop" || _room.id == "treasure");
            var choices = new List<string>();
            switch (_room.id)
            {
                case "entrance": choices.Add("combat"); break;
                case "combat": choices.Add("blessing"); break;
                case "blessing": choices.Add("elite"); break;
                case "elite": choices.Add("rest"); break;
                case "rest": choices.Add("shop"); choices.Add("treasure"); break;
                case "shop": choices.Add("treasure"); break;
            }
            if (choices.Count == 0 && !_bossVisible && !_fallbackUsed)
            {
                _fallbackUsed = true;
                _san.ChangeBy(40 - _san.Current, SanChangeReason.Recovery);
                _bossVisible = BossEntryPolicy.Capture(ClearedNormalRooms, () => _san.Current).CanEnter;
            }
            if (_bossVisible) choices.Add("boss");
            _choices = choices.ToArray();
            _choiceOpen = true;
            Time.timeScale = 0;
            _controller.SetControlsEnabled(false);
            _attack.SetControlsEnabled(false);
            _input.SwitchToUi();
        }

        private void CloseChoice()
        {
            _choiceOpen = false;
            Time.timeScale = 1;
            if (_controller == null || _health == null || _health.IsDead) return;
            _controller.SetControlsEnabled(true);
            _attack.SetControlsEnabled(true);
            _input.SwitchToGameplay();
        }

        private void Choose(int index)
        {
            if (!_choiceOpen || index < 0 || index >= _choices.Length) return;
            EnterRoom(_choices[index]);
        }

        private void OnPlayerDied()
        {
            CloseChoice();
            _controller.SetControlsEnabled(false);
            _attack.SetControlsEnabled(false);
            _input.SwitchToUi();
        }

        private void Restart()
        {
            Time.timeScale = 1;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private void Say(string message, float seconds)
        {
            _notice = message;
            _noticeUntil = Time.unscaledTime + seconds;
        }

        private void OnGUI()
        {
            if (_room == null || _health == null) return;
            var scale = Mathf.Max(1f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            var viewWidth = Screen.width / scale;
            var viewHeight = Screen.height / scale;
            var style = new GUIStyle(GUI.skin.label) { fontSize = 18, normal = { textColor = new Color(.93f, .85f, .67f) } };
            GUI.Box(new Rect(14, 12, 390, 116), "潮蚀教区 · " + _room.name);
            GUI.Label(new Rect(30, 37, 365, 25), "HP " + _health.Current + "/" + _health.Max + "    San " + _san.Current + "/" + _san.Maximum, style);
            GUI.Label(new Rect(30, 63, 365, 25), RoomCleared ? "出口已开放" : IsCombatRoom(_room.id) ?
                "第 " + _wave + " 波 · 敌人 " + ActiveEnemyCount : "调查房间内的地点", style);
            GUI.Label(new Rect(30, 91, 365, 25), "WASD 移动  J/左键 攻击  Space 冲刺  Q 技能", GUI.skin.label);

            if (_health.IsDead || _victory)
            {
                var title = _victory ? "潮蚀主教已被击败 · 通关" : "CA-01 倒下了";
                GUI.Box(new Rect(viewWidth / 2f - 200, viewHeight / 2f - 55, 400, 110), title);
                if (GUI.Button(new Rect(viewWidth / 2f - 85, viewHeight / 2f - 3, 170, 38), "R · 重新开始")) Restart();
                return;
            }
            if (_choiceOpen)
            {
                var w = 380f;
                var h = 95f + _choices.Length * 48f;
                var x = viewWidth / 2f - w / 2f;
                var y = viewHeight / 2f - h / 2f;
                GUI.Box(new Rect(x, y, w, h), "选择下一间房 · Esc 返回");
                for (var i = 0; i < _choices.Length; i++)
                    if (GUI.Button(new Rect(x + 26, y + 44 + 48 * i, w - 52, 38), (i + 1) + " · " + RoomName(_choices[i]))) Choose(i);
            }
            else
            {
                var hint = RoomCleared ? IsNearExit() ? "E · 选择下一间房" : "前往房间出口" :
                    IsCombatRoom(_room.id) ? "击败所有敌人" : "靠近发光地点并按 E";
                GUI.Box(new Rect(viewWidth / 2f - 160, viewHeight - 61, 320, 42), hint);
            }
            if (Time.unscaledTime < _noticeUntil)
                GUI.Label(new Rect(viewWidth / 2f - 190, 26, 380, 30), _notice, style);
        }

        private string RoomName(string id) => _roomIndices.TryGetValue(id, out var index) ?
            JsonUtility.FromJson<RoomData>(roomMetadata[index].text).name : id;
    }
}
