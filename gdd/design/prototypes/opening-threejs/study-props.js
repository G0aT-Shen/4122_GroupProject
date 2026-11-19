import * as THREE from 'three';
import {canvasTexture,random} from './art.js';

const surfaceY=1.225;
const v=(x,y,z)=>new THREE.Vector3(x,y,z);
function mesh(parent,geometry,material,x=0,y=0,z=0){const item=new THREE.Mesh(geometry,material);item.position.set(x,y,z);parent.add(item);return item;}
function turned(parent,profile,material,x=0,y=0,z=0){return mesh(parent,new THREE.LatheGeometry(profile.map(([r,h])=>new THREE.Vector2(r,h)),96),material,x,y,z);}
function ring(parent,r,t,material,x,y,z){const item=mesh(parent,new THREE.TorusGeometry(r,t,12,96),material,x,y,z);item.rotation.x=-Math.PI/2;return item;}
function rod(parent,a,b,r,material,endRadius=r){const delta=b.clone().sub(a);const item=mesh(parent,new THREE.CylinderGeometry(endRadius,r,delta.length(),24),material);item.position.copy(a).add(b).multiplyScalar(.5);item.quaternion.setFromUnitVectors(v(0,1,0),delta.normalize());return item;}
function roundedSlab(parent,w,d,h,r,material,x,y,z){
 const s=new THREE.Shape();const a=-w/2,b=-d/2;
 s.moveTo(a+r,b);s.lineTo(a+w-r,b);s.quadraticCurveTo(a+w,b,a+w,b+r);s.lineTo(a+w,b+d-r);s.quadraticCurveTo(a+w,b+d,a+w-r,b+d);s.lineTo(a+r,b+d);s.quadraticCurveTo(a,b+d,a,b+d-r);s.lineTo(a,b+r);s.quadraticCurveTo(a,b,a+r,b);
 const item=mesh(parent,new THREE.ExtrudeGeometry(s,{depth:h,bevelEnabled:true,bevelSize:.012,bevelThickness:.008,bevelSegments:3,curveSegments:12}),material,x,y,z);item.rotation.x=-Math.PI/2;return item;
}

export function createStudyPropMaterials(renderer){
 // A local soft reflection field keeps small metal and glass props legible in the study.
 const reflection=canvasTexture(512,256,(c,w,h)=>{
  c.fillStyle='#353a3c';c.fillRect(0,0,w,h);
  const glow=(x,y,rx,ry,col)=>{c.save();c.translate(x,y);c.scale(rx,ry);const g=c.createRadialGradient(0,0,0,0,0,1);g.addColorStop(0,col);g.addColorStop(1,'rgba(0,0,0,0)');c.fillStyle=g;c.fillRect(-1,-1,2,2);c.restore();};
  glow(105,82,52,95,'#d3e3e4');glow(363,95,90,100,'#ebd4a6');glow(260,8,140,50,'#c1c5c4');
 });
 reflection.mapping=THREE.EquirectangularReflectionMapping;
 const pmrem=new THREE.PMREMGenerator(renderer),target=pmrem.fromEquirectangular(reflection);reflection.dispose();pmrem.dispose();
 const base={envMap:target.texture,envMapIntensity:.9};
 const wear=canvasTexture(256,256,(c,w,h)=>{const r=random(404);c.fillStyle='#aaa';c.fillRect(0,0,w,h);for(let i=0;i<9000;i++){const n=145+Math.floor(r()*65);c.fillStyle=`rgb(${n},${n},${n})`;c.fillRect(r()*w,r()*h,1,1+r()*7);}});wear.colorSpace=THREE.NoColorSpace;
 const brass=new THREE.MeshStandardMaterial({...base,color:0xa28a58,metalness:.86,roughness:.36,roughnessMap:wear});
 const darkBrass=new THREE.MeshStandardMaterial({...base,color:0x5d5137,metalness:.78,roughness:.48});
 const enamel=new THREE.MeshPhysicalMaterial({...base,color:0x244336,roughness:.36,metalness:.12,clearcoat:.35,clearcoatRoughness:.3});
 const inner=new THREE.MeshStandardMaterial({...base,color:0xd4c9a6,roughness:.65,side:THREE.BackSide});
 const glass=new THREE.MeshPhysicalMaterial({...base,color:0x182d2a,roughness:.18,metalness:0,clearcoat:1,clearcoatRoughness:.12});
 const black=new THREE.MeshStandardMaterial({...base,color:0x101817,roughness:.34});
 const leather=new THREE.MeshStandardMaterial({...base,color:0x1c2d2c,roughness:.72,bumpMap:wear,bumpScale:.012});
 const paper=new THREE.MeshStandardMaterial({color:0xbbae8b,roughness:.95});
 const wax=new THREE.MeshStandardMaterial({...base,color:0x642e26,roughness:.49});
 const shadow=canvasTexture(128,128,(c,w,h)=>{c.clearRect(0,0,w,h);const g=c.createRadialGradient(w/2,h/2,5,w/2,h/2,w/2);g.addColorStop(0,'#000000bb');g.addColorStop(.5,'#00000075');g.addColorStop(1,'#00000000');c.fillStyle=g;c.fillRect(0,0,w,h);});
 return {brass,darkBrass,enamel,inner,glass,black,leather,paper,wax,shadow,environment:target};
}

function contact(parent,m,x,z,w,d,opacity=.55){const item=mesh(parent,new THREE.PlaneGeometry(w,d),new THREE.MeshBasicMaterial({map:m.shadow,transparent:true,opacity,depthWrite:false}),x,surfaceY+.004,z);item.rotation.x=-Math.PI/2;return item;}

function readingLamp(parent,m){
 const g=new THREE.Group();g.name='Turned brass reading lamp with enamel bell shade';g.position.set(4.9,surfaceY,-.8);parent.add(g);
 contact(parent,m,4.9,-.8,1.65,1.48,.65);
 turned(g,[[0,.015],[.53,.015],[.61,.04],[.64,.08],[.62,.12],[.55,.15],[.45,.17],[.36,.205],[.17,.24],[0,.24]],m.brass);
 ring(g,.59,.016,m.darkBrass,0,.13,0);ring(g,.47,.012,m.brass,0,.18,0);
 turned(g,[[.1,.22],[.14,.27],[.12,.32],[.072,.38],[.06,.85],[.07,.91],[.062,1.35],[.105,1.4],[.105,1.46],[.065,1.5],[.065,1.94],[0,1.94]],m.brass);
 for(const y of [.36,.91,1.4])ring(g,y===1.4?.105:.075,.011,m.darkBrass,0,y,0);
 const shadeY=1.75,profile=[[1.0,-.34],[1.015,-.3],[.99,-.25],[.92,-.18],[.81,-.05],[.69,.14],[.54,.34],[.38,.48],[.23,.54],[.14,.56],[0,.56]];
 turned(g,profile,m.enamel,0,shadeY,0);
 turned(g,profile.map(([r,y])=>[Math.max(0,r-.035),y+.016]),m.inner,0,shadeY,0);
 ring(g,1.0,.025,m.brass,0,shadeY-.32,0);
 turned(g,[[0,0],[.17,0],[.18,.04],[.13,.08],[.09,.13],[0,.15]],m.brass,0,shadeY+.56,0);
 const diffuser=mesh(g,new THREE.SphereGeometry(.12,24,16),new THREE.MeshStandardMaterial({color:0xf2dfb0,emissive:0xffd393,emissiveIntensity:1.2}),0,1.5,0);diffuser.scale.set(1,.7,1);
 const warm=new THREE.PointLight(0xffcb86,65,20,1.5);warm.position.set(4.9,2.6,-.8);parent.add(warm);
}

function inkAndSeal(parent,m){
 const ink=new THREE.Group();ink.name='Shouldered dark glass inkwell and dip pen';ink.position.set(4.05,surfaceY,2.15);parent.add(ink);
 contact(parent,m,4.05,2.15,.67,.57,.7);
 turned(ink,[[0,.015],[.13,.015],[.19,.035],[.215,.08],[.215,.29],[.20,.34],[.14,.40],[.105,.43],[.105,.53],[.078,.53],[.078,.42]],m.glass);
 ring(ink,.098,.018,m.glass,0,.525,0);ring(ink,.19,.009,m.glass,0,.055,0);
 const inkSurface=mesh(ink,new THREE.CircleGeometry(.077,48),m.black,0,.475,0);inkSurface.rotation.x=-Math.PI/2;
 const start=v(.015,.48,.015),tip=v(.57,1.48,.31),delta=tip.clone().sub(start).normalize();
 rod(ink,start,tip,.019,m.black,.013);rod(ink,start.clone().addScaledVector(delta,.20),start.clone().addScaledVector(delta,.33),.021,m.brass);
 const wax=new THREE.Group();wax.name='Worn wax seal with registry initial';wax.position.set(4.94,surfaceY+.01,2.68);parent.add(wax);contact(parent,m,4.94,2.68,.76,.67,.45);
 const shape=new THREE.Shape();for(let i=0;i<=96;i++){const a=i/96*Math.PI*2,r=.27*(1+.045*Math.sin(a*5)+.025*Math.cos(a*9));const x=Math.cos(a)*r,y=Math.sin(a)*r;i?shape.lineTo(x,y):shape.moveTo(x,y);}
 const seal=mesh(wax,new THREE.ExtrudeGeometry(shape,{depth:.055,bevelEnabled:true,bevelSize:.018,bevelThickness:.012,bevelSegments:4}),m.wax);seal.rotation.x=-Math.PI/2;
 ring(wax,.176,.008,m.wax,0,.074,0);
 const stampMap=canvasTexture(256,256,(c,w,h)=>{c.clearRect(0,0,w,h);c.textAlign='center';c.textBaseline='middle';c.font='125px Georgia';c.fillStyle='#a66f51';c.fillText('W',w/2,h/2+5);});
 const stamp=mesh(wax,new THREE.PlaneGeometry(.28,.28),new THREE.MeshStandardMaterial({map:stampMap,color:0x8c5946,transparent:true,roughness:.6,depthWrite:false}),0,.078,0);stamp.rotation.x=-Math.PI/2;
}

function magnifier(parent,m){
 const g=new THREE.Group();g.name='Brass magnifier with dark turned handle';g.position.set(-4.6,surfaceY,2.4);parent.add(g);contact(parent,m,-4.6,2.5,1.32,1.35,.35);
 ring(g,.47,.035,m.brass,0,.09,0);ring(g,.438,.009,m.darkBrass,0,.085,0);
 const lens=mesh(g,new THREE.CircleGeometry(.434,96),new THREE.MeshPhysicalMaterial({envMap:m.brass.envMap,envMapIntensity:.75,color:0xb6c5bb,transparent:true,opacity:.13,roughness:.08,metalness:.1,side:THREE.DoubleSide,depthWrite:false}),0,.084,0);lens.rotation.x=-Math.PI/2;
 rod(g,v(0,.09,.48),v(0,.09,.64),.047,m.brass);rod(g,v(0,.09,.64),v(0,.09,1.27),.069,m.leather,.047);
 const cap=mesh(g,new THREE.SphereGeometry(.057,24,12),m.brass,0,.09,1.27);cap.scale.set(1,1,.6);
}

export function makeStudyDeskProps(parent,materials){readingLamp(parent,materials);inkAndSeal(parent,materials);magnifier(parent,materials);}

export function makeClosedNotebook(parent,m,cover){
 const g=new THREE.Group();g.name='Leather field notebook with layered page edges';g.position.set(-5.18,surfaceY,-.65);g.rotation.y=-.035;parent.add(g);
 roundedSlab(g,2.3,3.15,.035,.10,m.leather,0,.015,0);roundedSlab(g,2.18,3.00,.10,.08,m.paper,0,.05,0);roundedSlab(g,2.3,3.15,.035,.10,m.leather,0,.15,0);
 for(let i=0;i<5;i++)roundedSlab(g,2.18,3,.003,.08,m.paper,0,.06+i*.017,0);
 const top=mesh(g,new THREE.PlaneGeometry(2.3,3.15),new THREE.MeshStandardMaterial({map:cover,roughness:.72}),0,.195,0);top.rotation.x=-Math.PI/2;
 rod(g,v(-1.11,.08,-1.45),v(-1.11,.08,1.45),.065,m.leather);
 return g;
}

export function makeStudyJournal(parent,m){
 const g=new THREE.Group();g.name='Bound investigation journal under the bell tower sketch';parent.add(g);
 roundedSlab(g,4.25,5.6,.035,.08,m.leather,-1.9,1.245,1.2);
 roundedSlab(g,4.10,5.44,.093,.06,m.paper,-1.9,1.287,1.2);
 for(let i=0;i<5;i++){const stripe=mesh(g,new THREE.BoxGeometry(4.04,.003,5.38),new THREE.MeshStandardMaterial({color:i%2?0xa39573:0xd0bf99,roughness:.95}),-1.9,1.30+i*.016,1.2);stripe.name='Individual page edge';}
 rod(g,v(-3.96,1.33,-1.48),v(-3.96,1.33,3.88),.07,m.leather);
 const ribbon=roundedSlab(g,.13,.54,.004,.01,new THREE.MeshStandardMaterial({color:0x603b32,roughness:.95}),-.63,1.26,4.02);ribbon.rotation.y=.12;
 return g;
}
