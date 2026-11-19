"""Recolour the existing NW direction reference to exact old back material values."""
from pathlib import Path
import json
from PIL import Image
from palette import fit,apply
HERE=Path(__file__).resolve().parent;PREV=HERE.parent/'identity_correction_2026_11_09'
OUT=HERE/'references';OUT.mkdir(parents=True,exist_ok=True)
image=Image.open(PREV/'results/direction-nw/attempt-1/video-reference-white.png').convert('RGBA')
# The reference plate is white; only the actual character is colour graded.
import numpy as np
a=np.array(image);a[:,:,3]=np.where(a[:,:,:3].min(2)>210,0,255);a[a[:,:,3]==0,:3]=0
image=Image.fromarray(a)
old=Image.open(PREV/'references/legacy-walk_b-frame-0.png').convert('RGBA')
spec=fit([image],[old]);graded=apply(image,spec)
plate=Image.new('RGB',image.size,'white');plate.paste(graded,(0,0),graded);plate.save(OUT/'nw-colour-matched-white.png')
graded.save(OUT/'nw-colour-matched-transparent.png')
(OUT/'nw-palette-transform.json').write_text(json.dumps(spec,indent=2)+'\n')
# Do not rescale the identity image or independently reposition its parts.
panel=Image.new('RGB',(768*2,768),(24,34,43));panel.paste(image,(0,0),image);panel.paste(graded,(768,0),graded)
panel.save(OUT/'nw-reference-before-after.png')
print(str(OUT/'nw-colour-matched-white.png'))
