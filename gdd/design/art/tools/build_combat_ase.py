from pathlib import Path
import argparse,sys,json
from PIL import Image
sys.dont_write_bytecode=True
from ase_writer import write_ase
root=Path(__file__).resolve().parents[4]
source=root/'gdd/design/art/source/combat_tilemap48'
art=root/'Assets/_Project/Art/Environment/CombatTilemap48'
parser=argparse.ArgumentParser(description='Build the current editable combat-room timeline.')
parser.add_argument('--output',type=Path,default=source/'env_combat_sunken_square.ase',help='Optional export path; defaults to the current source ASE.')
output=parser.parse_args().output
manifest=json.loads((art/'manifest.json').read_text(encoding='utf-8'))
parts=sorted(manifest['occluders'],key=lambda p:(p['fixed'],p['footY']))
frames=[]
for state in ['closed','open']:
    layers={name:Image.open(art/(name+'.png')).convert('RGBA') for name in ['ground','architecture_base','props_base']}
    if manifest.get('surfaceStamps'):
        layers={'ground':layers['ground'],'surface_details':Image.open(art/'surface_details.png').convert('RGBA'),
                'architecture_base':layers['architecture_base'],'props_base':layers['props_base']}
    gate=Image.new('RGBA',(1920,1344));gate.alpha_composite(Image.open(art/('gate_'+state+'.png')).convert('RGBA'),(1280,304))
    layers['exit_gate']=gate
    for part in parts:
        plane=Image.new('RGBA',(1920,1344));plane.alpha_composite(Image.open(art/(part['asset']+'.png')).convert('RGBA'),tuple(part['pixelRect'][:2]))
        layers[part['asset']]=plane
    frames.append((layers,100))
write_ase(output,frames,[('locked',0,0),('cleared',1,1)],list(frames[0][0]),1920,1344)
print(json.dumps({'frames':2,'layers':len(frames[0][0]),'native':str(output)}))
