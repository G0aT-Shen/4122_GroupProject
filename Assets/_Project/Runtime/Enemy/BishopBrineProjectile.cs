using System.Collections.Generic;
using UnityEngine;
using Whisper.Core;
using Whisper.Presentation;

namespace Whisper.Enemy
{
    public sealed class BishopBrineProjectile : MonoBehaviour
    {
        public sealed class Volley { public bool Hit; }
        private BishopP1Attack _owner;
        private Health _source, _target;
        private Volley _volley;
        private Vector2 _direction;
        private float _age;
        private bool _ended;
        private SpriteRenderer _renderer;
        private static Sprite _sprite;
        private readonly List<RaycastHit2D> _hits = new();
        public static BishopBrineProjectile Create(BishopP1Attack owner, Health source, Health target,
            Volley volley, Vector2 origin, Vector2 direction)
        {
            var root = new GameObject("Brine prayer projectile");
            root.transform.SetParent(owner.transform.parent, true);
            root.transform.position = origin;
            var visual = new GameObject("Prayer orb"); visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = Vector3.up * 1.2f;
            visual.transform.localScale = Vector3.one * 2f;
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = OrbSprite();
            renderer.sortingLayerID = owner.GetComponent<SpriteRenderer>().sortingLayerID;
            var result = root.AddComponent<BishopBrineProjectile>();
            result._owner = owner; result._source = source; result._target = target;
            result._volley = volley; result._direction = direction.normalized;
            result._renderer = renderer;
            return result;
        }
        private static Sprite OrbSprite()
        {
            if (_sprite != null) return _sprite;
            var texture = new Texture2D(12, 12, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "Brine prayer pixel orb" };
            var pixels = new Color32[144];
            for (int y = 0; y < 12; y++) for (int x = 0; x < 12; x++)
            {
                var radius = (new Vector2(x, y) - new Vector2(5.5f, 5.5f)).sqrMagnitude;
                pixels[y * 12 + x] = radius > 29 ? new Color32(0, 0, 0, 0) : radius > 18 ? new Color32(17, 31, 36, 255) :
                    radius < 4 ? new Color32(222, 170, 76, 255) : new Color32(94, 153, 152, 255);
            }
            texture.SetPixels32(pixels); texture.Apply(false, true);
            return _sprite = Sprite.Create(texture, new Rect(0, 0, 12, 12), Vector2.one * .5f, 32);
        }
        private void Update()
        {
            if (_ended) return;
            if (_owner == null || !_owner.HandlesPhaseOne || !_source.isActiveAndEnabled || _source.IsDead || _target == null || _target.IsDead)
            { Cancel(); return; }
            if (Time.deltaTime <= 0) return;
            _age += Time.deltaTime;
            if (_age >= 1.6f) { Cancel(); return; }
            var origin = (Vector2)transform.position;
            var travel = 4.5f * Time.deltaTime;
            Physics2D.CircleCast(origin, .16f, _direction, new ContactFilter2D { useTriggers = false }, _hits, travel);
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
                if (nearest.collider.GetComponentInParent<Health>() == _target) _owner.ProjectileHit(_target, _volley);
                Cancel(); return;
            }
            transform.position = origin + _direction * travel;
            _renderer.sortingOrder = YSortRenderer.CalculateSortingOrder(transform.position.y, 1000, 100);
        }
        public void Cancel()
        {
            if (_ended) return;
            _ended = true;
            _owner?.ProjectileEnded(this);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
        private void OnDestroy() { if (!_ended) _owner?.ProjectileEnded(this); }
    }
}
