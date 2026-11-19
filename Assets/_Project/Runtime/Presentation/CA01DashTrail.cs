using UnityEngine;
using UnityEngine.Rendering;
using Whisper.Core;
using Whisper.Player;

namespace Whisper.Presentation
{
    /// <summary>Short world-space echoes of the existing dash, sampled after the character.</summary>
    [DefaultExecutionOrder(250)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class CA01DashTrail : MonoBehaviour
    {
        private const int Capacity = 8;
        [SerializeField, Range(.08f, .25f)] private float lifetime = .15f;
        [SerializeField, Range(.2f, .8f)] private float spacing = .38f;
        [SerializeField, Range(0f, 1f)] private float opacity = .48f;
        private sealed class Echo { public SpriteRenderer renderer; public float age, sourceAlpha; public int worldOrder; }
        private readonly Echo[] _echoes = new Echo[Capacity];
        private SpriteRenderer _hero;
        private PlayerController _player;
        private Health _health;
        private CombatEffects _effects;
        private SortingGroup _sortingGroup;
        private GameObject _root;
        private Material _material;
        private Vector3 _lastPosition;
        private float _lastSampleTime;
        private bool _sampling;
        private int _next;
        public int LiveCount { get; private set; }

        private void Awake()
        {
            _hero = GetComponent<SpriteRenderer>();
            _player = GetComponentInParent<PlayerController>();
            _health = GetComponentInParent<Health>();
            _effects = GetComponentInParent<CombatEffects>();
            _sortingGroup = GetComponentInParent<SortingGroup>();
            var shader = Resources.Load<Shader>("Presentation/DashEcho");
            if (shader == null) { enabled = false; return; }
            _material = new Material(shader) { name = "CA01 dash echoes (runtime)" };
            _root = new GameObject("CA01 dash echo pool");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(_root, gameObject.scene);
            for (int i = 0; i < Capacity; i++)
            {
                var go = new GameObject("Dash echo " + i);
                go.transform.SetParent(_root.transform, false);
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sharedMaterial = _material;
                renderer.enabled = false;
                _echoes[i] = new Echo { renderer = renderer };
            }
        }

        private void OnEnable() { if (_player != null) _player.DashStarted += Begin; }
        private void OnDisable()
        {
            if (_player != null) _player.DashStarted -= Begin;
            Clear();
        }
        private void OnDestroy()
        {
            if (_root != null) Destroy(_root);
            if (_material != null) Destroy(_material);
        }
        private void Begin()
        {
            _sampling = true;
            _lastPosition = transform.position;
            _lastSampleTime = Time.time - .025f;
        }
        public void Clear()
        {
            _sampling = false;
            LiveCount = 0;
            foreach (var echo in _echoes)
                if (echo?.renderer != null) echo.renderer.enabled = false;
        }
        private void LateUpdate()
        {
            if (_root == null || _hero == null || !_hero.enabled || _hero.sprite == null ||
                _player == null || !_player.isActiveAndEnabled || !_player.ControlsEnabled ||
                _effects == null || !_effects.isActiveAndEnabled || CombatEffects.ReducedMotion ||
                (_health != null && _health.IsDead))
            { Clear(); return; }

            LiveCount = 0;
            bool grouped = _sortingGroup != null && _sortingGroup.isActiveAndEnabled;
            int heroOrder = grouped ? _sortingGroup.sortingOrder : _hero.sortingOrder;
            foreach (var echo in _echoes)
            {
                if (!echo.renderer.enabled) continue;
                echo.age += Time.deltaTime;
                if (echo.age >= lifetime) { echo.renderer.enabled = false; continue; }
                float remaining = 1f - echo.age / lifetime;
                var color = echo.renderer.color;
                color.a = opacity * echo.sourceAlpha * remaining * remaining;
                echo.renderer.color = color;
                // Upward movement lowers Y-sort: older world-space echoes must still stay
                // behind the body, rather than tinting it through their higher old order.
                echo.renderer.sortingOrder = Mathf.Min(echo.worldOrder, heroOrder - 1);
                LiveCount++;
            }
            if (!_player.IsDashing) { _sampling = false; return; }
            if (!_sampling) { Begin(); return; }
            // Distance gating prevents a stack of ghosts when the character meets a wall.
            if ((transform.position - _lastPosition).sqrMagnitude < spacing * spacing ||
                Time.time - _lastSampleTime < .025f) return;

            var sample = _echoes[_next++ % Capacity];
            if (!sample.renderer.enabled) LiveCount++;
            sample.age = 0;
            sample.sourceAlpha = _hero.color.a;
            var renderer = sample.renderer;
            renderer.sprite = _hero.sprite;
            renderer.flipX = _hero.flipX;
            renderer.flipY = _hero.flipY;
            renderer.maskInteraction = _hero.maskInteraction;
            renderer.sortingLayerID = grouped ? _sortingGroup.sortingLayerID : _hero.sortingLayerID;
            sample.worldOrder = heroOrder - 1;
            renderer.sortingOrder = sample.worldOrder;
            renderer.transform.SetPositionAndRotation(transform.position, transform.rotation);
            renderer.transform.localScale = transform.lossyScale;
            renderer.color = new Color(.24f, .72f, .69f, opacity * sample.sourceAlpha);
            renderer.enabled = true;
            _lastPosition = transform.position;
            _lastSampleTime = Time.time;
        }
    }
}
