"""Check art regressions which the live SpriteRenderer tests cannot observe."""
import json, subprocess
from pathlib import Path
import numpy as np
from PIL import Image
from prepare_pixelfx import ROOT, RES, read, write

failures=[]; trails=[]
for c in read(RES/'CA01WeaponTrails/manifest.json')['clips']:
    sh=Image.open(RES/(c['resource']+'.png')).convert('RGBA')
    for i,visible in enumerate(c['visible']):
        w,h=c['width'],c['height']
        f=sh.crop((i%4*w,i//4*h,i%4*w+w,i//4*h+h))
        a=np.array(f)[:,:,3]
        if not visible:
            if a.max(): failures.append(f"{c['name']}:{i}: leaked into windup/recovery")
            continue
        edge=int(max(a[0].max(),a[-1].max(),a[:,0].max(),a[:,-1].max()))
        y,x=np.nonzero(a>=64)
        length=float(np.hypot(x.max()-x.min(),y.max()-y.min())) if len(x) else 0
        if edge>=32: failures.append(f"{c['name']}:{i}: visible arc clipped by canvas")
        # The current hook animation has several held poses and jumps across the torso.
        # A local cutting trail must stay on the visible head, including held frames.
        tip_x=c['tipX'][i]+c['padX']; tip_y=c['tipY'][i]+c['padY']
        distance=np.hypot(x-tip_x,y-tip_y)
        if not len(distance) or min(distance)>3 or length<7:
            failures.append(f"{c['name']}:{i}: detached or missing hook contact")
        elif not c['sourceClip'].startswith('charge_release') and max(distance)>46:
            failures.append(f"{c['name']}:{i}: smear bridges a discontinuous weapon pose")
        trails.append(dict(clip=c['name'],frame=i,extentPixels=round(length,2),edgeAlpha=edge))

diagonal=0
for c in read(RES/'M2CharacterDiagonals/manifest.json')['clips']:
    if not c.get('trailResource'): continue
    for i,visible in enumerate(c['visible']):
        a=np.array(Image.open(RES/c['trailResource']/f'frame_{i:04}.png').convert('RGBA'))[:,:,3]
        if visible:
            diagonal+=1
            if max(a[0].max(),a[-1].max(),a[:,0].max(),a[:,-1].max())>=32:
                failures.append(f"{c['action']}_{c['direction']}:{i}: diagonal arc clipped")
        elif a.max(): failures.append(f"{c['action']}_{c['direction']}:{i}: leaked into recovery")

projectiles=[]
for name in ('brine_orb','echo_wave'):
    c=next(c for c in read(RES/'PixelVfxTrial/manifest.json')['clips'] if c['name']==name)
    sh=Image.open(RES/(c['resource']+'.png')).convert('RGBA'); areas=[]
    w,h=c['width'],c['height']
    for i in range(c['count']):
        a=np.array(sh.crop((i%4*w,i//4*h,i%4*w+w,i//4*h+h)))[:,:,3]
        areas.append(int(np.count_nonzero(a>=160)))
    if min(areas)<80: failures.append(name+': visible core collapses during flight')
    projectiles.append(dict(name=name,minimumCorePixels=min(areas)))

dash={}
for name in ('CA01DashTrail.cs',):
    rel='Assets/_Project/Runtime/Presentation/'+name
    dash[name]=(ROOT/rel).read_bytes()==subprocess.check_output(['git','show','HEAD:'+rel],cwd=ROOT)
for i in range(8):
    rel=f'Assets/_Project/Resources/PixelVfxTrial/dash_{i}.png'
    dash[f'dash_{i}']=(ROOT/rel).read_bytes()==subprocess.check_output(['git','show','HEAD:'+rel],cwd=ROOT)
dash['dash_dust']=(RES/'PixelVfxTrial/dash_dust.png').read_bytes()==subprocess.check_output(
    ['git','show','HEAD:Assets/_Project/Resources/PixelVfxTrial/dust.png'],cwd=ROOT)
if not all(dash.values()): failures.append('original dash changed')
report=dict(passed=not failures,failures=failures,visibleCardinalFrames=len(trails),visibleDiagonalFrames=diagonal,
            trails=trails,projectiles=projectiles,originalDashUnchanged=dash)
write(ROOT/'docs/evidence/pixelfx-polish-2026-12-01/art-regressions.json',report)
print(json.dumps({k:v for k,v in report.items() if k!='trails'},ensure_ascii=False))
raise SystemExit(1 if failures else 0)
