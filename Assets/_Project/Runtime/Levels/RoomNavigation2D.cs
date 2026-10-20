using System;
using System.Collections.Generic;
using UnityEngine;

namespace Whisper.Levels
{
    /// <summary>Shared, static room geometry in world coordinates; paths use collider-foot centres.</summary>
    public sealed class RoomNavigation2D : MonoBehaviour
    {
        private RoomPathfinder _paths;
        public bool IsConfigured => _paths != null;

        public void Configure(Vector2[] worldOuter, Vector2[][] worldObstacles)
            => _paths = new RoomPathfinder(worldOuter, worldObstacles);

        public bool IsWalkable(Vector2 point, float radius)
            => _paths != null && _paths.IsWalkable(point, radius);

        public bool HasLineOfSight(Vector2 from, Vector2 to, float radius)
            => _paths != null && _paths.HasLineOfSight(from, to, radius);

        public bool TryGetRecoveryPoint(Vector2 from, float radius, out Vector2 point)
        {
            point = from;
            return _paths != null && _paths.TryGetRecoveryPoint(from, radius, out point);
        }

        /// <summary>Clears the supplied list. Success excludes the start and includes the reachable goal.</summary>
        public bool TryFindPath(Vector2 from, Vector2 to, float radius, List<Vector2> path)
        {
            if (_paths != null) return _paths.TryFindPath(from, to, radius, path);
            path.Clear();
            return false;
        }
    }

    /// <summary>Radius-aware grid A*, with exact segment clearance and shared grids per body size.</summary>
    public sealed class RoomPathfinder
    {
        private const float CellSize = .3f;
        private const float RadiusStep = .025f;
        private const float ContactTolerance = .00001f;
        private readonly Vector2[] _outer;
        private readonly Vector2[][] _obstacles;
        private readonly Vector2 _min;
        private readonly int _width, _height;
        private readonly Dictionary<int, Grid> _grids = new();
        private static readonly int[] StepX = { -1, 0, 1, -1, 1, -1, 0, 1 };
        private static readonly int[] StepY = { -1, -1, -1, 0, 0, 1, 1, 1 };

        private sealed class Grid
        {
            public readonly float Radius;
            public readonly bool[] Walkable, EdgesReady;
            public readonly byte[] Edges;
            public readonly int[] Seen, Closed, Parent;
            public readonly float[] Cost;
            public readonly List<OpenEntry> Open = new();
            public int Search;
            public Grid(int count, float radius)
            {
                Radius = radius;
                Walkable = new bool[count]; EdgesReady = new bool[count]; Edges = new byte[count];
                Seen = new int[count]; Closed = new int[count]; Parent = new int[count]; Cost = new float[count];
            }
        }

        private readonly struct OpenEntry
        {
            public readonly int Index;
            public readonly float Score;
            public OpenEntry(int index, float score) { Index = index; Score = score; }
        }

        public RoomPathfinder(Vector2[] worldOuter, Vector2[][] worldObstacles)
        {
            if (worldOuter == null || worldOuter.Length < 3)
                throw new ArgumentException("A navigation boundary needs at least three points.", nameof(worldOuter));
            _outer = (Vector2[])worldOuter.Clone();
            var obstacles = new List<Vector2[]>();
            if (worldObstacles != null)
                foreach (var polygon in worldObstacles)
                    if (polygon != null && polygon.Length >= 3) obstacles.Add((Vector2[])polygon.Clone());
            _obstacles = obstacles.ToArray();
            var min = _outer[0];
            var max = min;
            foreach (var point in _outer) { min = Vector2.Min(min, point); max = Vector2.Max(max, point); }
            _min = min;
            _width = Mathf.CeilToInt((max.x - min.x) / CellSize) + 1;
            _height = Mathf.CeilToInt((max.y - min.y) / CellSize) + 1;
        }

        public bool IsWalkable(Vector2 point, float radius)
        {
            radius = Mathf.Max(0f, radius);
            if (!Inside(point, _outer) || !ClearsEdges(point, point, _outer, radius)) return false;
            foreach (var polygon in _obstacles)
                if (Inside(point, polygon) || !ClearsEdges(point, point, polygon, radius)) return false;
            return true;
        }

        public bool HasLineOfSight(Vector2 from, Vector2 to, float radius)
        {
            radius = Mathf.Max(0f, radius);
            if (!IsWalkable(from, radius) || !IsWalkable(to, radius)) return false;
            if (!ClearsEdges(from, to, _outer, radius)) return false;
            foreach (var polygon in _obstacles)
                if (!ClearsEdges(from, to, polygon, radius)) return false;
            return true;
        }

        /// <summary>Resolve only shallow physics contact slop, moving away from every overlapping edge.</summary>
        public bool TryGetRecoveryPoint(Vector2 from, float radius, out Vector2 point)
        {
            point = from;
            var relaxed = Mathf.Max(0f, radius - .035f);
            if (IsWalkable(from, radius) || !IsWalkable(from, relaxed)) return false;
            for (var step = 1; step <= 4; step++)
                for (var direction = 0; direction < 32; direction++)
                {
                    var angle = direction * Mathf.PI / 16f;
                    var candidate = from + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (.04f * step);
                    if (!IsWalkable(candidate, radius + .005f) || !HasLineOfSight(from, candidate, relaxed)) continue;
                    if (!ContactImproves(from, candidate, _outer, radius)) continue;
                    var safe = true;
                    foreach (var obstacle in _obstacles)
                        if (!ContactImproves(from, candidate, obstacle, radius)) { safe = false; break; }
                    if (!safe) continue;
                    point = candidate;
                    return true;
                }
            return false;
        }

        private static bool ContactImproves(Vector2 from, Vector2 to, Vector2[] polygon, float radius)
        {
            var required = radius * radius;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                var a = polygon[j]; var b = polygon[i];
                var nearest = NearestPoint(from, a, b);
                if ((from - nearest).sqrMagnitude + ContactTolerance < required)
                {
                    // Distance to a segment is convex; a nonnegative initial derivative prevents deeper contact.
                    if (Vector2.Dot(to - from, from - nearest) < -.0000001f) return false;
                }
                else if (!ClearsSegment(from, to, a, b, required)) return false;
            }
            return true;
        }

        public bool TryFindPath(Vector2 from, Vector2 to, float radius, List<Vector2> path)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            path.Clear();
            radius = Mathf.Max(0f, radius);
            if (!IsWalkable(from, radius)) return false;
            if (HasLineOfSight(from, to, radius)) { path.Add(to); return true; }
            var grid = GetGrid(radius);
            var start = FindAnchor(from, radius, grid, true);
            // A player near a wall may fit where a larger enemy does not: stop at a safe approach point.
            var exactGoal = IsWalkable(to, radius);
            var goal = FindAnchor(to, radius, grid, exactGoal);
            if (start < 0 || goal < 0) return false;
            grid.Open.Clear();
            if (++grid.Search == int.MaxValue)
            {
                Array.Clear(grid.Seen, 0, grid.Seen.Length);
                Array.Clear(grid.Closed, 0, grid.Closed.Length);
                grid.Search = 1;
            }
            grid.Seen[start] = grid.Search;
            grid.Cost[start] = 0f;
            grid.Parent[start] = -1;
            Push(grid.Open, new OpenEntry(start, Vector2.Distance(Position(start), Position(goal))));
            while (grid.Open.Count > 0)
            {
                var current = Pop(grid.Open).Index;
                if (grid.Closed[current] == grid.Search) continue;
                if (current == goal)
                {
                    var raw = new List<Vector2>();
                    for (var step = goal; step >= 0; step = grid.Parent[step]) raw.Add(Position(step));
                    raw.Reverse();
                    if (exactGoal) raw.Add(to);
                    var previous = from;
                    for (var i = 0; i < raw.Count;)
                    {
                        var furthest = raw.Count - 1;
                        while (furthest > i && !HasLineOfSight(previous, raw[furthest], radius)) furthest--;
                        if (!HasLineOfSight(previous, raw[furthest], radius)) { path.Clear(); return false; }
                        path.Add(raw[furthest]);
                        previous = raw[furthest];
                        i = furthest + 1;
                    }
                    return path.Count > 0;
                }
                grid.Closed[current] = grid.Search;
                var edges = AllowedEdges(current, grid);
                for (var direction = 0; direction < 8; direction++)
                {
                    if ((edges & (1 << direction)) == 0) continue;
                    var next = current + StepX[direction] + StepY[direction] * _width;
                    if (grid.Closed[next] == grid.Search) continue;
                    var cost = grid.Cost[current] + (StepX[direction] != 0 && StepY[direction] != 0 ? 1.41421356f : 1f) * CellSize;
                    if (grid.Seen[next] == grid.Search && cost >= grid.Cost[next]) continue;
                    grid.Seen[next] = grid.Search;
                    grid.Cost[next] = cost;
                    grid.Parent[next] = current;
                    Push(grid.Open, new OpenEntry(next, cost + Vector2.Distance(Position(next), Position(goal))));
                }
            }
            return false;
        }

        private Grid GetGrid(float radius)
        {
            var key = Mathf.CeilToInt(radius / RadiusStep);
            if (_grids.TryGetValue(key, out var grid)) return grid;
            grid = new Grid(_width * _height, key * RadiusStep + .02f);
            for (var i = 0; i < grid.Walkable.Length; i++) grid.Walkable[i] = IsWalkable(Position(i), grid.Radius);
            _grids.Add(key, grid);
            return grid;
        }

        private int FindAnchor(Vector2 point, float radius, Grid grid, bool exact)
        {
            var cx = Mathf.RoundToInt((point.x - _min.x) / CellSize);
            var cy = Mathf.RoundToInt((point.y - _min.y) / CellSize);
            var closest = -1;
            var best = float.PositiveInfinity;
            // Local connectors do not teleport across walls or to an unrelated island.
            var reach = Mathf.CeilToInt((radius + CellSize * 2f) / CellSize);
            for (var y = Mathf.Max(0, cy - reach); y <= Mathf.Min(_height - 1, cy + reach); y++)
                for (var x = Mathf.Max(0, cx - reach); x <= Mathf.Min(_width - 1, cx + reach); x++)
                {
                    var index = y * _width + x;
                    if (!grid.Walkable[index]) continue;
                    var candidate = Position(index);
                    var distance = (candidate - point).sqrMagnitude;
                    if (distance >= best || !HasLineOfSight(candidate, point, exact ? radius : 0f)) continue;
                    best = distance;
                    closest = index;
                }
            return closest;
        }

        private byte AllowedEdges(int index, Grid grid)
        {
            if (grid.EdgesReady[index]) return grid.Edges[index];
            grid.EdgesReady[index] = true;
            var x = index % _width;
            var y = index / _width;
            for (var direction = 0; direction < 8; direction++)
            {
                var nx = x + StepX[direction];
                var ny = y + StepY[direction];
                if (nx < 0 || ny < 0 || nx >= _width || ny >= _height) continue;
                var next = ny * _width + nx;
                if (grid.Walkable[next] && HasLineOfSight(Position(index), Position(next), grid.Radius))
                    grid.Edges[index] |= (byte)(1 << direction);
            }
            return grid.Edges[index];
        }

        private Vector2 Position(int index) => _min + new Vector2(index % _width, index / _width) * CellSize;

        private static bool Inside(Vector2 point, Vector2[] polygon)
        {
            var inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                var a = polygon[i]; var b = polygon[j];
                if ((a.y > point.y) != (b.y > point.y) &&
                    point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside;
        }

        private static bool ClearsEdges(Vector2 from, Vector2 to, Vector2[] polygon, float radius)
        {
            var required = radius * radius;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
                if (!ClearsSegment(from, to, polygon[j], polygon[i], required)) return false;
            return true;
        }

        private static bool ClearsSegment(Vector2 from, Vector2 to, Vector2 a, Vector2 b, float requiredSquared)
        {
            if (SegmentsIntersect(from, to, a, b)) return false;
            var distance = Mathf.Min(PointSegmentDistanceSquared(from, a, b), PointSegmentDistanceSquared(to, a, b));
            distance = Mathf.Min(distance, PointSegmentDistanceSquared(a, from, to));
            distance = Mathf.Min(distance, PointSegmentDistanceSquared(b, from, to));
            return distance + ContactTolerance >= requiredSquared;
        }

        private static float PointSegmentDistanceSquared(Vector2 point, Vector2 a, Vector2 b)
            => (point - NearestPoint(point, a, b)).sqrMagnitude;

        private static Vector2 NearestPoint(Vector2 point, Vector2 a, Vector2 b)
        {
            var offset = b - a;
            var t = offset.sqrMagnitude > .0000001f ? Mathf.Clamp01(Vector2.Dot(point - a, offset) / offset.sqrMagnitude) : 0f;
            return a + offset * t;
        }

        private static bool SegmentsIntersect(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            var ab = b - a; var cd = d - c;
            var determinant = Cross(ab, cd);
            if (Mathf.Abs(determinant) < .0000001f)
                return PointSegmentDistanceSquared(c, a, b) < .00000001f || PointSegmentDistanceSquared(d, a, b) < .00000001f ||
                    PointSegmentDistanceSquared(a, c, d) < .00000001f || PointSegmentDistanceSquared(b, c, d) < .00000001f;
            var t = Cross(c - a, cd) / determinant;
            var u = Cross(c - a, ab) / determinant;
            return t >= 0f && t <= 1f && u >= 0f && u <= 1f;
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        private static void Push(List<OpenEntry> heap, OpenEntry entry)
        {
            heap.Add(entry);
            var index = heap.Count - 1;
            while (index > 0)
            {
                var parent = (index - 1) / 2;
                if (heap[parent].Score <= entry.Score) break;
                heap[index] = heap[parent];
                index = parent;
            }
            heap[index] = entry;
        }

        private static OpenEntry Pop(List<OpenEntry> heap)
        {
            var first = heap[0];
            var last = heap[heap.Count - 1];
            heap.RemoveAt(heap.Count - 1);
            if (heap.Count == 0) return first;
            var index = 0;
            while (index * 2 + 1 < heap.Count)
            {
                var child = index * 2 + 1;
                if (child + 1 < heap.Count && heap[child + 1].Score < heap[child].Score) child++;
                if (heap[child].Score >= last.Score) break;
                heap[index] = heap[child];
                index = child;
            }
            heap[index] = last;
            return first;
        }
    }
}
