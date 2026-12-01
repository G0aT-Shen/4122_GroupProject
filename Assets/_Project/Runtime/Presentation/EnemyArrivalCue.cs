using System.Collections.Generic;
using UnityEngine;
using Whisper.Core;

namespace Whisper.Presentation
{
    /// <summary>Warn at the next wave's feet before its colliders and attack scripts become active.</summary>
    [DisallowMultipleComponent]
    public sealed class EnemyArrivalCue : MonoBehaviour
    {
        public const float WarningSeconds = .5f;
        private readonly List<Behaviour> _threats = new();
        private readonly List<bool> _threatStates = new();
        private Collider2D[] _colliders;
        private bool[] _colliderStates;
        private Rigidbody2D _body;
        private bool _bodySimulated, _spriteEnabled;
        private SpriteRenderer _sprite, _cue;
        private Sprite[] _frames;
        private Health _health;
        private float _remaining;
        public bool Pending { get; private set; }
        public float Remaining => Pending ? _remaining : 0f;

        public static EnemyArrivalCue Begin(GameObject enemy)
        {
            var arrival = enemy.AddComponent<EnemyArrivalCue>();
            arrival._health = enemy.GetComponent<Health>();
            arrival._body = enemy.GetComponent<Rigidbody2D>();
            arrival._bodySimulated = arrival._body != null && arrival._body.simulated;
            if (arrival._body != null)
            {
                if (arrival._body.bodyType != RigidbodyType2D.Static) arrival._body.linearVelocity = Vector2.zero;
                arrival._body.simulated = false;
            }
            foreach (var behaviour in enemy.GetComponents<MonoBehaviour>())
                if (behaviour.GetType().Namespace == "Whisper.Enemy")
                {
                    arrival._threats.Add(behaviour); arrival._threatStates.Add(behaviour.enabled);
                    behaviour.enabled = false;
                }
            arrival._colliders = enemy.GetComponentsInChildren<Collider2D>();
            arrival._colliderStates = new bool[arrival._colliders.Length];
            for (var i = 0; i < arrival._colliders.Length; i++)
            {
                arrival._colliderStates[i] = arrival._colliders[i].enabled;
                arrival._colliders[i].enabled = false;
            }
            arrival._sprite = enemy.GetComponent<SpriteRenderer>();
            arrival._spriteEnabled = arrival._sprite != null && arrival._sprite.enabled;
            if (arrival._sprite != null) arrival._sprite.enabled = false;
            var cue = new GameObject("Incoming wave cue"); cue.transform.SetParent(enemy.transform, false);
            cue.transform.localPosition = Vector3.up * .12f;
            cue.transform.localScale = Vector3.one * .85f;
            arrival._cue = cue.AddComponent<SpriteRenderer>();
            arrival._cue.color = new Color(.9f, .83f, .65f, .85f);
            if (arrival._sprite != null) arrival._cue.sortingLayerID = arrival._sprite.sortingLayerID;
            arrival._frames = PixelVfxLibrary.Load("mist_warning");
            arrival._remaining = WarningSeconds;
            arrival.Pending = true;
            arrival.ShowCue();
            return arrival;
        }

        private void Update()
        {
            if (!Pending || _health == null || _health.IsDead || Time.deltaTime <= 0) return;
            _remaining = Mathf.Max(0, _remaining - Time.deltaTime);
            ShowCue();
            if (_remaining > 0) return;
            Pending = false;
            for (var i = 0; i < _threats.Count; i++)
                if (_threats[i] != null) _threats[i].enabled = _threatStates[i];
            for (var i = 0; i < _colliders.Length; i++)
                if (_colliders[i] != null) _colliders[i].enabled = _colliderStates[i];
            if (_body != null) _body.simulated = _bodySimulated;
            if (_sprite != null) _sprite.enabled = _spriteEnabled;
            if (_cue != null) Destroy(_cue.gameObject);
            Destroy(this);
        }

        private void ShowCue()
        {
            if (_cue == null) return;
            _cue.sortingOrder = _sprite != null ? _sprite.sortingOrder : YSortRenderer.CalculateSortingOrder(transform.position.y, 1000, 100);
            if (_frames == null || _frames.Length == 0) return;
            var progress = 1 - _remaining / WarningSeconds;
            _cue.sprite = _frames[Mathf.Min(_frames.Length - 1, Mathf.FloorToInt(progress * _frames.Length))];
        }
        // Room suspension keeps the remaining delay and saved component states; it is not an arrival.
    }
}
