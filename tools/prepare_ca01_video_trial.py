"""Prepare the current CA-01 frame library from the reviewed source videos.

Input videos keep their original identity/weapon imperfections. This script only
selects authored poses, removes the constant background, registers the entire
source plane once from its standing pose, and retimes it for the existing game.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import math
from pathlib import Path
import sys

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "tmp/ca01-video-review/deps"))
import imageio_ffmpeg
from scipy import ndimage

INPUT = ROOT / "tmp/ca01-video-review/batch_input"
OUT = ROOT / "Assets/_Project/Resources/CA01VideoTrial"
EVIDENCE = ROOT / "docs/evidence/current/ca01-video-trial-2026-10-18"
W, H, PPU = 256, 160, 48
FOOT = (128, 132)
STANDING_HEIGHT = 116

# Source seconds were selected against the 30-clip visual review/contact sheets.
# Output strike frame 6 is always the readable contact pose (frame 6 / 12 = .5).
# Oversized one-frame trails are skipped; malformed solid weapons are documented.
KEYS = {
    "attack_f": [1.04,1.25,1.42,1.58,1.88,2.08,2.708,2.875,3.04,3.33,3.54,3.79],
    "attack_b": [1.25,1.38,1.46,1.58,1.75,1.875,2.50,2.71,3.04,3.33,3.54,3.79],
    "attack_s": [1.04,1.17,1.29,1.46,1.79,2.08,2.50,2.71,2.92,3.125,3.25,3.46],
    "attack2_f": [1.25,1.29,1.33,1.38,1.46,1.67,2.08,2.50,3.08,3.25,3.375,3.54],
    "attack2_b": [1.04,1.125,1.21,1.33,1.54,1.92,2.375,2.625,2.79,3.58,3.83,3.96],
    "attack2_s": [0.875,0.917,0.958,1.0,1.125,1.25,1.5,1.625,2.54,2.92,3.25,3.5],
    "attack3_f": [1.33,1.46,1.625,1.79,2.08,2.5,2.75,2.92,3.125,3.375,3.625,3.96],
    "attack3_b": [1.125,1.29,1.46,1.625,1.875,2.29,2.75,2.96,3.125,3.46,3.75,4.08],
    "attack3_s": [1.0,1.125,1.25,1.375,1.54,1.75,2.042,2.25,2.92,3.375,3.625,4.08],
    "charge_f": [1.33,1.375,1.46,1.54,1.625,1.75,1.875,2.0,2.125,2.29,2.5,2.71],
    "charge_b": [1.25,1.375,1.46,1.54,1.625,1.75,1.875,2.0,2.125,2.29,2.5,2.71],
    "charge_s": [1.0,1.125,1.25,1.375,1.46,1.54,1.625,1.75,1.875,2.0,2.125,2.29],
    "charge_release_f": [2.71,2.75,2.79,2.833,2.875,2.917,2.96,3.125,3.375,3.75,4.0,4.25],
    "charge_release_b": [2.71,2.75,2.79,2.833,2.875,2.917,3.0,3.125,3.375,3.75,4.0,4.25],
    "charge_release_s": [2.917,3.0,3.083,3.125,3.167,3.208,3.333,3.5,3.917,4.083,4.25,4.417],
    "dash_b": [1.04,1.125,1.25,1.417,1.667,2.25,2.75,2.917,3.125,3.333],
    "dash_f": [1.46,1.54,1.625,1.75,1.917,2.375,2.875,3.0,3.25,3.54],
    "dash_s": [1.625,1.75,1.833,1.917,2.125,2.5,2.875,3.0,3.167,3.375],
    "hit_f": [1.5,1.625,1.792,2.917,3.0,3.125],
    "hit_b": [1.25,1.375,1.5,2.5,2.75,2.96],
    "hit_s": [1.375,1.5,1.667,3.167,3.5,3.875],
    "interact_f": [1.125,1.25,1.375,1.625,2.0,2.75,2.917,3.167],
    "interact_b": [1.96,2.083,2.208,2.375,2.75,3.375,3.625,3.875],
    "interact_s": [1.5,1.625,1.792,1.917,2.25,3.167,3.5,3.75],
}
DEATH_RANGES = {"f": (1.667,3.75), "b":(1.333,3.917), "s":(1.667,3.917)}

NOTES = {
    "walk_s": "Small stride and merged boots remain from source; loop is a trial.",
    "run_f": "Source grip/shaft length drifts; weapon was not repainted.",
    "run_s": "Source hook remains deployed in running poses; temporary source defect.",
    "attack": "C-grade source trial: weapon shape and directional reading remain imperfect. Oversized transient trail poses excluded; no rigid-weapon reconstruction claimed.",
    "attack2": "C-grade source trial: hook resembles a clamp and shaft length drifts. Body motion retained for reversible comparison; weapon not reconstructed.",
    "attack3_f": "Source grip/hook inconsistency retained; detached ground debris removed by connected-component mask.",
    "attack3_b": "C-grade source trial: heavy impact points behind/sideways rather than up. Visual comparison only, gameplay hit direction is unchanged.",
    "attack3_s": "Oversized 1.88s blade pose omitted. Source hook changes shape during recovery.",
    "charge_release_b": "Source release lands down/right rather than up. Temporary trial visual; gameplay aim stays authoritative.",
    "charge_release_f": "Source grip changes at release; prolonged source hold removed.",
    "charge_release_s": "Source weapon changes shape on recovery; detached ground marks removed.",
    "dash_s": "Source has running-like leg poses and short folded weapon; short trial selection only.",
    "hit_f": "Source chest recoil is weak; no new painted key poses were invented.",
    "hit_b": "Source weapon becomes a short J-shaped cane; temporary source defect.",
    "interact_f": "Source weapon/hand connection is ambiguous; retained for comparison.",
    "interact_b": "Source weapon/hand connection is ambiguous; retained for comparison.",
    "death_s": "Baked neutral gray contact shadow removed by local color mask; source boot proportions remain.",
}


def read_video(path: Path) -> tuple[list[np.ndarray], float]:
    reader = imageio_ffmpeg.read_frames(str(path), pix_fmt="rgb24")
    meta = next(reader)
    width, height = meta["size"]
    frames = [np.frombuffer(raw,dtype=np.uint8).reshape(height,width,3).copy() for raw in reader]
    assert len(frames) == 121 and (width,height) == (1280,720), (path,meta,len(frames))
    return frames, float(meta["fps"])


def foreground(rgb: np.ndarray, reference: dict | None = None, name: str = "") -> np.ndarray:
    """Color key with connected silhouette support; keep gray costume interior."""
    data = rgb.astype(np.int16)
    bg = np.median(np.concatenate((data[:30,:100].reshape(-1,3),data[:30,-100:].reshape(-1,3))),axis=0)
    distance = np.max(np.abs(data-bg),axis=2)
    mask = distance > 33
    # All source subjects are central; corner generation marks are outside this ROI.
    mask[:20] = False
    mask[665:] = False
    mask[:,:110] = False
    mask[:,1170:] = False
    if name == "death_s":
        # This clip alone has an explicit flat lavender/gray ground shadow. It is
        # brighter and almost achromatic, unlike the dark outlined boots/costume.
        shadow = ((data.max(axis=2)-data.min(axis=2)) < 22) & (data.mean(axis=2)>95) & (data.mean(axis=2)<196)
        shadow[:int(reference["footY"]-12) if reference else 555] = False
        mask[shadow] = False
    if name in ("charge_release_b","charge_release_s") and reference:
        # The generated release draws pale gray floor scratches around the hook.
        # Limit cleanup to its distant floor band; boots and dark weapon outline
        # remain, and no pixels from other frames are painted into this one.
        floor_mark=((data.max(axis=2)-data.min(axis=2))<18) & (data.mean(axis=2)>115)
        floor_mark[:int(reference["footY"]-32)]=False
        floor_mark[:,:int(reference["footX"]+90)]=False
        mask[floor_mark]=False
    mask = ndimage.binary_opening(mask,structure=np.ones((2,2)))
    labels, _ = ndimage.label(mask)
    sizes = np.bincount(labels.ravel());sizes[0]=0
    main = int(sizes.argmax())
    body = labels == main
    # Keep significant source parts in immediate proximity. Detached ground dust,
    # compression specks and corner marks never enter the character sheet.
    yy,xx=np.where(body)
    if not len(xx):
        raise AssertionError("Empty source silhouette: "+name)
    near=ndimage.binary_dilation(body,iterations=7)
    supported=set(np.unique(labels[near]))-{0}
    keep={main}|{i for i in supported if sizes[i]>=50}
    mask=np.isin(labels,list(keep))
    # Fill only subpixel holes; real coat/arm gaps remain transparent.
    closed=ndimage.binary_closing(mask,structure=np.ones((2,2)))
    return closed


def registration(frame: np.ndarray, name: str) -> dict:
    mask=foreground(frame,name=name)
    yy,xx=np.where(mask)
    top,bottom=int(yy.min()),int(yy.max())+1
    # Standing foot plane comes from the visible boot band, not a swinging weapon.
    lower=mask.copy();lower[:top+int((bottom-top)*.78)]=False
    fy,fx=np.where(lower)
    foot_y=int(np.percentile(fy,99.5))+1
    foot_x=float(np.median(fx))
    scale=STANDING_HEIGHT/(foot_y-top)
    return dict(sourceStandingBBox=[int(xx.min()),top,int(xx.max())+1,bottom],
                footX=foot_x,footY=foot_y,scale=scale,targetStandingHeight=STANDING_HEIGHT,
                registration="One fixed affine transform from source frame 0; no per-frame recrop, scale, or foot-lock.")


def render(rgb: np.ndarray, reg: dict, name: str) -> Image.Image:
    mask=foreground(rgb,reg,name)
    rgba=np.dstack((rgb,mask.astype(np.uint8)*255))
    rgba[~mask,:3]=0
    source=Image.fromarray(rgba,"RGBA")
    scale=reg["scale"]
    # Inverse affine maps the complete source plane to the shared world foot plane.
    inverse=(1/scale,0,reg["footX"]-FOOT[0]/scale,0,1/scale,reg["footY"]-FOOT[1]/scale)
    result=source.transform((W,H),Image.Transform.AFFINE,inverse,resample=Image.Resampling.NEAREST)
    box=result.getbbox()
    assert box and 0<box[0] and 0<box[1] and box[2]<W and box[3]<H, (name,box,reg)
    assert set(np.unique(np.asarray(result)[:,:,3])) <= {0,255}
    return result


def fit_selected_envelope(raw: list[np.ndarray], indices: list[int], reg: dict, name: str) -> dict:
    """One fixed safety fit for a clip, preserving the original world foot plane."""
    boxes=[]
    for index in sorted(set(indices)):
        yy,xx=np.where(foreground(raw[index],reg,name))
        boxes.append((int(xx.min()),int(yy.min()),int(xx.max())+1,int(yy.max())+1))
    x0,y0=min(b[0] for b in boxes),min(b[1] for b in boxes)
    x1,y1=max(b[2] for b in boxes),max(b[3] for b in boxes)
    fit=min(reg["scale"],126/max(1,reg["footX"]-x0),126/max(1,x1-reg["footX"]),
            130/max(1,reg["footY"]-y0),26/max(1,y1-reg["footY"]))
    result=dict(reg)
    result["selectedSourceEnvelope"]=[x0,y0,x1,y1]
    result["initialStandingScale"]=reg["scale"]
    if fit < reg["scale"]:
        result["scale"]=fit
        result["fittedStandingHeight"]=round(STANDING_HEIGHT*fit/reg["scale"],3)
        result["registration"] += " A single whole-video safety fit reserves 2px for the selected raised weapon envelope; all its frames use the same fitted scale."
    return result


def loop_indices(raw: list[np.ndarray], reg: dict, action: str, name: str) -> tuple[list[int],dict]:
    """Match a stable gait cycle using boot-band image phase; omit duplicate end."""
    sample=[]
    for frame in raw:
        tiny=Image.fromarray(frame).resize((160,90),Image.Resampling.BOX)
        arr=np.asarray(tiny,dtype=np.float32)
        x0=max(0,int((reg["footX"]-150)/8));x1=min(160,int((reg["footX"]+150)/8))
        y0=int((reg["sourceStandingBBox"][1]+(reg["footY"]-reg["sourceStandingBBox"][1])*.65)/8)
        y1=min(90,int((reg["footY"]+25)/8))
        sample.append(arr[y0:y1,x0:x1])
    count=12 if action=="walk" else 16
    minimum,maximum=(20,38) if action=="walk" else (14,30)
    choices=[]
    for start in range(18,76):
        for length in range(minimum,maximum+1):
            end=start+length
            if end>=len(sample)-8:continue
            seam=float(np.mean(abs(sample[start]-sample[end])))
            middle=float(np.mean(abs(sample[start]-sample[start+length//2])))
            # Reward a visible opposite boot phase, preventing a static subloop.
            score=seam-.13*middle
            choices.append((score,seam,-middle,start,end))
    _,seam,negmid,start,end=min(choices)
    indices=[int(round(v)) for v in np.linspace(start,end,count,endpoint=False)]
    return indices,dict(sourceCycleFrames=[start,end],seamMeanRGBDifference=round(seam,4),oppositePhaseMeanRGBDifference=round(-negmid,4),loopSelection="Matched lower-body phase, exclusive end; source gait imperfections remain.")


def spec(action: str) -> tuple[int,float,bool]:
    if action=="idle":return 1,8,True
    if action=="walk":return 12,18,True
    if action=="run":return 16,24,True
    if action=="dash":return 10,10/.21,False
    if action=="hit":return 6,6/.22,False
    if action=="death":return 16,16/.7,False
    if action=="interact":return 8,8/.4,False
    if action=="charge":return 12,24,False
    return 12,12/({"attack":.41,"attack2":.43,"attack3":.56,"charge_release":.56}[action]),False


def note(name: str) -> str:
    if name in NOTES:return NOTES[name]
    action=name.rsplit("_",1)[0]
    return NOTES.get(action,"Source body poses retained; static padding removed; trial rather than final painted animation.")


def preview(name: str, frames: list[Image.Image], fps: float) -> None:
    EVIDENCE.mkdir(parents=True,exist_ok=True)
    columns=4
    sheet=Image.new("RGB",(W*columns,184*math.ceil(len(frames)/columns)),(27,36,43))
    draw=ImageDraw.Draw(sheet)
    for i,frame in enumerate(frames):
        x,y=(i%columns)*W,(i//columns)*184
        draw.line((x,y+24+132,x+W,y+24+132),fill=(55,74,81))
        draw.text((x+6,y+5),f"{name}  #{i}"+(" CONTACT" if i==6 and (name.startswith("attack") or name.startswith("charge_release")) else ""),fill=(225,210,170))
        sheet.paste(frame,(x,y+24),frame)
    sheet.save(EVIDENCE/(name+"-frames.png"))
    anim=[]
    for frame in frames:
        bg=Image.new("RGB",(W,H),(31,40,45));d=ImageDraw.Draw(bg)
        d.line((0,132,W,132),fill=(55,74,81));bg.paste(frame,(0,0),frame)
        anim.append(bg.resize((W*3,H*3),Image.Resampling.NEAREST))
    # GIF deliberately holds the last pose for review; runtime manifest is authoritative.
    durations=[max(20,round(1000/fps))]*len(anim)
    if not name.startswith(("walk","run")):durations[-1]+=300
    anim[0].save(EVIDENCE/(name+".gif"),save_all=True,append_images=anim[1:],duration=durations,loop=0,disposal=2)


def build(selected: set[str] | None = None, merge: bool = False) -> None:
    OUT.mkdir(parents=True,exist_ok=True);EVIDENCE.mkdir(parents=True,exist_ok=True)
    clips=[];qa=[];contact={}
    sources=sorted(INPUT.glob("*.mp4"))
    assert len(sources)==30
    for source in sources:
        basename=source.stem
        action,direction=basename.rsplit("_",1)
        output_names=(["charge_"+direction,basename] if action=="charge_release" else [basename])
        if action=="walk":output_names.insert(0,"idle_"+direction)
        if selected is not None and not any(n in selected for n in output_names):continue
        raw,source_fps=read_video(source)
        reg=registration(raw[0],basename)
        planned=[]
        for name in output_names:
            if selected is not None and name not in selected:continue
            target_action=name.rsplit("_",1)[0]
            count,fps,loop=spec(target_action)
            extra={}
            if target_action=="idle":indices=[0]
            elif target_action in ("walk","run"):
                indices,extra=loop_indices(raw,reg,target_action,name)
            elif target_action=="death":
                lo,hi=DEATH_RANGES[direction]
                indices=[round(t*source_fps) for t in np.linspace(lo,hi,count)]
            else:
                indices=[round(t*source_fps) for t in KEYS[name]]
            assert len(indices)==count
            planned.append((name,target_action,count,fps,loop,indices,extra))
        reg=fit_selected_envelope(raw,[i for p in planned for i in p[5]],reg,basename)
        for name,target_action,count,fps,loop,indices,extra in planned:
            frames=[render(raw[index],reg,basename) for index in indices]
            columns=4
            atlas=Image.new("RGBA",(W*columns,H*math.ceil(count/columns)))
            for i,frame in enumerate(frames):atlas.alpha_composite(frame,((i%columns)*W,(i//columns)*H))
            atlas.save(OUT/(name+".png"))
            clip=dict(name=name,resource="CA01VideoTrial/"+name,width=W,height=H,columns=columns,count=count,
                      pivotX=.5,pivotY=.175,fps=fps,loop=loop,source=source.relative_to(ROOT).as_posix(),
                      sourceSha256=hashlib.sha256(source.read_bytes()).hexdigest(),
                      sourceTimes=[round(i/source_fps,6) for i in indices],sourceFrames=indices,
                      registration=reg,notes=note(name),**extra)
            if target_action.startswith("attack") or target_action=="charge_release":
                clip.update(contactFrame=6,contactNormalized=.5,activeEndFrame=8,activeEndNormalized=2/3)
            clips.append(clip)
            qa.append(dict(name=name,count=count,binaryAlpha=True,nonEmpty=True,unclipped=True,
                           uniqueFrames=len({f.tobytes() for f in frames}),bounds=[list(f.getbbox()) for f in frames]))
            preview(name,frames,fps)
            contact[name]=frames
            print(json.dumps(dict(name=name,frames=count,bounds=frames[0].getbbox(),registration=reg),ensure_ascii=False),flush=True)
        del raw
    if merge:
        old=json.loads((OUT/"manifest.json").read_text(encoding="utf-8"))
        replacement={c["name"]:c for c in clips}
        clips=[replacement.get(c["name"],c) for c in old["clips"]]
        old_qa=json.loads((EVIDENCE/"qa.json").read_text(encoding="utf-8"))
        replacement_qa={c["name"]:c for c in qa}
        qa=[replacement_qa.get(c["name"],c) for c in old_qa]
        for clip in clips:
            if clip["name"] not in contact:
                atlas=Image.open(OUT/(clip["name"]+".png")).convert("RGBA")
                contact[clip["name"]]=[atlas.crop(((i%4)*W,(i//4)*H,(i%4+1)*W,(i//4+1)*H)) for i in range(clip["count"])]
    manifest=dict(version=1,ppu=PPU,pixelsPerUnit=PPU,frameWidth=W,frameHeight=H,pivotX=.5,pivotY=.175,
                  source="User-provided ca01_output.zip, reviewed 2026-10-15",status="current_runtime_motion",
                  sampling="Real decoded source pixels; no synthetic body motion. One source-standing affine transform per video.",
                  sheetOrder="row-major from TOP LEFT; 4 columns; unused cells transparent",clips=clips)
    filename="manifest.json" if selected is None or merge else "sample-manifest.json"
    (OUT/filename).write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding="utf-8")
    (EVIDENCE/filename).write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding="utf-8")
    (EVIDENCE/("qa.json" if selected is None or merge else "sample-qa.json")).write_text(json.dumps(qa,indent=2),encoding="utf-8")
    rows=len(contact)
    overview=Image.new("RGB",(W*4,rows*184),(27,36,43));d=ImageDraw.Draw(overview)
    for row,(name,frames) in enumerate(contact.items()):
        d.text((6,row*184+5),name,fill=(225,210,170))
        for col,index in enumerate(sorted(set([0,len(frames)//3,len(frames)//2,len(frames)-1]))):
            overview.paste(frames[index],(col*W,row*184+24),frames[index])
    overview.save(EVIDENCE/("overview.png" if selected is None or merge else "sample-overview.png"))
    if selected is None or merge:
        assert len(clips)==36,len(clips)
        actions=["idle","walk","run","attack","attack2","attack3","charge","charge_release","dash","hit","interact","death"]
        compact=Image.new("RGB",(W*3,len(actions)*184),(27,36,43));cd=ImageDraw.Draw(compact)
        montage=[];montage_durations=[]
        lookup={c["name"]:c for c in clips}
        for row,action in enumerate(actions):
            for col,direction in enumerate(("f","b","s")):
                name=action+"_"+direction;frames=contact[name]
                index=len(frames)-1 if action=="death" else (6 if action.startswith("attack") or action=="charge_release" else len(frames)//2)
                compact.paste(frames[index],(col*W,row*184+24),frames[index])
                cd.text((col*W+6,row*184+5),name,fill=(225,210,170))
                cd.line((col*W,row*184+156,(col+1)*W,row*184+156),fill=(55,74,81))
            count=lookup[action+"_f"]["count"];fps=lookup[action+"_f"]["fps"]
            for cycle in range(2 if action in ("walk","run") else 1):
                for index in range(count):
                    image=Image.new("RGB",(W*3,184),(27,36,43));idraw=ImageDraw.Draw(image)
                    for col,direction in enumerate(("f","b","s")):
                        name=action+"_"+direction
                        image.paste(contact[name][index],(col*W,24),contact[name][index])
                        idraw.text((col*W+6,5),name,fill=(225,210,170))
                        idraw.line((col*W,156,(col+1)*W,156),fill=(55,74,81))
                    montage.append(image.resize((W*6,368),Image.Resampling.NEAREST))
                    montage_durations.append(600 if action=="idle" else max(20,round(1000/fps)))
            if action not in ("walk","run"):montage_durations[-1]+=150 if action!="death" else 1000
        compact.save(EVIDENCE/"action-overview.png")
        montage[0].save(EVIDENCE/"all-directions.gif",save_all=True,append_images=montage[1:],duration=montage_durations,loop=0,disposal=2)
        print(json.dumps(dict(clips=len(clips),frames=sum(c["count"] for c in clips),manifest=str(OUT/filename))),flush=True)


if __name__=="__main__":
    parser=argparse.ArgumentParser()
    parser.add_argument("--sample",action="store_true",help="First validation batch: back walking and dash")
    parser.add_argument("--clips",nargs="+",help="Rebuild named clips and merge into the complete trial manifest")
    args=parser.parse_args()
    build(set(args.clips) if args.clips else ({"idle_b","walk_b","dash_b"} if args.sample else None),merge=bool(args.clips))
