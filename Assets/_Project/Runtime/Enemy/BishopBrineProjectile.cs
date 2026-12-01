using System;
using System.Collections.Generic;
using UnityEngine;
using Whisper.Core;
using Whisper.Presentation;

namespace Whisper.Enemy
{
    public sealed class BishopBrineProjectile : MonoBehaviour
    {
        public sealed class Volley { public bool Hit; }
        private Func<bool> _canTravel;
        private Action _onHit;
        private Action<BishopBrineProjectile> _onEnd;
        private Health _source, _target;
        private Vector2 _direction;
        private float _age;
        private bool _soundWave;
        private bool _ended;
        private SpriteRenderer _renderer;
        private Sprite[] _frames;
        private readonly List<RaycastHit2D> _hits = new();
        public static BishopBrineProjectile Create(BishopP1Attack owner, Health source, Health target,
            Volley volley, Vector2 origin, Vector2 direction)
            => Create(owner, source, target, origin, direction, Vector2.up * 1.2f, false,
                () => owner != null && owner.HandlesPhaseOne,
                () => owner.ProjectileHit(target, volley), owner.ProjectileEnded);

        internal static BishopBrineProjectile Create(MonoBehaviour owner, Health source, Health target,
            Vector2 origin, Vector2 direction, Vector2 visualOffset, bool soundWave, Func<bool> canTravel,
            Action onHit, Action<BishopBrineProjectile> onEnd = null)
        {
            var root = new GameObject(soundWave ? "Echo sound wave" : "Brine prayer projectile");
            root.transform.SetParent(owner.transform.parent, true);
            root.transform.position = origin;
            var visual = new GameObject(soundWave ? "Wavefront" : "Prayer orb");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = visualOffset;
            visual.transform.localScale = Vector3.one * (owner is BishopP1Attack ? .95f : soundWave ? .65f : .75f);
            if (soundWave)
                visual.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            var renderer = visual.AddComponent<SpriteRenderer>();
            var frames = PixelVfxLibrary.Load(soundWave ? "echo_wave" : "brine_orb");
            renderer.sprite = frames != null && frames.Length > 0 ? frames[0] : null;
            renderer.sortingLayerID = owner.GetComponent<SpriteRenderer>().sortingLayerID;
            renderer.sortingOrder = YSortRenderer.CalculateSortingOrder(origin.y, 1000, 100);
            var result = root.AddComponent<BishopBrineProjectile>();
            result._source = source; result._target = target;
            result._canTravel = canTravel; result._onHit = onHit; result._onEnd = onEnd;
            result._soundWave = soundWave; result._direction = direction.normalized;
            result._renderer = renderer;
            result._frames = frames;
            return result;
        }
        private void Update()
        {
            if (_ended) return;
            if (_source == null || !_source.isActiveAndEnabled || _source.IsDead || _target == null ||
                _target.IsDead || !_canTravel())
            { Cancel(); return; }
            if (Time.deltaTime <= 0) return;
            _age += Time.deltaTime;
            if (_frames != null && _frames.Length > 0) _renderer.sprite = _frames[(int)(_age * 24) % _frames.Length];
            if (_age >= 1.6f) { Cancel(); return; }
            var origin = (Vector2)transform.position;
            var travel = (_soundWave ? 6f : 4.5f) * Time.deltaTime;
            Physics2D.CircleCast(origin, _soundWave ? .33f : .16f, _direction,
                new ContactFilter2D { useTriggers = false }, _hits, travel);
            RaycastHit2D nearest = default;
            var distance = float.PositiveInfinity;
            foreach (var hit in _hits)
            {
                if (hit.collider == null || hit.collider.GetComponentInParent<Health>() == _source) continue;
                var health = hit.collider.GetComponentInParent<Health>();
                if (health != null && health != _target) continue;
                if (hit.distance < distance) { nearest = hit; distance = hit.distance; }
            }
            if (nearest.collider != null)
            {
                if (nearest.collider.GetComponentInParent<Health>() == _target) _onHit();
                Cancel(); return;
            }
            transform.position = origin + _direction * travel;
            _renderer.sortingOrder = YSortRenderer.CalculateSortingOrder(transform.position.y, 1000, 100);
            if (_soundWave)
            {
                _renderer.transform.localScale = Vector3.one * Mathf.Lerp(.65f, 1.1f, _age / .35f);
                _renderer.color = new Color(1f, 1f, 1f, 1f - Mathf.InverseLerp(.95f, 1.6f, _age));
            }
        }
        public void Cancel()
        {
            if (_ended) return;
            _ended = true;
            _onEnd?.Invoke(this);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
        private void OnDestroy() { if (!_ended) _onEnd?.Invoke(this); }
    }
}
