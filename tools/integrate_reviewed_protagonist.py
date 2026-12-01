"""Register reviewed movement keyframes into the existing CA01 frame slots.

Never invent intermediate poses. Nearest keyframe sampling retains the original
slot counts and durations, with the explicitly recorded reduced visual cadence.
Unselected animations, texture import metadata, gameplay and VFX remain intact.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import shutil
from pathlib import Path

import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont

PROJECT = Path(__file__).resolve().parents[1]
RES = PROJECT / 'Assets/_Project/Resources'
SOURCE = PROJECT / 'gdd/design/art/source/protagonist_unify_2026_12_01'
EVIDENCE = PROJECT / 'docs/evidence/protagonist-unify-2026-12-01'
EXPORT = PROJECT.parent / 'exports/protagonist-integration-2026-12-01'
BUNDLE = Path(r'C:\Users\Lenovo\Desktop\protagonist-unify-tasks\protagonist-unify-tasks')
REVIEW = PROJECT.parent / 'exports/protagonist-review-2026-12-01'
SELECTED = ['01_walk_s', '02_walk_e', '04_run_s', '05_run_e', '07_run_se',
            '08_run_sw', '11_dash_s', '12_dash_e', '14_dash_se', '15_dash_sw']
FONT = ImageFont.truetype(r'C:\Windows\Fonts\msyh.ttc', 18)
TITLE = ImageFont.truetype(r'C:\Windows\Fonts\msyh.ttc', 25)

def read(path): return json.loads(path.read_text(encoding='utf-8-sig'))
def write(path, value):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest()
def pixel_sha(im): return hashlib.sha256(im.convert('RGBA').tobytes()).hexdigest()

def prepare():
    SOURCE.mkdir(parents=True, exist_ok=True)
    tasks = read(BUNDLE/'tasks_meta.json')['tasks']
    review = {r['task']:r for r in read(REVIEW/'review.json')['tasks']}
    records=[]
    for t in tasks:
        if t['task_id'] not in SELECTED: continue
        r=review[t['task_id']]
        assert r['status']=='保留候选'
        src=BUNDLE/'outputs'/r['file']
        dest=SOURCE/(t['task_id']+'.png')
        if not dest.exists(): shutil.copy2(src,dest)
        assert sha(src)==sha(dest), 'Archived source differs from supplied source'
        records.append(dict(**t,source_id=r['source_id'],source_file=dest.name,
                            supplied_filename=r['file'],source_sha256=sha(dest)))
    if not (SOURCE/'reference.png').exists():
        shutil.copy2(BUNDLE/'00_参考图_图一原稿.png',SOURCE/'reference.png')
    write(SOURCE/'selected-tasks.json',dict(date='2026-12-01',tasks=records,
        provenance='User-supplied Jimeng sheets and canonical reference; selected after visual review.',
        rejected='All other tasks retain existing runtime assets. Attack sheets omit original contact frame 6.',
        timing='Original runtime counts and fps retained. Supplied 6/8 poses are nearest-sampled using frame_indices; no synthesized in-betweens.'))

def mask(image):
    rgba=np.asarray(image.convert('RGBA'))
    result=(rgba[:,:,3]>127) if rgba[:,:,3].min()<255 else rgba[:,:,:3].min(axis=2)<230
    count, labels, stats, _=cv2.connectedComponentsWithStats(result.astype(np.uint8),connectivity=8)
    areas=stats[1:,cv2.CC_STAT_AREA]
    if not len(areas): raise ValueError('No foreground')
    keep=np.flatnonzero(areas>=max(3,int(areas.max()*.0007)))+1
    return np.isin(labels,keep)

def geometry(m):
    ys,xs=np.nonzero(m)
    top,bottom=int(ys.min()),int(ys.max())
    band=m[top:top+max(8,round((bottom-top+1)*.25))]
    cx=float(np.median(np.nonzero(band)[1]))
    half=max(5,round((bottom-top+1)*.28))
    body=m[:,max(0,round(cx)-half):min(m.shape[1],round(cx)+half)]
    foot=int(np.nonzero(body)[0].max())
    return dict(cx=cx,foot=foot,height=foot-top+1,bbox=[int(xs.min()),top,int(xs.max())+1,bottom+1])

def cuts(profile,parts):
    n=len(profile); out=[0]
    for i in range(1,parts):
        ideal=n*i/parts; radius=n/parts*.18
        lo=max(out[-1]+1,round(ideal-radius));hi=min(n,round(ideal+radius))
        values=profile[lo:hi];best=np.arange(lo,hi)[values==values.min()]
        out.append(int(best[np.argmin(abs(best-ideal))]))
    return out+[n]

def downsample(rgb,m,scale):
    h,w=m.shape
    out=np.zeros((max(1,round(h*scale)),max(1,round(w*scale)),4),dtype=np.uint8)
    for y in range(out.shape[0]):
        y0=min(h-1,round(y/scale));y1=min(h,max(y0+1,round((y+1)/scale)))
        for x in range(out.shape[1]):
            x0=min(w-1,round(x/scale));x1=min(w,max(x0+1,round((x+1)/scale)))
            selected=m[y0:y1,x0:x1]
            if selected.mean()>=.45:
                out[y,x,:3]=np.median(rgb[y0:y1,x0:x1][selected],axis=0).astype(np.uint8)
                out[y,x,3]=255
    return Image.fromarray(out)

def runtime(t):
    move={(c['action'],c['direction']):c for c in read(RES/'MovementFerry/movement-manifest.json')['clips']}
    if (t['action'],t['direction']) in move:
        spec=move[(t['action'],t['direction'])]
        paths=sorted((RES/spec['resource']).glob('*.png'))
        assert len(paths)==spec['count']==t['orig_count']
        return spec,[Image.open(p).convert('RGBA') for p in paths],paths,False
    suffix={'s':'f','e':'s','n':'b'}[t['direction']]
    spec=next(c for c in read(RES/'CA01VideoTrial/manifest.json')['clips'] if c['name']==t['action']+'_'+suffix)
    path=RES/(spec['resource']+'.png');im=Image.open(path).convert('RGBA')
    frames=[im.crop((i%4*256,i//4*160,(i%4+1)*256,(i//4+1)*160)) for i in range(spec['count'])]
    assert len(frames)==t['orig_count']
    return spec,frames,[path],True

def backup(paths):
    # Snapshot current working bytes, including any user changes; never use git HEAD as a backup.
    allpaths=set(paths)
    allpaths.update(p.with_name(p.name+'.meta') for p in paths)
    for p in allpaths:
        dest=EXPORT/'before'/p.relative_to(PROJECT)
        if not dest.exists():
            dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,dest)

def originals(t,paths,sheet):
    if sheet:
        im=Image.open(EXPORT/'before'/paths[0].relative_to(PROJECT)).convert('RGBA')
        return [im.crop((i%4*256,i//4*160,(i%4+1)*256,(i//4+1)*160)) for i in range(t['orig_count'])]
    return [Image.open(EXPORT/'before'/p.relative_to(PROJECT)).convert('RGBA') for p in paths]

def extract(t,old):
    src=SOURCE/t['source_file'];assert sha(src)==t['source_sha256']
    im=Image.open(src).convert('RGB');fg=mask(im)
    xs=cuts(fg.sum(axis=0),t['cols']);ys=cuts(fg.sum(axis=1),t['rows'])
    oldg=[geometry(mask(old[i])) for i in t['frame_indices']]
    parts=[];ratios=[]
    for i,g in enumerate(oldg):
        row,col=divmod(i,t['cols']);p=im.crop((xs[col],ys[row],xs[col+1],ys[row+1]));m=mask(p)
        ng=geometry(m);x0,y0,x1,y1=ng['bbox']
        parts.append((np.asarray(p)[y0:y1,x0:x1],m[y0:y1,x0:x1]))
        ratios.append(g['height']/ng['height'])
    scale=float(np.median(ratios));keys=[];checks=[]
    for i,((rgb,m),g) in enumerate(zip(parts,oldg)):
        p=downsample(rgb,m,scale);ng=geometry(np.asarray(p)[:,:,3]>0)
        x=round(g['cx']-ng['cx']);y=g['foot']-ng['foot']
        f=Image.new('RGBA',(256,160));f.paste(p,(x,y))
        clipped=int((np.asarray(p)[:,:,3]>0).sum()-(np.asarray(f)[:,:,3]>0).sum())
        assert clipped==0,(t['task_id'],i,'clipping')
        actual=geometry(np.asarray(f)[:,:,3]>0)
        assert actual['foot']==g['foot'] and abs(actual['cx']-g['cx'])<=1
        assert set(np.unique(np.asarray(f)[:,:,3]))<={0,255}
        keys.append(f);checks.append(dict(keyframe=i+1,original_index=t['frame_indices'][i],
                                         bbox=actual['bbox'],foot_y=actual['foot'],source_foot_y=g['foot'],
                                         head_center_x=actual['cx'],source_head_center_x=g['cx'],clipped_pixels=0))
    # Cyclic distance accounts for the wrap interval; a tie holds the previous pose.
    indices=t['frame_indices'];count=t['orig_count'];selection=[]
    for i in range(count):
        def rank(j):
            if not t['loop']:return (abs(i-indices[j]),0 if indices[j]<=i else 1,j)
            past=(i-indices[j])%count;future=(indices[j]-i)%count
            return (min(past,future),0 if past<=future else 1,j)
        selection.append(min(range(len(indices)),key=rank))
    frames=[keys[j] for j in selection]
    return frames,keys,dict(scale=scale,column_cuts=xs,row_cuts=ys,keyframe_checks=checks,
                           runtime_slot_to_keyframe=[j+1 for j in selection])

def compare(t,old,keys):
    w=8*256;h=410
    im=Image.new('RGB',(w,h),'#202734');d=ImageDraw.Draw(im)
    d.text((12,7),t['task_id']+' / '+t['source_id']+' · 上：接入前 / 下：新关键帧',font=TITLE,fill='white')
    for row,frames in enumerate([[old[i] for i in t['frame_indices']],keys]):
        for i,f in enumerate(frames):
            bg=Image.new('RGBA',(256,160),'#7c8992');bg.alpha_composite(f)
            im.paste(bg.convert('RGB'),(i*256,55+row*175))
    im.save(EXPORT/(t['task_id']+'-compare.png'))

def build(selected,apply):
    EXPORT.mkdir(parents=True,exist_ok=True)
    all_resources=[p for folder in ['CA01VideoTrial','MovementFerry','CA01WeaponTrails','M2CharacterDiagonals','ActionPack04','PixelVfxTrial']
                   for p in (RES/folder).rglob('*') if p.is_file()]
    baseline=EVIDENCE/'baseline-hashes.json'
    if not baseline.exists(): write(baseline,{p.relative_to(PROJECT).as_posix():sha(p) for p in all_resources})
    records=[]
    for t in read(SOURCE/'selected-tasks.json')['tasks']:
        if t['task_id'] not in selected:continue
        spec,current,paths,sheet=runtime(t);backup(paths);old=originals(t,paths,sheet)
        frames,keys,checks=extract(t,old);compare(t,old,keys)
        folder=EXPORT/'candidate'/t['task_id'];folder.mkdir(parents=True,exist_ok=True)
        for i,f in enumerate(frames):f.save(folder/f'frame_{i:03d}.png',optimize=True)
        if apply:
            if sheet:
                im=Image.open(EXPORT/'before'/paths[0].relative_to(PROJECT)).convert('RGBA')
                for i,f in enumerate(frames):im.paste(f,(i%4*256,i//4*160))
                im.save(paths[0],optimize=True)
            else:
                for p,f in zip(paths,frames):f.save(p,optimize=True)
        records.append(dict(task=t['task_id'],source_id=t['source_id'],source_sha256=t['source_sha256'],
                            resource=spec['resource'],count=spec['count'],fps=spec['fps'],
                            supplied_keyframes=t['new_count'],runtime_paths=[p.relative_to(PROJECT).as_posix() for p in paths],
                            original_pixel_hashes=[pixel_sha(f) for f in old],new_pixel_hashes=[pixel_sha(f) for f in frames],**checks))
    write(EXPORT/('applied.json' if apply else 'candidate.json'),dict(applied=apply,clips=records))
    if apply:write(EVIDENCE/'integration.json',dict(date='2026-12-01',selected_tasks=[r['task'] for r in records],clips=records,
        original_count_and_fps_preserved=True,source_keyframes_nearest_sampled=True,
        visual_cadence='6/8 supplied key poses, not the original 12/16/17 unique poses.',
        all_other_assets='Untouched; verify against baseline-hashes.json.',
        current_acceptance='Use reviewed safe movement sequences. Keep rejected, changed-angle and missing sequences unchanged. Preserve current attacks because supplied sparse keys omit contact frame 6 and have unmeasured new weapon tips.'))
    print(json.dumps(dict(applied=apply,clips=len(records),runtime_slots=sum(r['count'] for r in records),
                          keys=sum(r['supplied_keyframes'] for r in records)),ensure_ascii=False))

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('--apply',action='store_true')
    parser.add_argument('--task',action='append');parser.add_argument('--prepare',action='store_true')
    args=parser.parse_args()
    if args.prepare:prepare()
    build(args.task or SELECTED,args.apply)
