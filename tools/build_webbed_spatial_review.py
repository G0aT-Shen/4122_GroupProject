"""Make an honest side/front/back space-motion review from candidate PNGs."""
import json,math
import numpy as np
from PIL import Image,ImageDraw,ImageFont
import prepare_webbed_spatial_attack as spatial
import prepare_webbed_directional_motion as motion
ROOT=motion.ROOT;WORK=spatial.WORK;OUT=spatial.OUT
FONT=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',14)

def tile(im,label,bones=None):
    im=im.copy()
    if bones is not None:
        draw=ImageDraw.Draw(im);draw.line([tuple(x) for x in bones],fill='#fff069',width=1)
        for p,col in zip(bones,['#ffae48','#fff069','#50e0d6']):
            x,y=p;draw.ellipse((x-1.5,y-1.5,x+1.5,y+1.5),fill=col)
    board=Image.new('RGB',(352,360),'#26333e');cut=im.crop((48,64,224,232)).resize((352,336),Image.Resampling.NEAREST)
    board.paste(cut,(0,24),cut);ImageDraw.Draw(board).text((6,4),label,font=FONT,fill='white');return board

def main():
    OUT.mkdir(parents=True,exist_ok=True)
    records=json.loads((WORK/'spatial-bones.json').read_text());ref=json.loads((spatial.SOURCE/'annotated-motion.json').read_text())['edited28']
    clean=[];bones=[];stats={}
    for f in range(28):
        image=Image.new('RGB',(1056,360),'#26333e');skeleton=image.copy()
        e=Image.open(ROOT/'Assets/_Project/Resources/WebbedJuvenilePilot/attack_e'/f'{f:03d}.png').convert('RGBA')
        for k,d in enumerate(['e','s','n']):
            im=e if d=='e' else Image.open(WORK/('attack_'+d)/f'{f:03d}.png').convert('RGBA')
            label={'e':'原右向参考','s':'正面 · 纵深小样','n':'背面 · 纵深小样'}[d]+f' [{f}]'
            j=[ref[f]['east'][name] for name in ['shoulder','elbow','wrist']] if d=='e' else records[d][f]['projected']
            image.paste(tile(im,label),(352*k,0));skeleton.paste(tile(im,label,j),(352*k,0))
        clean.append(image);bones.append(skeleton)
    for frames,name in [(clean,'spatial-attack'),(bones,'spatial-bones')]:
        held=[frames[0]]*8+frames+[frames[-1]]*12
        held[0].save(OUT/(name+'.gif'),save_all=True,append_images=held[1:],duration=42,loop=0,disposal=2)
        frames[13].save(OUT/(name+'.png'))
        board=Image.new('RGB',(1056*2,360*4),'#26333e')
        for i,f in enumerate([0,3,7,10,12,13,14,21]):board.paste(frames[f],(i%2*1056,i//2*360))
        board.save(OUT/(name+'-poses.jpg'),quality=96)
    for d in ['s','n']:
        errors=[];components=[];ratios=[]
        for f,row in enumerate(records[d]):
            lengths=np.linalg.norm(np.diff(row['points'],axis=0),axis=1);errors.append(float(np.max(np.abs(lengths-[28,30]))))
            image=np.array(Image.open(WORK/('attack_'+d)/f'{f:03d}.png'))
            count,labels,area,_=motion.cv2.connectedComponentsWithStats((image[:,:,3]>0).astype('uint8'),8)
            if count>2:components.append({'frame':f,'areas':area[1:,4].tolist()})
            ratios.append((np.linalg.norm(np.diff(row['projected'],axis=0),axis=1)/lengths).tolist())
        stats[d]={'frames':28,'spatialBoneLengths':[28,30],'maxSpatialBoneError':max(errors),'separatedFrames':components,'projectedLengthRatios':ratios}
    (OUT/'spatial-audit.json').write_text(json.dumps(stats,indent=2)+'\n',encoding='utf-8')
    print(json.dumps(stats))

if __name__=='__main__':main()
