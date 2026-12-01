using System.Collections.Generic;
using UnityEngine;
using Whisper.Levels;

namespace Whisper.Enemy
{
    /// <summary>Use actual static colliders and the room's radius-aware paths.</summary>
    internal sealed class BishopArenaSafety
    {
        private readonly RoomNavigation2D _navigation;
        private readonly Collider2D[] _covers = new Collider2D[128], _spots = new Collider2D[32];
        private readonly List<RaycastHit2D> _hits = new();
        private readonly List<Vector2> _path = new();
        private readonly bool[] _walkable = new bool[1089], _seen = new bool[1089];
        private readonly int[] _queue = new int[1089];
        private static readonly ContactFilter2D Filter = new() { useTriggers = false };
        public BishopArenaSafety(RoomNavigation2D navigation) { _navigation = navigation; }
        private static bool Wall(Collider2D collider) => collider != null &&
            (collider.attachedRigidbody == null || collider.attachedRigidbody.bodyType == RigidbodyType2D.Static);
        public bool Blocked(Vector2 from, Vector2 to)
        {
            var delta = to - from;
            Physics2D.Raycast(from, delta.normalized, Filter, _hits, delta.magnitude);
            foreach (var hit in _hits) if (Wall(hit.collider)) return true;
            return false;
        }
        public float VisibleRange(Vector2 from, Vector2 direction, float range)
        {
            Physics2D.Raycast(from, direction, Filter, _hits, range);
            foreach (var hit in _hits) if (Wall(hit.collider)) range = Mathf.Min(range, hit.distance);
            return range;
        }
        private bool Clear(Vector2 point, float radius)
        {
            if (_navigation != null && _navigation.IsConfigured && !_navigation.IsWalkable(point, radius)) return false;
            int count = Physics2D.OverlapCircle(point, radius, Filter, _spots);
            if (count == _spots.Length) return false;
            for (int i = 0; i < count; i++) if (Wall(_spots[i])) return false;
            return true;
        }
        public bool TryPounce(Vector2 from, Vector2 requested, float radius, out Vector2 landing)
        {
            var delta = Vector2.ClampMagnitude(requested - from, 2.6f);
            landing = from;
            if (delta.sqrMagnitude < .000001f) return false;
            Physics2D.CircleCast(from, radius, delta.normalized, Filter, _hits, delta.magnitude + .04f);
            float distance = delta.magnitude;
            foreach (var hit in _hits)
                if (Wall(hit.collider)) distance = Mathf.Min(distance, Mathf.Max(0, hit.distance - .04f));
            // Walk the whole swept volume, including room boundaries without physics colliders.
            int steps = Mathf.Max(1, Mathf.CeilToInt(distance / .08f));
            for (int i = 1; i <= steps; i++)
            {
                var point = from + delta.normalized * (distance * i / steps);
                if (!Clear(point, radius)) break;
                landing = point;
            }
            return Vector2.Distance(from, landing) >= .2f;
        }
        public Vector2 SafePounceStep(Vector2 from, Vector2 to, float radius)
        {
            if ((to - from).sqrMagnitude < .000001f) return from;
            TryPounce(from, to, radius, out var safe);
            return safe;
        }
        public bool TryCover(Vector2 boss, Vector2 player, float radius, float speed, Rect? water,
            out Vector2 cover, out float windup)
        {
            cover = player; windup = 0;
            float best = float.PositiveInfinity;
            int count = Physics2D.OverlapCircle(boss, 8, Filter, _covers);
            for (int i = 0; i < count; i++)
            {
                var collider = _covers[i];
                if (!Wall(collider)) continue;
                var bounds = collider.bounds;
                // Reject room-wide boundary bounds; their outside faces cannot be cover.
                if (bounds.size.x > 8 || bounds.size.y > 8) continue;
                for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++)
                {
                    if (x == 0 && y == 0) continue;
                    var point = (Vector2)bounds.center + new Vector2(x * (bounds.extents.x + radius + .18f),
                        y * (bounds.extents.y + radius + .18f));
                    if (!Clear(point, radius) || !Blocked(boss, point) ||
                        !Blocked(boss, point + Vector2.right * radius) || !Blocked(boss, point - Vector2.right * radius)) continue;
                    if (!PathLength(player, point, radius, water, out var length) || length >= best) continue;
                    best = length; cover = point;
                }
            }
            if (float.IsInfinity(best)) return false;
            windup = Mathf.Max(1.2f, best / Mathf.Max(.5f, speed) + .4f);
            return windup <= 2.6f;
        }
        private bool PathLength(Vector2 from, Vector2 to, float radius, Rect? water, out float length)
        {
            length = 0;
            if (_navigation != null && _navigation.IsConfigured)
            { if (!_navigation.TryFindPath(from, to, radius, _path)) return false; }
            else
            {
                var delta = to - from;
                Physics2D.CircleCast(from, radius, delta.normalized, Filter, _hits, delta.magnitude);
                foreach (var hit in _hits) if (Wall(hit.collider)) return false;
                _path.Clear(); _path.Add(to);
            }
            var previous = from;
            foreach (var point in _path)
            {
                if (water.HasValue && Touches(previous, point, water.Value, radius)) return false;
                length += Vector2.Distance(previous, point); previous = point;
            }
            return true;
        }
        private static bool Touches(Vector2 from, Vector2 to, Rect water, float radius)
        {
            water = Rect.MinMaxRect(water.xMin - radius, water.yMin - radius, water.xMax + radius, water.yMax + radius);
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from, to) / .15f));
            for (int i = 0; i <= steps; i++) if (water.Contains(Vector2.Lerp(from, to, i / (float)steps))) return true;
            return false;
        }
        public bool TryTide(Vector2 boss, Vector2 player, Vector2 facing, float radius, out Rect water)
        {
            // Place the strip beyond the player's committed position: it pressures
            // retreat while retaining a dry approach to the boss's front.
            float halfExtent = Mathf.Abs(facing.x) > .5f ? 1.5f : .325f;
            var center = player + facing * (halfExtent + radius * 2 + .5f);
            water = new Rect(center - new Vector2(1.5f, .325f), new Vector2(3, .65f));
            if (Vector2.Distance(boss, player) < 3.2f) return false;
            foreach (var corner in new[] { water.min, water.max, new Vector2(water.xMin, water.yMax), new Vector2(water.xMax, water.yMin) })
                if (!Clear(corner, .12f)) return false;
            // A dry route with twice the player's radius preserves two-body-width clearance.
            var origin = boss - Vector2.one * 8;
            int total = 0, wet = 0;
            for (int y = 0; y < 33; y++) for (int x = 0; x < 33; x++)
            {
                int index = y * 33 + x;
                var point = origin + new Vector2(x, y) * .5f;
                bool accessible = _navigation == null || !_navigation.IsConfigured || _navigation.IsWalkable(point, radius);
                if (accessible) { total++; if (water.Contains(point)) wet++; }
                _walkable[index] = Clear(point, radius * 2) && !Touches(point, point, water, radius * 2);
                _seen[index] = false;
            }
            if (total == 0 || wet > total * .25f) return false;
            int start = Index(player, origin), goal = Index(boss + facing * 1.5f, origin);
            if (!_walkable[start] || !_walkable[goal]) return false;
            int head = 0, tail = 0;
            _queue[tail++] = start; _seen[start] = true;
            while (head < tail)
            {
                int current = _queue[head++];
                if (current == goal) return true;
                int cx = current % 33, cy = current / 33;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                {
                    int x = cx + dx, y = cy + dy;
                    if (x < 0 || x >= 33 || y < 0 || y >= 33 || dx == 0 && dy == 0) continue;
                    int next = y * 33 + x;
                    if (_seen[next] || !_walkable[next]) continue;
                    var a = origin + new Vector2(cx, cy) * .5f;
                    var b = origin + new Vector2(x, y) * .5f;
                    if (_navigation != null && _navigation.IsConfigured && !_navigation.HasLineOfSight(a, b, radius * 2)) continue;
                    if (Touches(a, b, water, radius * 2) || Blocked(a, b)) continue;
                    _seen[next] = true; _queue[tail++] = next;
                }
            }
            return false;
        }
        private static int Index(Vector2 point, Vector2 origin) =>
            Mathf.Clamp(Mathf.RoundToInt((point.y - origin.y) * 2), 0, 32) * 33 + Mathf.Clamp(Mathf.RoundToInt((point.x - origin.x) * 2), 0, 32);
    }
}
