import * as THREE from 'three';

// Use the actual, separately exported home layers and their existing placement data.
// The low-resolution furniture stays in its original isometric room composition.
export async function loadHomeAssets(loader){
 const response=await fetch('./assets/home/layout.json');if(!response.ok)throw new Error('Unable to load the home layout');
 const layout=await response.json(),textures={};
 const entries=layout.layers.map(l=>[l.id,`./assets/home/layers/${l.id}.png`]);
 entries.push(['doctorSprite','./assets/home/npcs/doctor.png'],['ferrymanSprite','./assets/home/npcs/ferryman.png'],['doctorPortrait','./assets/doctor.png'],['ferrymanPortrait','./assets/ferryman.png'],['sea','./assets/home/sea-tile.png']);
 await Promise.all(entries.map(async([key,url])=>{const texture=await loader.loadAsync(url);texture.colorSpace=THREE.SRGBColorSpace;texture.minFilter=THREE.LinearMipmapLinearFilter;texture.magFilter=THREE.NearestFilter; textures[key]=texture;}));
 return{layout,textures};
}

export function makeHomeTour(sceneBase,home,kind){
 const o=sceneBase(kind,{background:0x18313f,fog:0,light:.6}),{layout,textures}=home;
 const mesh=(map,w,h,x,y,z,order)=>{const p=new THREE.Mesh(new THREE.PlaneGeometry(w,h),new THREE.MeshBasicMaterial({map,transparent:true,depthTest:false,depthWrite:false,toneMapped:false,fog:false}));p.position.set(x,y,z);p.renderOrder=order;o.scene.add(p);return p;};
 const sea=textures.sea.clone();sea.wrapS=sea.wrapT=THREE.RepeatWrapping;sea.repeat.set(12,10);sea.needsUpdate=true;
 mesh(sea,120,90,0,0,-2,-2000);
 for(const layer of layout.layers){const[x,y,w,h]=layer.rectPx;let order=layer.sorting==='ground'?-1000:layer.sorting==='fixed'&&layer.order<0?layer.order:layer.footPx.y+(layer.order||0);
  const p=mesh(textures[layer.id],w/48,h/48,(x+w/2-768)/48,(512-y-h/2)/48,0,order);p.name=`Home/layers/${layer.id}`;
 }
 for(const npc of layout.npcs){const[w,h]=npc.spriteSizePx,s=npc.scale,p=npc.spritePivotPx;
  const x=(npc.footPx.x-768+(w/2-p.x)*s)/48,y=(512-npc.footPx.y+(h/2-p.y)*s)/48;
  const sprite=mesh(textures[npc.id+'Sprite'],w*s/48,h*s/48,x,y,.1,npc.footPx.y+1);sprite.name=`Home/npcs/${npc.id}`;
 }
 if(kind==='doctorTour'||kind==='ferryTour'){
  const p=mesh(textures[kind==='doctorTour'?'doctorPortrait':'ferrymanPortrait'],7.2,10.8,0,0,0,2000);p.userData.cameraLayer=true;o.portraits.push(p);
  o.updates.push((t)=>{p.position.copy(o.camera.localToWorld(new THREE.Vector3(-4,-1.95+Math.sin(t*.55)*.012,-12)));});
 }
 const dustPos=[];for(let i=0;i<65;i++)dustPos.push(Math.sin(i*78.3)*20,Math.cos(i*46.3)*13,1+Math.sin(i)*2);
 const geo=new THREE.BufferGeometry();geo.setAttribute('position',new THREE.Float32BufferAttribute(dustPos,3));const dust=new THREE.Points(geo,new THREE.PointsMaterial({color:0xccbb87,size:.025,transparent:true,opacity:.3,depthWrite:false}));dust.renderOrder=1900;o.scene.add(dust);
 o.updates.push(t=>{sea.offset.x=Math.sin(t*.025)*.012;sea.offset.y=Math.cos(t*.02)*.008;dust.rotation.z=Math.sin(t*.06)*.015;});
 return o;
}
