"""Prepare only the twelve missing diagonal character clips; preserve legacy art.

Source registration is fixed per video. This tool does not generate poses or
modify combat timings. Selection and runtime installation are explicit stages.
"""
from pathlib import Path
import argparse
import hashlib
import json
import shutil
import sys

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / '.codex/unity-mcp-local/entrance-python'))
import cv2

REVIEW = ROOT.parent / '_reviews/M2_Combat_and_Deity_2026-11-15'
INPUT = REVIEW / 'M2_Combat_and_Deity'
SOURCE = ROOT / 'gdd/design/art/source/m2_character_diagonals_2026_11_15'
WORK = ROOT / 'Temp/M2CharacterIntegration/processed'
EVIDENCE = ROOT / 'docs/evidence/current/m2-character-diagonals-2026-11-15'
OUTPUT = ROOT / 'Assets/_Project/Resources/M2CharacterDiagonals'
ACTIONS = ('charge', 'charge_release', 'hit')
DIRECTIONS = ('ne', 'nw', 'sw', 'se')


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def matte(rgb):
    data = rgb.astype(np.int16)
    border = np.concatenate((data[:24, :80].reshape(-1, 3), data[:24, -80:].reshape(-1, 3)))
    background = np.median(border, axis=0)
    distance = np.max(np.abs(data - background), axis=2)
    mask = (distance > 33).astype('uint8')
    mask[:4] = 0; mask[-4:] = 0; mask[:, :4] = 0; mask[:, -4:] = 0
    mask = cv2.morphologyEx(mask, cv2.MORPH_OPEN, np.ones((2, 2), np.uint8))
    count, labels, stats, _ = cv2.connectedComponentsWithStats(mask, 8)
    main = 1 + int(np.argmax(stats[1:, cv2.CC_STAT_AREA]))
    near = cv2.dilate((labels == main).astype('uint8'), np.ones((15, 15), np.uint8))
    supported = set(np.unique(labels[near > 0])) - {0}
    keep = {main} | {int(i) for i in supported if stats[i, cv2.CC_STAT_AREA] >= 35}
    result = np.isin(labels, list(keep)).astype('uint8')
    result = cv2.morphologyEx(result, cv2.MORPH_CLOSE, np.ones((2, 2), np.uint8))
    rgba = np.dstack((rgb, result * 255))
    rgba[result == 0, :3] = 0
    return Image.fromarray(rgba)


def registration(standing):
    alpha = np.asarray(standing)[:, :, 3] > 0
    yy, xx = np.where(alpha)
    top, bottom = int(yy.min()), int(yy.max()) + 1
    lower = alpha.copy(); lower[:top + int((bottom-top)*.86)] = False
    fy, fx = np.where(lower)
    return {'anchor': [float(np.median(fx)), int(fy.max()) + 1],
            'scale': 116 / (bottom-top), 'standingBbox': list(standing.getbbox()),
            'targetStandingHeight': 116, 'frameSize': [256, 160],
            'pixelsPerUnit': 48, 'pivot': [128, 28]}


def render(frame, reg):
    scale = reg['scale']; x, y = reg['anchor']
    return frame.transform((256, 160), Image.Transform.AFFINE,
                           (1/scale, 0, x-128/scale, 0, 1/scale, y-132/scale),
                           resample=Image.Resampling.NEAREST)


def match_identity(frame, profile):
    """One fixed direction-wide size/palette correction, after matte cleanup.

    The existing foot registration is the anchor. Weapon points use the same
    pixel-centre transform below; legacy textures and renderer tint stay intact.
    """
    sx, sy = profile['scaleX'], profile['scaleY']
    frame = frame.transform((256,160), Image.Transform.AFFINE,
                            (1/sx,0,128-128/sx,0,1/sy,132-132/sy),
                            resample=Image.Resampling.NEAREST)
    pixels = np.array(frame)
    rgb = pixels[:,:,:3].astype(float)
    luma = rgb @ np.array([.2126,.7152,.0722])
    cool = np.clip((rgb[:,:,2]-rgb[:,:,0]+3)/10,0,1)
    result = rgb.copy()
    for kind, weight in [('cloth',cool),('warm',1-cool)]:
        spec = profile['colourTransform'][kind]
        delta = np.stack([np.interp(luma,spec['luma'],np.array(spec['rgbDelta'])[:,c]) for c in range(3)],axis=2)
        result += delta*weight[:,:,None]
    result = np.clip(np.rint(result),0,255)
    finish = profile['clothFinish']
    luma = result @ np.array([.2126,.7152,.0722])
    weight = np.clip((result[:,:,2]-result[:,:,0]+3)/10,0,1)*np.interp(luma,finish['luma'],finish['weight'])
    result += weight[:,:,None]*np.array(finish['rgbDelta'])
    pixels[:,:,:3] = np.clip(np.rint(result),0,255).astype('uint8')
    pixels[pixels[:,:,3]==0,:3] = 0
    return Image.fromarray(pixels)


def match_weapon_point(point, profile):
    return [round((value+.5-anchor)*scale+anchor-.5)
            for value,anchor,scale in zip(point,(128,132,128,132),
                (profile['scaleX'],profile['scaleY'],profile['scaleX'],profile['scaleY']))]


def board(frames, indices, path, label):
    columns = 6
    image = Image.new('RGB', (columns*256, ((len(indices)+columns-1)//columns)*184), '#26333e')
    draw = ImageDraw.Draw(image)
    for j, i in enumerate(indices):
        x, y = j % columns * 256, j // columns * 184
        draw.text((x+6, y+4), f'{label} [{i}]', fill='#eadbb3')
        draw.line((x, y+24+132, x+255, y+24+132), fill='#6d817b')
        image.paste(frames[i], (x, y+24), frames[i])
    path.parent.mkdir(parents=True, exist_ok=True)
    image.save(path)


def prepare(action, direction):
    key = f'{action}_{direction}'
    work = WORK / key; work.mkdir(parents=True, exist_ok=True)
    path = SOURCE / 'videos' / f'H-{action}-{direction}.mp4'
    path.parent.mkdir(parents=True, exist_ok=True)
    if not path.exists():
        shutil.copy2(INPUT / '2_H_Videos' / path.name, path)
    capture = cv2.VideoCapture(str(path))
    fps = capture.get(cv2.CAP_PROP_FPS)
    frames = []
    while True:
        success, bgr = capture.read()
        if not success:
            break
        frames.append(matte(cv2.cvtColor(bgr, cv2.COLOR_BGR2RGB)))
    expected = int(capture.get(cv2.CAP_PROP_FRAME_COUNT)); capture.release()
    assert len(frames) == expected and fps == 30, (key, len(frames), expected, fps)
    anchor_frame = len(frames)-1 if action == 'charge_release' else 0
    reg = registration(frames[anchor_frame]); reg['anchorFrame'] = anchor_frame
    normalized = []
    stats = []
    for i, source in enumerate(frames):
        frame = render(source, reg)
        frame.save(work / f'{i:04d}.png')
        box = frame.getbbox()
        normalized.append(frame)
        stats.append({'sourceFrame': i, 'bbox': box, 'opaque': int(np.count_nonzero(np.asarray(frame)[:, :, 3]))})
    overview = sorted(set(range(0, len(frames), max(1, len(frames)//24))) | {len(frames)-1})
    board(normalized, overview, work/'overview.png', key)
    for start in range(0, len(frames), 30):
        board(normalized, list(range(start, min(start+30, len(frames)))), work/f'contact-{start:04d}.png', key)
    record = {'key': key, 'source': str(path.relative_to(ROOT)).replace('\\', '/'),
              'sourceSha256': sha(path), 'sourceCount': len(frames), 'sourceFps': fps,
              'registration': reg, 'alpha': 'binary neutral-background key with connected silhouette support',
              'fixedTransform': True, 'frames': stats, 'runtimeIntegrated': False}
    (work/'processing.json').write_text(json.dumps(record, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
    print(json.dumps({k:v for k,v in record.items() if k != 'frames'}, ensure_ascii=False), flush=True)


def select(install=False):
    selection = json.loads((SOURCE/'selection.json').read_text(encoding='utf-8-sig'))
    identity = json.loads((SOURCE/'identity-match.json').read_text(encoding='utf-8-sig'))
    planned = {}
    factors = {d: 1.0 for d in DIRECTIONS}
    for key, indices in selection['clips'].items():
        action, direction = key.rsplit('_', 1)
        assert action in ACTIONS and direction in DIRECTIONS
        work = WORK/key
        record = json.loads((work/'processing.json').read_text(encoding='utf-8-sig'))
        assert sha(ROOT/record['source']) == record['sourceSha256'], key
        reg = record['registration'].copy()
        capture = cv2.VideoCapture(str(ROOT/record['source']))
        frames = []
        for i in indices:
            capture.set(cv2.CAP_PROP_POS_FRAMES, i)
            ok, bgr = capture.read(); assert ok, (key, i)
            frames.append(matte(cv2.cvtColor(bgr, cv2.COLOR_BGR2RGB)))
        capture.release()
        fx, fy = reg['anchor']; scale = reg['scale']
        for frame in frames:
            x0,y0,x1,y1 = frame.getbbox()
            scale = min(scale, 126/max(1,fx-x0), 126/max(1,x1-fx), 130/max(1,fy-y0), 26/max(1,y1-fy))
        factors[direction] = min(factors[direction], scale/reg['scale'])
        planned[key] = (indices, frames, reg, record)
    manifest = {'version': 1, 'scope': selection['scope'], 'clips': []}
    provenance = {'archiveSha256': selection['archiveSha256'], 'scope': selection['scope'],
                  'wholeDirectionSafetyFactors': factors, 'identityMatch': identity, 'clips': []}
    EVIDENCE.mkdir(parents=True, exist_ok=True)
    for key, (indices, raw, reg, record) in planned.items():
        action, direction = key.rsplit('_', 1)
        reg['scale'] *= factors[direction]
        normalized = [render(frame, reg) for frame in raw]
        if action == 'charge_release':
            # Remove neutral detached floor scratches outside the boot band.
            for j, frame in enumerate(normalized):
                pixels = np.array(frame)
                yy, xx = np.indices((160,256))
                colour = pixels[:,:,:3].astype(np.int16)
                marks = (yy > 124) & (abs(xx-128) > 23) & ((colour.max(2)-colour.min(2)) < 14) & (colour.mean(2) > 105)
                pixels[marks] = 0; normalized[j] = Image.fromarray(pixels)
        cleanup_counts = []
        for cleanup in selection.get('localMatteCleanup', {}).get(key, []):
            x0,y0,x1,y1 = cleanup['box']
            for j in cleanup['frames']:
                pixels = np.array(normalized[j]); colour = pixels[y0:y1,x0:x1,:3].astype(np.int16)
                mask = ((colour.max(2)-colour.min(2)) < cleanup['maxChroma']) & (colour.mean(2) > cleanup['minMean']) & (colour.mean(2) < cleanup['maxMean'])
                cleanup_counts.append({'outputFrame': j, 'removedPixels': int(np.count_nonzero(mask)), 'reason': cleanup['reason']})
                pixels[y0:y1,x0:x1][mask] = 0; normalized[j] = Image.fromarray(pixels)
        # Cleanup boxes are measured in the original registration. Correct all
        # twelve clips with a fixed profile only after that source-space cleanup.
        profile = identity['directions'][direction]
        normalized = [match_identity(frame,profile) for frame in normalized]
        for frame in normalized:
            x0,y0,x1,y1 = frame.getbbox()
            assert x0 > 0 and y0 > 0 and x1 < 256 and y1 < 160, (key, frame.getbbox())
        board(normalized, list(range(len(normalized))), EVIDENCE/(key+'-frames.png'), key)
        for j, frame in enumerate(normalized):
            (WORK/key/'selected').mkdir(exist_ok=True)
            frame.save(WORK/key/'selected'/f'frame_{j:04d}.png')
        fps = 6/.22 if action == 'hit' else 12/.56 if action == 'charge_release' else 24
        previews = []
        for frame in normalized:
            bg = Image.new('RGB', (256,160), '#26333e'); bg.paste(frame, (0,0), frame)
            previews.append(bg.resize((768,480), Image.Resampling.NEAREST))
        previews[0].save(EVIDENCE/(key+'.gif'), save_all=True, append_images=previews[1:],
                         duration=[max(20,round(1000/fps))]*len(previews), loop=0, disposal=2)
        entry = {'action': action, 'direction': direction, 'count': len(normalized), 'fps': fps,
                 'resource': f'{OUTPUT.name}/{key}/frames', 'source': record['source']}
        if install:
            target = OUTPUT/key/'frames'; target.mkdir(parents=True, exist_ok=True)
            for j, frame in enumerate(normalized): frame.save(target/f'frame_{j:04d}.png')
            if action == 'charge_release':
                from prepare_ca01_weapon_trails import trail
                measured = [match_weapon_point(point,profile) for point in selection['weaponPoints'][direction]]
                assert len(measured) == 3
                points = [measured[0]]*6 + measured + [measured[-1]]*3
                overlays = []
                target = OUTPUT/key/'trail'; target.mkdir(parents=True, exist_ok=True)
                for j, frame in enumerate(normalized):
                    overlay = trail(frame, points, j, 6, 8, 3)
                    overlay.save(target/f'frame_{j:04d}.png'); overlays.append(overlay)
                entry.update(contactFrame=6, activeEndFrame=8, trailResource=f'{OUTPUT.name}/{key}/trail',
                             tipX=[p[2] for p in points], tipY=[p[3] for p in points],
                             visible=[o.getbbox() is not None for o in overlays])
                combined = []
                for frame, overlay in zip(normalized, overlays):
                    merged = Image.new('RGBA',(256,160),'#26333e'); merged.alpha_composite(overlay); merged.alpha_composite(frame)
                    combined.append(merged)
                board(combined, list(range(len(combined))), EVIDENCE/(key+'-registered.png'), key)
        manifest['clips'].append(entry)
        provenance['clips'].append({'key': key, 'source': record['source'], 'sourceSha256': record['sourceSha256'],
                                    'sourceFrameCount': record['sourceCount'], 'sourceFrames': indices,
                                    'registration': reg, 'fixedTransform': True,
                                    'identityProfile': direction,
                                    'localMatteCleanup': cleanup_counts,
                                    'normalizedHashes': [hashlib.sha256(f.tobytes()).hexdigest() for f in normalized]})
    if install:
        (OUTPUT/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n', encoding='utf-8')
    (SOURCE/'integration.json').write_text(json.dumps(provenance,ensure_ascii=False,indent=2)+'\n', encoding='utf-8')
    print(json.dumps({'selectedClips': len(planned), 'safetyFactors': factors, 'installed': install}, ensure_ascii=False))


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--directions', nargs='+', choices=DIRECTIONS, default=['se'])
    parser.add_argument('--select', action='store_true')
    parser.add_argument('--install', action='store_true')
    args = parser.parse_args()
    if args.select or args.install:
        select(args.install); return
    for direction in args.directions:
        for action in ACTIONS:
            prepare(action, direction)


if __name__ == '__main__':
    main()
