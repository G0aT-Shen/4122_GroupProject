"""Regularized anatomical sculpt fitting to the eight local silhouettes.

Preserves the template's connected topology and smooth local anatomy while
moving the silhouette. It does not turn the visual-hull blob into a character.
"""
from pathlib import Path
import sys,json
import numpy as np
ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/'Temp/WebbedBlender/deps'))
from scipy.ndimage import gaussian_filter,distance_transform_edt,map_coordinates
from scipy.sparse import coo_matrix,diags
from scipy.sparse.linalg import cg
OUT=ROOT/'Temp/WebbedBlender/surface-v10';OUT.mkdir(parents=True,exist_ok=True)

def main():
    a=np.load(ROOT/'Temp/WebbedBlender/surface-v9/skin.npz');v0=a['vertices'].astype('float64');faces=a['faces'];v=v0.copy()
    hull=np.load(ROOT/'Temp/WebbedBlender/silhouette-study/hull-12.npz');step=float(hull['step']);origin=np.array([hull[k][0] for k in ['xs','ys','zs']])
    occupied=gaussian_filter(hull['occupancy'].astype('float32'),1.55/step)>.44
    sdf=(distance_transform_edt(occupied)-distance_transform_edt(~occupied))*step
    sdf=gaussian_filter(sdf,.75);grad=np.stack(np.gradient(sdf,step),0)
    edges=np.sort(np.concatenate([faces[:,[0,1]],faces[:,[1,2]],faces[:,[2,0]]]),1);edges=np.unique(edges,axis=0)
    ii=np.concatenate([edges[:,0],edges[:,1]]);jj=np.concatenate([edges[:,1],edges[:,0]])
    adj=coo_matrix((np.ones(len(ii)),(ii,jj)),shape=(len(v),len(v))).tocsr();degree=np.array(adj.sum(1)).ravel();L=diags(degree)-adj
    logs=[]
    for iteration in range(8):
        q=((v-origin)/step).T;d=map_coordinates(sdf,q,order=1,mode='nearest')
        g=np.stack([map_coordinates(grad[k],q,order=1,mode='nearest') for k in range(3)],1);g/=np.maximum(np.linalg.norm(g,axis=1,keepdims=True),1e-6)
        tri=v[faces];fn=np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0]);normal=np.zeros_like(v)
        for k in range(3):np.add.at(normal,faces[:,k],fn)
        normal/=np.maximum(np.linalg.norm(normal,axis=1,keepdims=True),1e-6)
        alignment=np.sum(normal*(-g),axis=1)
        weights=np.where(d<0,7.,np.where((alignment>.55)&(d<6),2.,.05))
        # The signed distance includes both inside/outside; positive is inside.
        change=-np.clip(d,-5,5)[:,None]*g
        target=v+change-v0
        A=90*L+diags(weights+1.7)
        new=np.zeros_like(v)
        info=[]
        for k in range(3):
            delta,status=cg(A,weights*target[:,k],rtol=2e-5,maxiter=400);info.append(int(status));new[:,k]=v0[:,k]+delta
        delta=new-v0;length=np.linalg.norm(delta,axis=1);delta*=np.minimum(1,11/np.maximum(length,1e-6))[:,None];v=v0+delta
        logs.append(dict(iteration=iteration,meanOutsideDistance=float(np.maximum(-d,0).mean()),meanMovement=float(np.linalg.norm(delta,axis=1).mean()),maxMovement=float(np.linalg.norm(delta,axis=1).max()),cg=info))
    oldtri=v0[faces];newtri=v[faces];n0=np.cross(oldtri[:,1]-oldtri[:,0],oldtri[:,2]-oldtri[:,0]);n1=np.cross(newtri[:,1]-newtri[:,0],newtri[:,2]-newtri[:,0]);flipped=int((np.sum(n0*n1,axis=1)<0).sum())
    np.savez_compressed(OUT/'skin.npz',vertices=v.astype('float32'),faces=faces,original=v0.astype('float32'),displacement=(v-v0).astype('float32'))
    spec=json.loads((ROOT/'Temp/WebbedBlender/surface-v9/anatomy.json').read_text());spec.update(version='v10',fitting='connected anatomical template regularized against all eight silhouettes; no texture',fittingLog=logs,facesReversingRelativeToTemplate=flipped)
    (OUT/'anatomy.json').write_text(json.dumps(spec,indent=2)+'\n');print(json.dumps(dict(logs=logs,relativeFlips=flipped)))
if __name__=='__main__':main()
