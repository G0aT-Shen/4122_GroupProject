using UnityEngine;
using UnityEngine.UIElements;
using Whisper.Core;
using Whisper.Prototype;

namespace Whisper.Presentation
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class PrototypeHudController : MonoBehaviour
    {
        [SerializeField] private PrototypeSession session;
        [SerializeField] private SanState playerSan;

        private Health _health;
        private SanDisplayModel _sanModel;
        private Label _healthLabel;
        private Label _sanLabel;
        private Label _endMessage;
        private ProgressBar _healthBar;
        private ProgressBar _sanBar;
        private VisualElement _endScreen;

        private void OnEnable()
        {
            if (session == null || session.PlayerHealth == null || playerSan == null)
            {
                Debug.LogError("PrototypeHudController requires session and player San references.", this);
                enabled = false;
                return;
            }

            var root = GetComponent<UIDocument>().rootVisualElement;
            _healthLabel = root.Q<Label>("healthValue");
            _sanLabel = root.Q<Label>("sanValue");
            _healthBar = root.Q<ProgressBar>("healthBar");
            _sanBar = root.Q<ProgressBar>("sanBar");
            _endScreen = root.Q<VisualElement>("endScreen");
            _endMessage = root.Q<Label>("endMessage");
            if (_healthLabel == null || _sanLabel == null || _healthBar == null || _sanBar == null ||
                _endScreen == null || _endMessage == null)
            {
                Debug.LogError("Prototype HUD UXML is missing required named elements.", this);
                enabled = false;
                return;
            }

            _health = session.PlayerHealth;
            _sanModel = new SanDisplayModel(playerSan);
            _health.Changed += OnHealthChanged;
            _sanModel.Changed += RefreshSan;
            session.StateChanged += RefreshState;
            OnHealthChanged(_health.Current, _health.Max);
            RefreshSan();
            RefreshState(session.State);
        }

        private void OnDisable()
        {
            if (_health != null)
            {
                _health.Changed -= OnHealthChanged;
            }

            if (_sanModel != null)
            {
                _sanModel.Changed -= RefreshSan;
                _sanModel.Dispose();
                _sanModel = null;
            }

            if (session != null)
            {
                session.StateChanged -= RefreshState;
            }
        }

        private void OnHealthChanged(int current, int maximum)
        {
            _healthLabel.text = $"HP {current}/{maximum}";
            _healthBar.value = maximum > 0 ? 100f * current / maximum : 0f;
            _healthLabel.EnableInClassList("stat-critical", current <= maximum * 0.3f);
        }

        private void RefreshSan()
        {
            _sanLabel.text = $"SAN {_sanModel.Current}/{_sanModel.Maximum}";
            _sanBar.value = _sanModel.Percent;
            _sanLabel.EnableInClassList("stat-critical", _sanModel.Current < BossSanGate.RequiredSan);
        }

        private void RefreshState(PrototypeState state)
        {
            _endScreen.EnableInClassList("is-hidden", state == PrototypeState.Playing);
            _endMessage.text = state == PrototypeState.Victory
                ? "THE WHISPER FALLS SILENT"
                : "THE FOG CLAIMS YOU";
        }
    }
}
