"""Transfer only the body fitting; keep the revised thin webbed extremities."""
from pathlib import Path
import numpy as np,json,sys
ROOT=Path(__file__).resolve().parents[1];sys.path.insert(0,str(ROOT/'Temp/WebbedBlender/deps'))
from scipy.spatial import cKDTree
P=ROOT/'Temp/WebbedBlender';base=np.load(P/'surface-v12-base/skin.npz');old=np.load(P/'surface-v10/skin.npz');v0=base['vertices'];kd=cKDTree(old['original']);dist,idx=kd.query(v0,k=12)
w=1/(dist*dist+4);w/=w.sum(1,keepdims=True);delta=(old['displacement'][idx]*w[:,:,None]).sum(1)
protect=np.clip((np.abs(v0[:,0])-20)/6,0,1)*np.clip((47-v0[:,2])/10,0,1);protect=np.maximum(protect,np.clip((24-v0[:,2])/6,0,1));delta*=1-protect[:,None]
# The posterior cranium was deliberately resculpted: retain its new rounded
# slope rather than reintroducing the rejected peak through old fit vectors.
head=np.clip((v0[:,2]-65)/8,0,1)*np.clip((-v0[:,1]+1)/10,0,1)
delta*=1-head[:,None]*.85
v=v0+delta;out=P/'surface-v12';out.mkdir(exist_ok=True)
np.savez_compressed(out/'skin.npz',vertices=v,faces=base['faces'],original=v0,displacement=delta)
spec=json.loads((P/'surface-v12-base/anatomy.json').read_text());spec.update(version='v12',bodyFittingTransferred=True,headResculpted=True,websRetreated=True)
(out/'anatomy.json').write_text(json.dumps(spec,indent=2)+'\n');print('Final anatomical sculpt prepared with protected extremities and resculpted head.')
