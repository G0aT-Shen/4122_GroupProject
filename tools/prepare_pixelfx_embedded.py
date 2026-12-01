"""Replace luminous VFX baked into Bishop actor frames, preserving the body pixels.

Production source frames live in gdd/design/art/source/pixelfx_registration, so a
rebuild never samples an already processed output. Requires Pillow, numpy, OpenCV.
"""
from pathlib import Path
import argparse, hashlib, json, math
import shutil
import cv2
import numpy as np
from PIL import Image,ImageDraw
from prepare_pixelfx import ROOT,RES,Library,NEAREST,UPSTREAM,write

SOURCE=ROOT/'gdd/design/art/source/pixelfx_registration'
BEAMS={'e':[((298,196),(510,164))],
       'n':[((229,176),(169,1)),((278,184),(344,1))],
       's':[((195,212),(126,504)),((317,207),(388,506))]}

# Consecutive source frames with a visible beam (including the small fade-out tips).
GAZE_FRAMES = {'e': (9, 20), 'n': (11, 22), 's': (9, 21)}
GAZE_DONORS = {'e': 8, 'n': 10, 's': 8}

def clean_gaze(original, direction, index):
    """Restore only the old ray and its fringe from adjacent unlit actor pixels."""
    first, last = GAZE_FRAMES[direction]
    if not first <= index <= last:
        return None, 0
    name = Path('BishopP3Attacks') / ('gaze_' + direction) / f'frame_{GAZE_DONORS[direction]:03d}.png'
    donor_path = SOURCE / name
    donor = np.array(Image.open(donor_path if donor_path.exists() else RES / name).convert('RGBA'))
    actor = np.array(original)
    output = actor.copy()
    rows, cols = actor.shape[:2]
    # Matching includes the silhouette. Boundary colors in a transparent texel
    # are irrelevant, and would otherwise bias the registration.
    donor[donor[:,:,3] == 0] = 0
    target = actor.copy()
    target[target[:,:,3] == 0] = 0
    for start, end in BEAMS[direction]:
        lane = np.zeros((rows, cols), np.uint8)
        cv2.line(lane, start, end, 255, 49)
        bright = (target[:,:,0] >= 168) & (target[:,:,3] > 0) & (lane > 0)
        # Rays are opaque textured strokes. Include their darker outline even
        # where it overlaps the staff, hands, or the edge of the head.
        stroke = cv2.dilate(bright.astype(np.uint8), np.ones((7, 7), np.uint8))
        actor_halo = cv2.dilate(donor[:,:,3], np.ones((27, 27), np.uint8))
        stroke |= ((actor_halo == 0) & (target[:,:,3] > 0)).astype(np.uint8)
        stroke &= (lane > 0).astype(np.uint8)
        yy, xx = np.nonzero(stroke)
        if not len(xx):
            continue
        # Find the translation of the clean local pose at successive points
        # along the ray. Nearest-neighbour copying keeps the authored pixels.
        a = np.array(start)
        b = np.array(end)
        length = np.linalg.norm(b - a)
        axis = (b - a) / length
        distances = np.arange(-12, length + 16, 12)
        offsets = []
        for distance in distances:
            x, y = np.rint(a + distance * axis).astype(int)
            x = np.clip(x, 40, cols - 41)
            y = np.clip(y, 40, rows - 41)
            ys, xs = slice(y - 25, y + 26), slice(x - 25, x + 26)
            patch = target[ys, xs]
            cover = (stroke[ys, xs] == 0) & (patch[:,:,3] > 0)
            if np.count_nonzero(cover) < 35:
                offsets.append(offsets[-1] if offsets else (0, 0))
                continue
            search = donor[y - 37:y + 38, x - 37:x + 38]
            scores = cv2.matchTemplate(search, patch, cv2.TM_SQDIFF, mask=cover.astype(np.uint8))
            _, _, best, _ = cv2.minMaxLoc(scores)
            offsets.append((best[0] - 12, best[1] - 12))
        along = (xx - a[0]) * axis[0] + (yy - a[1]) * axis[1]
        dx, dy = np.array(offsets).T
        sx = np.clip(xx + np.rint(np.interp(along, distances, dx)).astype(int), 0, cols - 1)
        sy = np.clip(yy + np.rint(np.interp(along, distances, dy)).astype(int), 0, rows - 1)
        output[yy, xx] = donor[sy, sx]
    changed = int(np.count_nonzero(np.any(actor != output, axis=2)))
    return (Image.fromarray(output), changed) if changed else (None, 0)

def embedded(lib,original,clip,i):
    if clip['key'].startswith('gaze_'):
        return clean_gaze(original, clip['direction'], i)
    windup=clip.get('windupFrames',clip.get('parts',[{'frames':0}])[0]['frames'])
    if i<windup: return None,0
    a=np.array(original).astype(np.int16); r,g,b,alpha=[a[:,:,j] for j in range(4)]
    out=original.copy(); removed=np.zeros(alpha.shape,np.uint8)
    overlays=[]
    # Cold luminous clusters are separate from the muted teal body/bronze weapon.
    cold=((g>180)&(b>155)&(alpha>8)).astype(np.uint8)
    count,labels,stats,_=cv2.connectedComponentsWithStats(cold,8)
    for k in range(1,count):
        x,y,w,h,area=stats[k]
        if area<100 or max(w,h)<40: continue
        cluster=labels==k
        source='enemy_rend' if clip['key'].startswith('claw_rend') else 'enemy_slash'
        f=lib.sample(source,.04+(i%7)/7*.25)
        if h>w*1.4: f=f.rotate(90,NEAREST,expand=True)
        f=f.resize((int(w),int(h)),NEAREST)
        # The body behind a baked smear does not exist in the source image.
        # Use its authored coverage as a registration matte, then replace its
        # energy/shading with the upstream render, instead of cutting holes
        # through the character or inventing a second detached crescent.
        patch=Image.new('RGBA',(int(w),int(h)))
        ramp=[(17,31,39),(30,53,64),(45,81,88),(67,119,117),(109,161,154),(174,208,186),(224,232,206)]
        for yy in range(int(h)):
            for xx in range(int(w)):
                gx,gy=int(x)+xx,int(y)+yy
                if labels[gy,gx]!=k: continue
                old=original.getpixel((gx,gy)); rr,gg,bb,aa=old
                lum=max(rr,gg,bb)/255
                color=ramp[min(6,round(lum*6))]
                sampled=f.getpixel((xx,yy))
                if sampled[3]>64: color=tuple(round(color[k]*.55+sampled[k]*.45) for k in range(3))
                patch.putpixel((xx,yy),(*color,aa)); removed[gy,gx]=255
        overlays.append((patch,(int(x),int(y))))
    if not overlays: return None,0
    data=np.array(out)
    data[removed>0]=0
    out=Image.fromarray(data)
    for f,point in overlays: out.alpha_composite(f,point)
    # Build a narrow rim from the actual PixelFX trail. Opaque body and staff
    # pixels always win, including where the arc passes behind the hands.
    distance, nearest = cv2.distanceTransformWithLabels(
        (removed == 0).astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
    pixels = np.array(out)
    palette = np.zeros((int(nearest.max()) + 1, 4), np.uint8)
    palette[nearest[removed > 0]] = pixels[removed > 0]
    rim = (alpha == 0) & (distance <= 6)
    pixels[rim] = palette[nearest[rim]]
    pixels[rim, 3] = np.rint(pixels[rim, 3] * (1 - distance[rim] / 8)).astype(np.uint8)
    return Image.fromarray(pixels),int(np.count_nonzero(removed))

def main():
    p=argparse.ArgumentParser();p.add_argument('--preview-only',action='store_true');args=p.parse_args()
    lib=Library(ROOT/'Temp/pixelfx-source-renders'); entries=[]; picks={}
    for phase in (1,2,3):
        manifest=RES/f'BishopP{phase}Attacks/clips.json'
        m=json.loads(manifest.read_text(encoding='utf-8-sig'))
        for clip in m['clips']:
            clip=dict(clip)
            clip.setdefault('key',clip.get('attack','')+'_'+clip.get('direction',''))
            if not any(k in clip['key'] for k in ('sweep','claw_rend','gaze')): continue
            for i,path in enumerate(sorted((manifest.parent/clip['key']).glob('*.png'))):
                rel=path.relative_to(RES); source=SOURCE/rel
                original=Image.open(source if source.exists() else path).convert('RGBA')
                image,removed=embedded(lib,original,clip,i)
                if image is None:
                    if not args.preview_only and source.exists(): shutil.copyfile(source,path)
                    continue
                label=f'P{phase} {clip["key"]}'
                if label not in picks or removed>picks[label][2]: picks[label]=(original.copy(),image.copy(),removed)
                if not args.preview_only:
                    if not source.exists():
                        source.parent.mkdir(parents=True,exist_ok=True); source.write_bytes(path.read_bytes())
                    image.save(path,optimize=True)
                    entries.append(dict(resource=str(rel).replace('\\','/'),sourceSha256=hashlib.sha256(source.read_bytes()).hexdigest(),removedPixels=removed))
    out=Image.new('RGB',(1024,290*math.ceil(len(picks)/2)),(20,26,34));d=ImageDraw.Draw(out)
    for j,(name,(before,after,_)) in enumerate(picks.items()):
        x=j%2*512;y=j//2*290;d.text((x+3,y+4),name+' | before / PixelFX',fill='white')
        for offset,im in ((0,before),(256,after)):
            im=im.resize((256,256),NEAREST);out.paste(im,(x+offset,y+30),im)
    folder=ROOT/'docs/evidence/pixelfx-2026-12-01';folder.mkdir(parents=True,exist_ok=True)
    out.save(folder/'embedded-comparison.png')
    if not args.preview_only: write(SOURCE/'manifest.json',dict(upstream=UPSTREAM,frames=entries))
    print(f'{len(entries)} embedded actor VFX frames processed; {len(picks)} representative comparisons.')

if __name__=='__main__':main()
