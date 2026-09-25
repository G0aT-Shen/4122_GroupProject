using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Whisper.Core;
using Whisper.Enemy;
using Whisper.Player;

namespace Whisper.Prototype
{
    public enum PrototypeState
    {
        Playing,
        Victory,
        Defeat
    }

    public sealed class PrototypeSession : MonoBehaviour
    {
        [SerializeField] private Health playerHealth;
        [SerializeField] private Health enemyHealth;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerAttack playerAttack;
        [SerializeField] private EnemyChaser enemyChaser;
        [SerializeField] private ContactDamage contactDamage;

        public PrototypeState State { get; private set; } = PrototypeState.Playing;
        public Health PlayerHealth => playerHealth;

        private void OnEnable()
        {
            if (playerHealth == null || enemyHealth == null)
            {
                Debug.LogError("PrototypeSession requires player and enemy health references.", this);
                enabled = false;
                return;
            }

            playerHealth.Died += OnPlayerDied;
            enemyHealth.Died += OnEnemyDied;
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.Died -= OnPlayerDied;
            }

            if (enemyHealth != null)
            {
                enemyHealth.Died -= OnEnemyDied;
            }
        }

        private void Update()
        {
            if (State == PrototypeState.Playing || Keyboard.current == null)
            {
                return;
            }

            if (Keyboard.current.rKey.wasPressedThisFrame)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }

        private void OnPlayerDied()
        {
            Finish(PrototypeState.Defeat);
        }

        private void OnEnemyDied()
        {
            Finish(PrototypeState.Victory);
            enemyHealth.gameObject.SetActive(false);
        }

        private void Finish(PrototypeState state)
        {
            var nextState = PrototypeSessionRules.ResolveFinalState(State, state);
            if (nextState == State)
            {
                return;
            }

            State = nextState;
            playerController.SetControlsEnabled(false);
            playerAttack.SetControlsEnabled(false);
            enemyChaser.enabled = false;
            contactDamage.enabled = false;
        }
    }
}
