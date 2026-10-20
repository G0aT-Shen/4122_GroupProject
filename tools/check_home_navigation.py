"""Offline equivalent of the Home PlayMode .48-radius/.25-grid swept path check.

Uses exact 2D segment distances, including the shoreline EdgeCollider2D .08 radius.
This supplements, but does not replace, the real Physics2D PlayMode check.
Shen Hanyang, 2026-10-20.
"""
from collections import deque
import json
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[1]
RADIUS = .48 * 48
EDGE_RADIUS = .08 * 48
STEP = .25 * 48


def vertices(value):
    return np.array([(p['x'], p['y']) for p in value], dtype=float)


def cross(a, b):
    return a[..., 0] * b[..., 1] - a[..., 1] * b[..., 0]


def point_segment(p, a, b):
    delta = b - a
    t = np.clip(np.sum((p-a)*delta, axis=-1) / np.sum(delta*delta, axis=-1), 0, 1)
    return np.sqrt(np.sum((p - (a + t[..., None]*delta))**2, axis=-1))


def inside(points, polygon):
    result = np.zeros(len(points), dtype=bool)
    for a, b in zip(polygon, np.roll(polygon, -1, axis=0)):
        if abs(b[1]-a[1]) < 1e-10:
            continue
        result ^= ((a[1] > points[:, 1]) != (b[1] > points[:, 1])) & (
            points[:, 0] < (b[0]-a[0])*(points[:, 1]-a[1])/(b[1]-a[1])+a[0])
    return result


def check(layout):
    shore = vertices(layout['walkablePolygonPx']['points'])
    polygons = [vertices(row['points']) for row in layout['obstacles']]
    starts = np.concatenate([shore] + polygons)
    ends = np.concatenate([np.roll(poly, -1, axis=0) for poly in [shore]+polygons])
    radii = np.array([RADIUS+EDGE_RADIUS]*len(shore) + [RADIUS]*(len(starts)-len(shore)))
    names = ['shoreline']*len(shore)
    for row, poly in zip(layout['obstacles'], polygons):
        names += [row['id']]*len(poly)

    def clear(points):
        points = np.array(points, dtype=float).reshape((-1, 2))
        result = np.ones(len(points), dtype=bool)
        for i in range(0, len(points), 512):
            p = points[i:i+512]
            dist = point_segment(p[:, None], starts[None], ends[None])
            free = np.all(dist > radii[None], axis=1)
            for polygon in polygons:
                free &= ~inside(p, polygon)
            result[i:i+512] = free
        return result

    def sweep(from_points, to_points):
        from_points = np.array(from_points, dtype=float).reshape((-1, 2))
        to_points = np.array(to_points, dtype=float).reshape((-1, 2))
        result = clear(from_points) & clear(to_points)
        a, b = starts[None], ends[None]
        for i in range(0, len(from_points), 512):
            p, q = from_points[i:i+512, None], to_points[i:i+512, None]
            zero = np.all(p == q, axis=(1, 2))
            delta = q-p
            # Avoid 0/0 for same-point sweeps; the point-clear result handles them.
            safe_q = q.copy()
            safe_q[zero, 0, 0] += .000001
            distances = np.minimum.reduce([
                point_segment(p, a, b), point_segment(q, a, b),
                point_segment(a, p, safe_q), point_segment(b, p, safe_q)])
            intersects = (cross(delta, a-p)*cross(delta, b-p) <= 0) & (
                cross(b-a, p-a)*cross(b-a, q-a) <= 0)
            intersects &= np.all((np.maximum(p, q) >= np.minimum(a, b)) &
                                 (np.maximum(a, b) >= np.minimum(p, q)), axis=-1)
            intersects[zero] = False
            distances[intersects] = 0
            result[i:i+512] &= np.all(distances > radii[None], axis=1)
        return result

    width, height = layout['canvasPx']
    nx, ny = int(width/STEP)+1, int(height/STEP)+1
    grid = np.array([(x*STEP, height-y*STEP) for x in range(nx) for y in range(ny)])
    free = clear(grid).reshape((nx, ny))
    x_neighbors = sweep(grid.reshape(nx, ny, 2)[:-1].reshape(-1, 2),
                        grid.reshape(nx, ny, 2)[1:].reshape(-1, 2)).reshape(nx-1, ny)
    y_neighbors = sweep(grid.reshape(nx, ny, 2)[:, :-1].reshape(-1, 2),
                        grid.reshape(nx, ny, 2)[:, 1:].reshape(-1, 2)).reshape(nx, ny-1)

    def cell(point):
        return round(point[0]/STEP), round((height-point[1])/STEP)

    def world(index):
        return index[0]*STEP, height-index[1]*STEP

    start_px = (layout['arrivalPx']['x'], layout['arrivalPx']['y'])
    start = cell(start_px)
    assert free[start] and sweep([start_px], [world(start)])[0], 'Arrival grid connection is blocked.'
    visited = {start}
    pending = deque([start])
    while pending:
        x, y = pending.popleft()
        for dx, dy in [(0, 1), (1, 0), (0, -1), (-1, 0)]:
            next_cell = x+dx, y+dy
            xx, yy = next_cell
            if not (0 <= xx < nx and 0 <= yy < ny) or next_cell in visited or not free[next_cell]:
                continue
            connected = x_neighbors[min(x, xx), y] if dx else y_neighbors[x, min(y, yy)]
            if connected:
                visited.add(next_cell)
                pending.append(next_cell)

    reports = []
    targets = [(row['id'], row['pointPx']) for row in layout['stations']]
    targets.append(('boarding', layout['boat']['boardingPx']))
    for name, point in targets:
        p = (point['x'], point['y'])
        center = cell(p)
        near = [world((center[0]+x, center[1]+y)) for x in range(-2, 3) for y in range(-2, 3)
                if (center[0]+x, center[1]+y) in visited]
        reachable = bool(near and np.any(sweep(near, [p]*len(near))))
        distances = point_segment(np.array(p)[None], starts, ends)
        blocker = int(np.argmin(distances-radii))
        reports.append(dict(id=name, point=list(p), clear=bool(clear([p])[0]), reachable=reachable,
                            nearestCollider=names[blocker], clearancePx=round(float(distances[blocker]), 3),
                            requiredClearancePx=round(float(radii[blocker]), 3)))
    return dict(radiusWorld=.48, shoreEdgeRadiusWorld=.08, gridStepWorld=.25,
                continuousCircleSweeps=True, visitedCells=len(visited), targets=reports), visited, free


if __name__ == '__main__':
    layout = json.loads((ROOT/'Assets/_Project/Resources/Home/layout.json').read_text(encoding='utf-8'))
    report, visited, free = check(layout)
    print(json.dumps(report, ensure_ascii=False, indent=2))
    output = ROOT/'gdd/design/art/source/home_2026_10_20/exports/runtime/navigation-check.json'
    output.write_text(json.dumps(report, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
    if not all(row['clear'] and row['reachable'] for row in report['targets']):
        raise SystemExit(1)
