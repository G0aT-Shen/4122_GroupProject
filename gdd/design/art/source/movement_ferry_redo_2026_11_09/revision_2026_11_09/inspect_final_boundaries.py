"""Select actual frames around final movie/menu/world boundaries. Shen Hanyang."""
from pathlib import Path
import collections,csv,json
from PIL import Image,ImageDraw
root=Path.cwd();out=root/'docs/evidence/current/movement-ferry-revision-2026-11-09'
frames=out/'sequence-runtime-frames';rows=list(csv.DictReader((frames/'capture.csv').open()))
groups=collections.defaultdict(list)
for row in rows:groups[row['movie'] or row['phase']].append(row)
selected=[]
def pick(key,positions):
    values=groups[key]
    if not values:return
    for position in positions:selected.append(values[max(0,min(len(values)-1,position))])
pick('c03_board',list(range(len(groups['c03_board'])-7,len(groups['c03_board']))))
pick('c04_sit',[0,1,len(groups['c04_sit'])-2,len(groups['c04_sit'])-1])
pick('boarding_and_seating',[0,len(groups['boarding_and_seating'])-1])
pick('seated_conversation',[0,len(groups['seated_conversation'])//2,len(groups['seated_conversation'])-1])
pick('c05_depart',[0])
pick('c05_depart',[len(groups['c05_depart'])-2,len(groups['c05_depart'])-1])
pick('c06_arrive',[0,len(groups['c06_arrive'])-1])
pick('courtyard_control',[0])
pick('c10_death_home',[len(groups['c10_death_home'])-1])
pick('death_home_and_rise',[0,len(groups['death_home_and_rise'])//3,len(groups['death_home_and_rise'])*2//3,len(groups['death_home_and_rise'])-1])
pick('home_control',[0])
pick('t02_room_tide',[len(groups['t02_room_tide'])//2])
sheet=Image.new('RGB',(6*384,((len(selected)+5)//6)*208),(20,29,37));draw=ImageDraw.Draw(sheet)
for i,row in enumerate(selected):
    image=Image.open(frames/f"frame_{int(row['frame']):04d}.jpg");image.thumbnail((384,172))
    x=i%6*384;y=i//6*208;sheet.paste(image,(x,y+34))
    draw.text((x+3,y+1),f"{row['frame']} {row['realtime']} {row['movie'] or row['phase']}",fill='white')
    draw.text((x+3,y+16),f"picture={row['pictureVisible']} order={row['movieCanvasOrder']} control={row['controls']}",fill='white')
sheet.save(out/'sequence-boundaries.jpg',quality=95)
(out/'sequence-boundary-selection.json').write_text(json.dumps(selected,indent=2)+'\n')
print('Selected',len(selected),'actual boundary frames.')
tails={}
for key in ['c02_investigate','c03_board','c05_depart']:
    values=[]
    for row in groups[key][-8:]:
        image=Image.open(frames/f"frame_{int(row['frame']):04d}.jpg").convert('RGB')
        region=image.crop((round(image.width*.15),round(image.height*.1),round(image.width*.85),round(image.height*.8)))
        from PIL import ImageStat
        mean=sum(ImageStat.Stat(region).mean)/3
        values.append(dict(frame=int(row['frame']),movieTime=float(row['movieTime']),centralRgbMean=mean))
    tails[key]=dict(samples=values,actualBlackTailSampled=any(v['centralRgbMean']<2 for v in values),actualFadeSampled=values[-1]['centralRgbMean']<values[0]['centralRgbMean']*.65)
assert tails['c03_board']['actualBlackTailSampled'] and all(v['actualFadeSampled'] for v in tails.values()),tails
(out/'movie-tail-validation.json').write_text(json.dumps(dict(author='Shen Hanyang',method='Actual GameView central region excludes caption. At 15fps the sampling may miss a brief full-black hold; only C03 full-black is required and observed. All three tails visibly darken; sampled full-black flags remain explicit.',clips=tails),indent=2)+'\n')
