using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Whisper.Core;
using Whisper.Player;

namespace Whisper.Combat
{
    public sealed class CombatRoomFlow : MonoBehaviour
    {
        [SerializeField] private GameObject roomTemplate;
        [SerializeField] private GameObject enemyTemplate;
        [SerializeField] private Health playerHealth;
        [SerializeField] private SanState playerSan;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerAttack playerAttack;
        [SerializeField] private PrototypeInput playerInput;
        [SerializeField] private Vector2 playerEntry = new(-4f, 0f);
        [SerializeField] private Vector2[] enemySpawns =
        {
            new(-2.3f, 1.1f), new(0f, 1.8f), new(2.3f, 1.1f),
            new(-2.1f, -1.4f), new(2.1f, -1.4f)
        };
        [SerializeField] private int[] waveSizes = { 3, 4 };

        private readonly Dictionary<Health, Action> _enemyDeathHandlers = new();
        private GameObject _roomInstance;
        private CombatRoomProgress _progress;
        private BossEntryDecision _bossDecision;

        public event Action Changed;

        public CombatRoomProgress Progress => _progress;
        public BossEntryDecision BossChoice => _bossDecision;
        public int ActiveEnemyCount => _enemyDeathHandlers.Count;

        private void OnEnable()
        {
            if (playerHealth != null)
            {
                playerHealth.Died += OnPlayerDied;
            }
        }

        private void Start()
        {
            if (playerSan == null && playerHealth != null)
            {
                playerSan = playerHealth.GetComponent<SanState>();
            }

            if (roomTemplate == null || enemyTemplate == null || playerHealth == null || playerSan == null ||
                playerController == null || playerAttack == null || playerInput == null ||
                enemySpawns == null || enemySpawns.Length == 0)
            {
                Debug.LogError("CombatRoomFlow is missing a room, enemy, player, or spawn reference.", this);
                enabled = false;
                return;
            }

            try
            {
                _progress = new CombatRoomProgress(waveSizes);
            }
            catch (ArgumentException exception)
            {
                Debug.LogError(exception.Message, this);
                enabled = false;
                return;
            }

            LoadRoom();
        }

        private void Update()
        {
            if (_progress != null && _progress.Phase != CombatRoomPhase.Fighting && playerInput.RestartPressed)
            {
                PrimaryAction();
            }
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.Died -= OnPlayerDied;
            }

            UnsubscribeEnemies();
        }

        public void PrimaryAction()
        {
            if (_progress == null)
            {
                return;
            }

            switch (_progress.Phase)
            {
                case CombatRoomPhase.Reward:
                    if (_progress.ClaimReward())
                    {
                        _bossDecision = BossEntryPolicy.Capture(_progress.ClearedRooms, () => playerSan.Current);
                        Changed?.Invoke();
                    }
                    break;
                case CombatRoomPhase.AdvanceChoice:
                    if (_progress.Advance())
                    {
                        LoadRoom();
                    }
                    break;
                case CombatRoomPhase.Defeat:
                case CombatRoomPhase.BossRoom:
                    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                    break;
            }
        }

        public void EnterBossRoom()
        {
            if (_progress == null || !_bossDecision.CanEnter || !_progress.EnterBossRoom())
            {
                return;
            }

            _bossDecision = default;
            ReplaceRoom("Boss Room");
            playerHealth.transform.position = Vector2.zero;
            playerController.SetControlsEnabled(false);
            playerAttack.SetControlsEnabled(false);
            playerInput.SwitchToUi();
            Changed?.Invoke();
        }

        private void LoadRoom()
        {
            _bossDecision = default;
            ReplaceRoom($"Combat Room {_progress.RoomNumber}");
            playerHealth.transform.position = playerEntry;
            playerController.SetControlsEnabled(true);
            playerAttack.SetControlsEnabled(true);
            playerInput.SwitchToGameplay();
            SpawnCurrentWave();
        }

        private void ReplaceRoom(string name)
        {
            UnsubscribeEnemies();
            if (_roomInstance != null)
            {
                _roomInstance.SetActive(false);
                Destroy(_roomInstance);
            }

            _roomInstance = Instantiate(roomTemplate);
            _roomInstance.name = name;
            _roomInstance.SetActive(true);
        }

        private void SpawnCurrentWave()
        {
            for (var index = 0; index < _progress.EnemiesRemaining; index++)
            {
                var enemy = Instantiate(enemyTemplate, _roomInstance.transform);
                enemy.name = $"Drowned W{_progress.WaveNumber}-{index + 1}";
                enemy.transform.position = enemySpawns[index % enemySpawns.Length];
                var health = enemy.GetComponent<Health>();
                if (health == null)
                {
                    Debug.LogError("The combat enemy template needs a Health component.", enemy);
                    Destroy(enemy);
                    enabled = false;
                    return;
                }

                Action handler = () => OnEnemyDied(health);
                _enemyDeathHandlers.Add(health, handler);
                health.Died += handler;
                enemy.SetActive(true);
            }

            Changed?.Invoke();
        }

        private void OnEnemyDied(Health health)
        {
            if (!_enemyDeathHandlers.TryGetValue(health, out var handler))
            {
                return;
            }

            health.Died -= handler;
            _enemyDeathHandlers.Remove(health);
            health.gameObject.SetActive(false);

            var result = _progress.RecordEnemyDefeat();
            if (result == EnemyDefeatResult.NextWave)
            {
                SpawnCurrentWave();
                return;
            }

            if (result == EnemyDefeatResult.RoomCleared)
            {
                playerController.SetControlsEnabled(false);
                playerAttack.SetControlsEnabled(false);
                playerInput.SwitchToUi();
            }

            Changed?.Invoke();
        }

        private void OnPlayerDied()
        {
            if (_progress == null || !_progress.Defeat())
            {
                return;
            }

            playerController.SetControlsEnabled(false);
            playerAttack.SetControlsEnabled(false);
            playerInput.SwitchToUi();
            foreach (var enemy in _enemyDeathHandlers.Keys)
            {
                enemy.gameObject.SetActive(false);
            }

            Changed?.Invoke();
        }

        private void UnsubscribeEnemies()
        {
            foreach (var pair in _enemyDeathHandlers)
            {
                if (pair.Key != null)
                {
                    pair.Key.Died -= pair.Value;
                }
            }

            _enemyDeathHandlers.Clear();
        }
    }
}
