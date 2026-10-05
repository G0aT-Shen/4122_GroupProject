from pathlib import Path
import sys,importlib.util,json
from PIL import Image
sys.dont_write_bytecode=True
root=Path(__file__).resolve().parents[4]
source=root/'gdd/design/art/source/combat_tilemap48'
art=root/'Assets/_Project/Art/Environment/CombatTilemap48'
spec=importlib.util.spec_from_file_location('asewriter',root/'gdd/design/art/tools/build_ca01_libresprite.py')
module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module)
module.W,module.H=1920,1344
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
module.write_ase(source/'env_combat_sunken_square.ase',frames,[('locked',0,0),('cleared',1,1)],list(frames[0][0]))
print(json.dumps({'frames':2,'layers':len(frames[0][0]),'native':str(source/'env_combat_sunken_square.ase')}))
