"""Author a continuous anatomical sculpt with explicit, local geometric fields.

This is deterministic geometry modelling from the local reference, not a call
to a generative model. Smooth unions remove disconnected primitive seams;
marching cubes extracts an editable, closed skin for Blender.
"""
import sys,json,math
from pathlib import Path
import numpy as np
ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/'Temp/WebbedBlender/deps'))
from scipy.interpolate import PchipInterpolator
from scipy.ndimage import gaussian_filter,label
from skimage.measure import marching_cubes
VERSION='v12-base'
OUT=ROOT/f'Temp/WebbedBlender/surface-{VERSION}';OUT.mkdir(parents=True,exist_ok=True)
STEP=.6
AXES=[np.arange(-49,50,STEP,dtype='float32'),np.arange(-52,46,STEP,dtype='float32'),np.arange(1,94,STEP,dtype='float32')]
X,Y,Z=np.meshgrid(*AXES,indexing='ij')
FIELD=np.full(X.shape,1000.,dtype='float32')
PARTS=[]

def union(f,name,k=2.2):
    global FIELD
    h=np.maximum(k-np.abs(FIELD-f),0)/k
    FIELD=np.minimum(FIELD,f)-h*h*k*.25
    PARTS.append(name)

def ell(name,c,r,k=2.2):
    f=(np.sqrt(((X-c[0])/r[0])**2+((Y-c[1])/r[1])**2+((Z-c[2])/r[2])**2)-1)*min(r)
    union(f,name,k)

def capsule(name,a,b,ra,rb=None,k=2.2):
    rb=ra if rb is None else rb;a=np.array(a,dtype='float32');b=np.array(b,dtype='float32');ab=b-a
    t=np.clip(((X-a[0])*ab[0]+(Y-a[1])*ab[1]+(Z-a[2])*ab[2])/(ab@ab),0,1)
    f=np.sqrt((X-a[0]-ab[0]*t)**2+(Y-a[1]-ab[1]*t)**2+(Z-a[2]-ab[2]*t)**2)-(ra*(1-t)+rb*t)
    union(f,name,k)

def loft(name,rows,k=2.2):
    rows=np.array(sorted(rows),dtype='float32');yc=np.clip(Y,rows[0,0],rows[-1,0])
    w=PchipInterpolator(rows[:,0],rows[:,1])(yc).astype('float32');lo=PchipInterpolator(rows[:,0],rows[:,2])(yc).astype('float32');hi=PchipInterpolator(rows[:,0],rows[:,3])(yc).astype('float32')
    mid=(lo+hi)*.5;h=(hi-lo)*.5;w=np.maximum(w,.25);h=np.maximum(h,.25)
    f=(np.sqrt((X/w)**2+((Z-mid)/h)**2)-1)*np.minimum(w,h)
    # Tiny terminal cross sections close the ends organically.
    f=np.maximum(f,np.maximum(rows[0,0]-Y,Y-rows[-1,0]))
    union(f,name,k)

def triangle(name,xy,z0,zy=0,origin_y=0,thickness=1.1,k=.6):
    pts=np.array(xy,dtype='float32');aa=pts[1]-pts[0];bb=pts[2]-pts[0];area=aa[0]*bb[1]-aa[1]*bb[0];ds=[]
    for a,b in zip(pts,np.roll(pts,-1,axis=0)):
        v=b-a;d=(v[0]*(Y-a[1])-v[1]*(X-a[0]))/np.linalg.norm(v)
        ds.append(-np.sign(area)*d)
    f=np.maximum(np.maximum.reduce(ds),np.abs(Z-(z0+zy*(Y-origin_y)))-thickness)
    union(f,name,k)

def main():
    # Unified pear-shaped trunk slopes forward into a broad shoulder girdle.
    loft('hunched trunk',[(40,.4,44,45),(35,8,38,51),(28,13,32,57),(19,15,31,62),(10,17,37,68),(1,18,44,73),(-7,15,51,72),(-13,7,57,66),(-15,.4,60,61)],3.2)
    # Broad fish skull, short blunt muzzle, thick cheek; no independent neck.
    loft('fish skull',[(3,.5,66,68),(-1,10,62,73),(-6,14,60,77),(-13,16,57,79),(-20,16.5,54,76),(-27,14.8,54,68),(-32,11.5,55,64),(-36,7.0,56,63),(-37,5.5,56.8,62.5)],2.8)
    anchors={}
    for side,s in [('R',1),('L',-1)]:
        sh=[s*18.5,-5.5,62.5];el=[s*33,-1,42.5];wr=[s*29,-22.5,24.5];ht=[s*29,-30,17.2]
        anchors[side]=dict(shoulder=sh,elbow=el,wrist=wr,hand=ht,hip=[s*11.5,24,44],knee=[s*20,10,30],ankle=[s*18,28,14],foot=[s*19,19,9])
        capsule('deltoid '+side,[s*14,-1,64],[s*21,-6,59],6.0,5.7,3.3)
        capsule('upper arm '+side,sh,[s*26,-3,52],5.6,5.4,2.4)
        capsule('upper arm elbow '+side,[s*26,-3,52],el,5.4,4.6,2.4)
        capsule('forearm extensor '+side,el,[s*32,-9,36],4.7,5.1,2.4)
        capsule('forearm taper '+side,[s*32,-9,36],wr,5.1,3.0,2.4)
        capsule('wrist '+side,wr,ht,3.0,4.2,1.4)
        ell('palm '+side,ht,[5.6,4.4,2.6],1.1)
        bases=[];tips=[]
        for j,(xx,yy,zz) in enumerate([(-11,-36.5,11),(-4,-45,8.5),(5,-44,9.5),(13,-38,12)]):
            a=[s*(29+xx*.35),-31.5,16];b=[s*(29+xx),yy,zz];m=[a[i]*.45+b[i]*.55 for i in range(3)];m[2]+=1
            capsule(f'finger {side} {j}a',a,m,1.7,1.5,.6);capsule(f'finger {side} {j}b',m,b,1.5,1.0,.55)
            bases.append(a);tips.append(b)
        for j in range(3):
            a=bases[j];b=bases[j+1];c=np.array(a)*.42+np.array(tips[j])*.58;d=np.array(b)*.42+np.array(tips[j+1])*.58
            triangle(f'hand web {side} {j}a',[a[:2],b[:2],c[:2]],16,.44,-31.5,.75)
            triangle(f'hand web {side} {j}b',[b[:2],c[:2],d[:2]],16,.44,-31.5,.75)
        # One long muscular haunch, then the clearly folded tibia.
        capsule('hip '+side,[s*11,25,44],[s*16,18,38],7.0,8.8,2.8)
        capsule('thigh '+side,[s*16,18,38],[s*21,10,29],8.8,6.8,2.4)
        ell('broad knee haunch '+side,[s*21,10,29.5],[7.8,9.2,8.1],2.8)
        capsule('calf '+side,[s*21,11,29],[s*20,22,20],5.3,4.4,1.6)
        capsule('ankle '+side,[s*20,22,20],[s*18,29,13],4.4,2.6,1.5)
        ell('foot pad '+side,[s*18,24,9.4],[6.7,7.5,3.1],1.4)
        fb=[];ft=[]
        for j,(xx,yy) in enumerate([(10,18),(17,13),(26,16),(30,25)]):
            a=[s*(18+(xx-18)*.32),22,9.5];b=[s*xx,yy,8];capsule(f'toe {side} {j}',a,b,1.8,1.,.7);fb.append(a);ft.append(b)
        for j in range(3):
            c=np.array(fb[j])*.35+np.array(ft[j])*.65;d=np.array(fb[j+1])*.35+np.array(ft[j+1])*.65
            triangle(f'foot web {side} {j}a',[fb[j][:2],fb[j+1][:2],c[:2]],9,.03,22,.8)
            triangle(f'foot web {side} {j}b',[fb[j+1][:2],c[:2],d[:2]],9,.03,22,.8)
        for j in range(3):
            # Low gill folds follow the cheek surface; no free hanging spikes.
            p=[[s*(11.5+j*.9),-9-j*3.4,69-j*1.6],[s*(14.3+j*.6),-7-j*3.4,63.8-j*1.5],[s*(12.3+j*.6),-5-j*3.4,59-j*1.2]]
            capsule(f'gill fold {side} {j}a',p[0],p[1],.75,.9,.6)
            capsule(f'gill fold {side} {j}b',p[1],p[2],.9,.55,.6)
        for j,(y,z) in enumerate([(3,71.2),(9,67.7),(15,64.0),(21,60.4),(27,56.0)]):
            ell(f'low dorsal plate {side} {j}',[s*(4.5+(j%2)*2),y,z],[2.1,3,1.25],.65)
    field=gaussian_filter(FIELD,.55)
    # Keep the single anatomical body; isolated remnants never enter the mesh.
    labels,n=label(field<0);counts=np.bincount(labels.ravel());counts[0]=0;main_label=counts.argmax()
    field[(labels!=main_label)&(field<0)]=1
    verts,faces,normals,_=marching_cubes(field,0,spacing=(STEP,STEP,STEP),allow_degenerate=False)
    verts+=np.array([a[0] for a in AXES]);np.savez_compressed(OUT/'skin.npz',vertices=verts.astype('float32'),faces=faces.astype('int32'),normals=normals.astype('float32'))
    (OUT/'anatomy.json').write_text(json.dumps(dict(version=VERSION,method='authored continuous geometric fields; no generated model',parts=PARTS,anchors=anchors,vertices=len(verts),faces=len(faces),gridStepPixels=STEP,componentsBeforeCleanup=int(n)),indent=2)+'\n')
    print(json.dumps(dict(vertices=len(verts),faces=len(faces),components=n,parts=len(PARTS))))
if __name__=='__main__':main()
