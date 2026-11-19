"""Record the current 3D-to-sprite gates and compare existing native pixels."""
import hashlib,json
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'docs/evidence/current/webbed-three-d-feasibility-2026-11-15'
SOURCE=ROOT/'gdd/design/art/source/webbed_three_d_to_sprite_2026_11_15'
FONT=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',16)
SMALL=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',13)
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
    OUT.mkdir(parents=True,exist_ok=True);SOURCE.mkdir(parents=True,exist_ok=True)
    board=Image.new('RGB',(1200,680),'#26333e');draw=ImageDraw.Draw(board)
    draw.text((20,12),'现有主角 / 小怪素材对照 · 不是新3D渲染',font=FONT,fill='white')
    records=[]
    for i,(name,player,enemy) in enumerate([('正面','f','s'),('侧面','s','e'),('背面','b','n')]):
        pp=ROOT/f'Assets/_Project/Resources/CA01VideoTrial/idle_{player}.png'
        ep=ROOT/f'Assets/_Project/Resources/WebbedJuvenileMotion/idle_{enemy}.png'
        a=Image.open(pp).convert('RGBA').crop((0,0,256,160));b=Image.open(ep).convert('RGBA')
        x=i*400;draw.text((x+18,46),name+' · 同PPU48 / 原生1倍',font=FONT,fill='white')
        for im,cx,cy,root in [(a,x-8,82,(128,132)),(b,x+164,6,(128,208))]:
            board.paste(im,(cx,cy),im)
            draw.line((cx+root[0]-15,214,cx+root[0]+15,214),fill='#8395a0')
        draw.text((x+67,242),'主角',font=SMALL,fill='white');draw.text((x+271,242),'蹼裔幼体',font=SMALL,fill='white')
        # Front detail only: keep the complete silhouettes and the same 3x
        # display magnification, rather than fitting each body to a cell.
        if i==0:
            acut=a.crop((72,8,184,144));bcut=b.crop((72,84,184,220))
            for im,cx in [(acut,180),(bcut,680)]:
                im=im.resize((336,408),Image.Resampling.NEAREST);board.paste(im,(cx,272),im)
            draw.text((185,272),'主角细节 · 放大3倍',font=SMALL,fill='white')
            draw.text((685,272),'小怪细节 · 同样放大3倍',font=SMALL,fill='white')
        records.append(dict(view=name,playerSource=pp.relative_to(ROOT).as_posix(),playerSha256=sha(pp),playerBodyBBox=list(a.getbbox()),enemySource=ep.relative_to(ROOT).as_posix(),enemySha256=sha(ep),enemyBodyBBox=list(b.getbbox())))
    board.save(OUT/'existing-style-comparison.png')
    eight=ROOT/'gdd/design/art/source/enemy_boss_pilots_2026_11_09/originals/webbed_juvenile_eight_views.png'
    brief=dict(status='feasibility confirmed for reference-led manual modeling; no 3D model or new render yet',
        userRequirements=['Use real 3D model, rig and animation, then render 2D sprites','Match the CURRENT player high-detail pixel presentation','Keep limb volumes and natural shoulder/elbow/wrist joints; depth, foreshortening and occlusion','Existing local art only; no new image/video/3D generation model calls','Representative attack and static front/side/back before expanding eight walks and four attacks'],
        sourceEightViews=dict(path=eight.relative_to(ROOT).as_posix(),sha256=sha(eight),size=list(Image.open(eight).size)),
        modelingFeasibility=dict(sufficient=['overall silhouette and hunched proportions','front/back head and muzzle profile','gills and dorsal bumps','webbed hand and foot shape','ragged loincloth'],requiresAuthoredInterpretation=['views are illustrations rather than calibrated orthographic projections','underarm, underside of palm and cloth interior are partly hidden','neutral bind pose, elbow loops, shoulder weights and finger webbing must be authored']),
        styleGates=dict(ppu=48,playerCanvas=[256,160],playerRootTopLeft=[128,132],playerNominalStandingHeight=116,
            enemyCanvas=[256,256],enemyRootTopLeft=[128,208],filter='Point',compression='None',mipMaps=False,
            alpha='binary final alpha',outline='existing juvenile native 1px black outer line; visually compare with current player',
            color='match dark scene values, muted mids and controlled small highlights; retain juvenile green/cream identity',
            texture='retain small material clusters; no flat generic cel-shaded replacement, blur or larger artificial pixels',
            camera='calibrate projection against current player and seed views; lock across all frames',
            animation='check native scale plus enlarged shoulder/elbow/wrist crops; no stretch, holes, volume pops or unstable pixel shading'),
        confirmedBlender=dict(path='D:/blender/blender.exe',version='5.2.3 LTS',buildHash='e13b728c6880'),
        acceptance='Only a rendered prototype beside the current player at game scale can confirm visual matching; neither installation nor frame dimensions prove it.',
        existingSamples=records)
    (SOURCE/'brief.json').write_text(json.dumps(brief,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    before=json.loads((ROOT/'Temp/WebbedArcAttack/before/resource-sha.json').read_text())
    changed=[p for p,h in before.items() if not (ROOT/p).exists() or sha(ROOT/p)!=h]
    (OUT/'existing-resources-audit.json').write_text(json.dumps(dict(checked=len(before),changed=changed,newModelInstalled=False),indent=2)+'\n',encoding='utf-8')
    print(json.dumps(dict(sourceEightViews=Image.open(eight).size,existingResourceCount=len(before),changedCount=len(changed),modelBuilt=False)))
if __name__=='__main__':main()
