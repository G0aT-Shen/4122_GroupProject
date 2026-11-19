import * as THREE from 'three';
import {random,canvasTexture,documentTexture,woodTexture,facadeTexture,cobbleTexture,glowTexture,fogTexture,wallTexture,waterVertex,waterFragment} from './art.js';
import {loadHomeAssets,makeHomeTour} from './home-tour.js';
import {installShotExport} from './shot-export.js';
import {createStudyPropMaterials,makeStudyDeskProps,makeClosedNotebook,makeStudyJournal} from './study-props.js';

const $=s=>document.querySelector(s), clamp=THREE.MathUtils.clamp, lerp=THREE.MathUtils.lerp;
const smooth=x=>{x=clamp(x,0,1);return x*x*(3-2*x);};
const V=(x,y,z)=>new THREE.Vector3(x,y,z);
const shots=[
 {start:0,end:6,title:'Victorian Britain',scene:'city',from:[16,7,24],to:[12,6.5,16],aim:[-1,6,-27],aimEnd:[-2,6,-32],fov:43},
 {start:6,end:14,title:'An Investigator',scene:'study',from:[5.7,5.6,11.7],to:[3.9,4.8,10],aim:[-.5,2.9,-.8],aimEnd:[-1.1,3.2,-1.2],fov:43,sub:'My name is Nate Ward. I am an investigator.'},
 {start:14,end:20,title:'Father and Mentor',scene:'study',from:[-.5,8.9,5.7],to:[-.3,7.5,4.6],aim:[-.7,1.3,.6],aimEnd:[-.7,1.3,.5],fov:35,sub:'My father taught me how to investigate.'},
 {start:20,end:28,title:'No Word Since',scene:'study',from:[2.5,8.8,6.3],to:[2.2,7.6,5.2],aim:[1.8,1.25,1.2],aimEnd:[1.8,1.25,1.6],fov:36,sub:'He went to Mist Harbor to investigate missing sailors.\nHe never returned.'},
 {start:28,end:36,title:'A Page to Follow',scene:'study',from:[-2.9,9.4,5.7],to:[-2.5,7.9,4.8],aim:[-1.9,1.35,1.4],aimEnd:[-1.9,1.35,.9],fov:36,sub:'The last page of his journal shows the harbor’s bell tower.'},
 {start:36,end:44,title:'The Price Paid',scene:'arm',from:[2.0,4.7,5.7],to:[1.25,5.3,6.0],aim:[1.05,4.6,0],aimEnd:[.75,5.0,0],fov:33,sub:'I chose a prosthetic arm so I could keep investigating.'},
 {start:44,end:51,title:'Leaving Home',scene:'train',from:[.7,3.8,12],to:[.35,3.9,11.3],aim:[.2,3.8,-2],aimEnd:[.55,3.9,-2],fov:42},
 {start:51,end:59,title:'Mist Harbor',scene:'harbor',from:[19,7.3,31],to:[13.5,5.6,24],aim:[-1,3,-23],aimEnd:[-1,3,-24],fov:44,sub:'Mist Harbor. This is where my father’s trail went cold.'},
 {start:59,end:68,title:'A Shadow Below',scene:'abyss',from:[4,14,14],to:[2.2,12.5,12],aim:[0,-1.5,-8],aimEnd:[0,-2.5,-10],fov:49},
 {start:68,end:76,title:'Sight and Hearsay',scene:'resolve',from:[.6,6.1,7.1],to:[.2,6.2,6.6],aim:[.05,6.1,0],aimEnd:[.05,6.2,0],fov:40,sub:'Father taught me to keep what I heard\nseparate from what I saw.'},
 {start:76,end:86,title:'Home on the Reef',scene:'arrival',from:[9.8,5.4,18.5],to:[3.0,3.5,9],aim:[-1.3,2.5,-6],aimEnd:[-1.3,2.4,-5],fov:43},
 {label:'11A',start:86,end:92,title:'A Foothold Ashore',scene:'homeOverview',from:[0,0,29],to:[0,.3,27.8],aim:[0,0,0],aimEnd:[0,.3,0],fov:47,sub:'This old quarantine station is my foothold outside the harbor.',card:{kicker:'THE OUTER REEF',title:'Home on the Reef',detail:'Old Seamen’s Quarantine Station'}},
 {label:'11B',start:92,end:98,title:'The Surgery',scene:'doctorTour',from:[-9.8,3.3,20],to:[-9.3,3.8,18],aim:[-9.8,3.3,0],aimEnd:[-9.3,3.8,0],fov:43,sub:'Husk can repair my prosthetic.\nEvery alteration has its price.',card:{kicker:'THE SAWBONES',title:'Husk',detail:'Operating chair · Workbench · Parts cabinet'}},
 {label:'11C',start:98,end:104,title:'The Ferry',scene:'ferryTour',from:[8.5,-3.7,20],to:[9.4,-4,18.8],aim:[8.5,-3.7,0],aimEnd:[9.4,-4,0],fov:43,sub:'Raven keeps the ferry.\nThis is where I board for Mist Harbor.',card:{kicker:'THE FERRYMAN',title:'Raven',detail:'Rowboat · Mooring ropes · Lanterns'}},
 {label:'11D',start:104,end:110,title:'Curtained Shrines',scene:'shrineTour',from:[0,6.7,13],to:[0,7.0,11.5],aim:[0,6.7,0],aimEnd:[0,7.0,0],fov:39,sub:'I don’t know what this is.',card:{kicker:'BEHIND THE CURTAINS',title:'Curtained Shrines',detail:''}},
 {label:'11E',start:110,end:116,title:'The Records Room',scene:'studyTour',from:[8.0,3.6,17],to:[8.0,3.4,14.8],aim:[8.0,3.6,0],aimEnd:[8.0,3.4,0],fov:43,sub:'At the desk, I piece together the clues\nand leave my records ashore.',card:{kicker:'THE RECORDS ROOM',title:'The Study',detail:'Desk · Bookshelf · Globe · Storage chest'}},
 {label:'12',start:116,end:126,title:'The Search Begins',scene:'ending',from:[5.8,5.1,10.5],to:[3.7,4.4,9],aim:[-.5,2.8,-.8],aimEnd:[-1.0,3.1,-1.2],fov:45,sub:'First, find the bell tower.\nThat is where I start looking for Father.'}
];
const END_INDEX=shots.length-1,DURATION=shots[END_INDEX].end;
const shotLabel=i=>shots[i].label||String(i+1).padStart(2,'0');
let renderer,rtA,rtB,postScene,postCamera,postMat;
let now=0,playing=false,started=false,rate=1,lastFrame=performance.now(),activeShot=-1,frameCount=0;
let ready=false,renderFailure=null,exporting=false;
const scenes={};const tex={};const waterMats=[];
const boxGeo=new THREE.BoxGeometry(1,1,1);
const mats={};
function mat(color,metalness=0,roughness=.85){return new THREE.MeshStandardMaterial({color,metalness,roughness});}
function box(g,x,y,z,w,h,d,m){const b=new THREE.Mesh(boxGeo,m);b.position.set(x,y,z);b.scale.set(w,h,d);g.add(b);return b;}
function cylinder(g,x,y,z,r,h,m,rTop=r,sides=12){const o=new THREE.Mesh(new THREE.CylinderGeometry(rTop,r,h,sides),m);o.position.set(x,y,z);g.add(o);return o;}
function line(g,a,b,r,m){const d=new THREE.Vector3().subVectors(b,a),o=new THREE.Mesh(new THREE.CylinderGeometry(r,r,d.length(),8),m);o.position.copy(a).add(b).multiplyScalar(.5);o.quaternion.setFromUnitVectors(V(0,1,0),d.normalize());g.add(o);return o;}
function plane(g,map,w,h,x,y,z,rot=-Math.PI/2,opacity=1){const p=new THREE.Mesh(new THREE.PlaneGeometry(w,h),new THREE.MeshBasicMaterial({map,transparent:true,opacity,side:THREE.DoubleSide,depthWrite:opacity===1}));p.position.set(x,y,z);p.rotation.x=rot;g.add(p);return p;}
function sceneBase(name,{background=0x172b35,fog=.018,light=1}={}){
 const scene=new THREE.Scene();scene.background=new THREE.Color(background);scene.fog=new THREE.FogExp2(background,fog);
 const camera=new THREE.PerspectiveCamera(43,16/9,.1,350);
 scene.add(new THREE.HemisphereLight(0xb5c6cb,0x29271f,.9*light));
 const key=new THREE.DirectionalLight(0xd6e2dc,1.7*light);key.position.set(-15,28,15);scene.add(key);
 const fill=new THREE.DirectionalLight(0xb3976b,.5*light);fill.position.set(8,7,-7);scene.add(fill);
 const o={scene,camera,updates:[],portraits:[],update(t,u,idx){for(const f of this.updates)f(t,u,idx);for(const p of this.portraits){if(p.userData.cameraLayer)p.quaternion.copy(this.camera.quaternion);else p.rotation.y=Math.atan2(this.camera.position.x-p.position.x,this.camera.position.z-p.position.z);}}};scenes[name]=o;return o;
}
function portrait(o,x,y,z,height,opacity=1,tint=0xffffff){const p=plane(o.scene,tex.portrait,height*2/3,height,x,y,z,0,opacity);p.material.depthWrite=false;p.material.color.set(tint);p.material.toneMapped=false;p.name='Nate Ward — existing approved portrait';o.portraits.push(p);return p;}
function roof(g,w,d,y,h,m){const s=new THREE.Shape();s.moveTo(-w/2,0);s.lineTo(0,h);s.lineTo(w/2,0);s.lineTo(-w/2,0);const geo=new THREE.ExtrudeGeometry(s,{depth:d,bevelEnabled:false});const mesh=new THREE.Mesh(geo,m);mesh.position.set(0,y,-d/2);g.add(mesh);return mesh;}
function building(parent,x,z,w,h,d,seed=3,scale=1){const g=new THREE.Group();g.position.set(x,0,z);g.scale.setScalar(scale);parent.add(g);box(g,0,h/2,0,w,h,d,mats.stone);const fm=new THREE.MeshStandardMaterial({map:tex.facades[seed%tex.facades.length],color:0xa8aba3,roughness:.9});
 box(g,0,h/2,d/2+.015,w,h,.025,fm);const side=box(g,-w/2-.015,h/2,0,.025,h,d,fm);side.material=fm;
 box(g,w/2+.015,h/2,0,.025,h,d,fm);box(g,0,h-.1,0,w+.5,.3,d+.5,mats.trim);box(g,0,.25,0,w+.3,.5,d+.3,mats.stoneDark);roof(g,w+.55,d+.4,h,2.4,mats.roof);
 cylinder(g,w*.26,h+2.3,-d*.15,.27,2.6,mats.brick,.27,4);cylinder(g,w*.26,h+3.7,-d*.15,.4,.25,mats.trim,.4,4);return g;
}
function tower(parent,x,z,h=25,scale=1){const g=new THREE.Group();g.position.set(x,0,z);g.scale.setScalar(scale);parent.add(g);box(g,0,h*.43,0,4,h*.86,4,mats.stoneDark);for(const y of [2,h*.42,h*.72,h*.86])box(g,0,y,0,4.5,.35,4.5,mats.trim);
 for(const xx of [-1.8,1.8])for(const zz of [-1.8,1.8])box(g,xx,h*.43,zz,.3,h*.9,.3,mats.stone);
 for(const zz of [-2.02,2.02])for(const xx of [-.9,.9])box(g,xx,h*.76,zz,.5,3,.04,mats.black);
 const dial=canvasTexture(256,256,(c)=>{c.fillStyle='#9e977a';c.beginPath();c.arc(128,128,113,0,Math.PI*2);c.fill();c.strokeStyle='#303b3c';c.lineWidth=7;c.stroke();c.lineWidth=3;for(let i=0;i<12;i++){const a=i/12*Math.PI*2;c.beginPath();c.moveTo(128+Math.sin(a)*87,128+Math.cos(a)*87);c.lineTo(128+Math.sin(a)*101,128+Math.cos(a)*101);c.stroke();}c.lineWidth=7;c.beginPath();c.moveTo(128,64);c.lineTo(128,128);c.lineTo(165,150);c.stroke();});
 plane(g,dial,2.3,2.3,0,h*.57,2.04,0);const top=new THREE.Mesh(new THREE.ConeGeometry(3.2,6,4),mats.roof);top.rotation.y=Math.PI/4;top.position.y=h+1.3;g.add(top);line(g,V(0,h+4.5,0),V(0,h+6,0),.05,mats.brass);line(g,V(-.5,h+5.6,0),V(.5,h+5.6,0),.04,mats.brass);return g;}
function lamp(o,x,z,h=5,intensity=9){const g=new THREE.Group();g.position.set(x,0,z);o.scene.add(g);cylinder(g,0,h/2,0,.075,h,mats.iron);cylinder(g,0,.18,0,.26,.36,mats.iron);box(g,0,h+.35,0,.55,.8,.55,mats.lamp);const cap=new THREE.Mesh(new THREE.ConeGeometry(.48,.5,4),mats.iron);cap.rotation.y=Math.PI/4;cap.position.y=h+.98;g.add(cap);const light=new THREE.PointLight(0xffbd68,intensity,15,1.6);light.position.set(x,h+.25,z);o.scene.add(light);const glow=new THREE.Sprite(new THREE.SpriteMaterial({map:tex.glow,color:0xffce85,transparent:true,opacity:.55,depthWrite:false,blending:THREE.AdditiveBlending}));glow.scale.set(5,5,1);glow.position.set(x,h+.3,z);o.scene.add(glow);return g;}
function fogBanks(o,count=8,spread=80){const r=random(17);for(let i=0;i<count;i++){const p=plane(o.scene,tex.fog,40+r()*30,5+r()*7,(r()-.5)*spread,3+r()*4,-15-i*9,0,.21+r()*.14);p.material.depthWrite=false;p.material.color.set(0x9db5b6);const base=p.position.x;o.updates.push(t=>{p.position.x=base+Math.sin(t*.06+i)*8;});}}
function rain(o,count=500,extent=60){const r=random(66),data=new Float32Array(count*6),origin=[];for(let i=0;i<count;i++)origin.push([(r()-.5)*extent,r()*30,(r()-.5)*extent]);const geo=new THREE.BufferGeometry();geo.setAttribute('position',new THREE.BufferAttribute(data,3));const rain=new THREE.LineSegments(geo,new THREE.LineBasicMaterial({color:0xa1b5bc,transparent:true,opacity:.12,depthWrite:false}));o.scene.add(rain);o.updates.push(t=>{origin.forEach(([x,y,z],i)=>{const yy=((y-t*8)%30+30)%30;const xx=x+(yy-y)*.09;data.set([xx,yy,z,xx-.06,yy-.65,z],i*6);});geo.attributes.position.needsUpdate=true;});}
function smoke(o,x,y,z){const r=random(32);const data=new Float32Array(75*3),base=[];for(let i=0;i<75;i++)base.push([r(),r(),r()]);const geo=new THREE.BufferGeometry();geo.setAttribute('position',new THREE.BufferAttribute(data,3));const pts=new THREE.Points(geo,new THREE.PointsMaterial({map:tex.fog,size:3.5,transparent:true,opacity:.18,color:0xb9cac6,depthWrite:false}));o.scene.add(pts);o.updates.push(t=>{base.forEach(([a,b,c],i)=>{const age=(a+t*.12)%1;data.set([x+age*8+(b-.5)*age*5,y+age*9,z+(c-.5)*age*5],i*3);});geo.attributes.position.needsUpdate=true;});}
function water(o,{alpha=1,y=0,color=0x122e39}={}){const m=new THREE.ShaderMaterial({uniforms:{uTime:{value:0},uAlpha:{value:alpha},uColor:{value:new THREE.Color(color)}},vertexShader:waterVertex,fragmentShader:waterFragment,transparent:alpha<1,depthWrite:alpha===1,side:THREE.DoubleSide});const p=new THREE.Mesh(new THREE.PlaneGeometry(280,280,100,100),m);p.rotation.x=-Math.PI/2;p.position.y=y;o.scene.add(p);waterMats.push(m);return p;}
function boat(parent){const g=new THREE.Group();parent.add(g);const pos=[],idx=[];const slices=[[-4,0],[-3,.95],[-1.6,1.25],[1.8,1.2],[3.4,.6],[4.0,0]];slices.forEach(([z,w])=>{pos.push(-w,.7,z,w,.7,z,-w*.6,-.3,z,w*.6,-.3,z);});for(let i=0;i<slices.length-1;i++){let a=i*4,b=a+4;idx.push(a,b,a+2,b,b+2,a+2,a+1,a+3,b+1,b+1,a+3,b+3,a+2,b+2,a+3,b+2,b+3,a+3);}const geo=new THREE.BufferGeometry();geo.setAttribute('position',new THREE.Float32BufferAttribute(pos,3));geo.setIndex(idx);geo.computeVertexNormals();g.add(new THREE.Mesh(geo,new THREE.MeshStandardMaterial({color:0x30271e,side:THREE.DoubleSide,roughness:.78})));for(const x of [-1,1])line(g,V(x,.73,-2.8),V(x,.73,2.5),.055,mats.wood);for(const z of [-1.7,.5,2.3])box(g,0,.55,z,2.05,.15,.42,mats.wood);line(g,V(-1.1,.7,-.6),V(-4,.3,1.2),.065,mats.wood);return g;}
function station(parent,x,z){const g=new THREE.Group();g.position.set(x,0,z);parent.add(g);box(g,0,.1,0,18,.9,13,mats.stoneDark);box(g,0,2.2,0,13,4.4,7,mats.stone);roof(g,13.7,8,4.4,3.1,mats.roof);box(g,-2,2.1,3.55,1.8,3.8,.12,mats.wood);box(g,-2,4,3.65,2.7,.12,.2,mats.brass);
 for(const xx of [-5,1.2,4.7]){box(g,xx,2.6,3.58,1.35,1.9,.08,mats.windowGlow);box(g,xx,2.6,3.66,.07,2,.1,mats.iron);box(g,xx,2.6,3.66,1.4,.06,.1,mats.iron);}
 const sign=canvasTexture(1024,192,(c,w,h)=>{c.fillStyle='#2b3938';c.fillRect(0,0,w,h);c.strokeStyle='#9f9368';c.lineWidth=5;c.strokeRect(9,9,w-18,h-18);c.fillStyle='#bcb18a';c.textAlign='center';c.font='52px Georgia';c.fillText('Seamen’s Quarantine Station',w/2,92);c.font='28px Georgia';c.fillText('The Outer Reef',w/2,149);});plane(g,sign,6.8,1.275,0,4.15,3.62,0);
 cylinder(g,-4.7,6.2,-1,.4,3.1,mats.brick,.4,4);box(g,-2,.18,9,2.3,.35,12,mats.wood);for(let zz=4;zz<15;zz+=1)box(g,-2,.4,zz,2.7,.12,.15,mats.wood);for(const xx of [-3.5,-.5])for(const zz of [4,8,13])cylinder(g,xx,.4,zz,.12,2.5,mats.wood);return g;}

function makeCity(){const o=sceneBase('city',{background:0x28383d,fog:.012,light:.85});const g=o.scene;const ground=new THREE.Mesh(new THREE.PlaneGeometry(130,210),new THREE.MeshStandardMaterial({map:tex.cobble,color:0x889492,roughness:.5,metalness:.25}));ground.rotation.x=-Math.PI/2;ground.position.z=-55;g.add(ground);
 const r=random(6);for(let i=0;i<9;i++){building(g,-15,-i*12-6,9,10+r()*10,10,i);building(g,15,-i*13-5,10,10+r()*11,11,i+2);}for(let i=0;i<5;i++){lamp(o,-7.4,-i*17-3,5.3,14);lamp(o,7.4,-i*17-10,5.3,12);}
 for(let i=-6;i<=6;i++){box(g,i*6.5,3.6,-52,1.6,7.2,3.3,mats.brick);box(g,i*6.5,7.3,-52,6.6,.9,4.2,mats.brick);const arch=new THREE.Shape();arch.moveTo(-2.5,0);arch.lineTo(-2.5,3);arch.quadraticCurveTo(0,6,2.5,3);arch.lineTo(2.5,0);arch.lineTo(2.5,4.9);arch.lineTo(-2.5,4.9);arch.lineTo(-2.5,0);const a=new THREE.Mesh(new THREE.ExtrudeGeometry(arch,{depth:3,bevelEnabled:false}),mats.brick);a.position.set(i*6.5+3.25,2.9,-53.5);g.add(a);}
 const train=new THREE.Group();train.position.set(-25,8.6,-52);g.add(train);for(let i=0;i<5;i++){box(train,-i*5.9,0,0,5.2,1.8,2.4,mats.train);box(train,-i*5.9,.98,0,5.4,.25,2.7,mats.roof);for(let j=0;j<3;j++)box(train,-i*5.9-1.5+j*1.5,.3,1.23,.65,.7,.04,mats.windowGlow);}cylinder(train,2,1.2,0,.3,2,mats.iron);o.updates.push(t=>{train.position.x=-20+t*3;});smoke(o,2,11,-52);smoke(o,-15,22,-17);
 // Tiny human silhouettes and a delivery carriage establish a lived-in street.
 for(let i=0;i<14;i++){const person=new THREE.Group();person.position.set((i%2?1:-1)*(6.3+r()),0,-8-i*6);g.add(person);cylinder(person,0,.85,0,.2,1.4,mats.black,.13);const head=new THREE.Mesh(new THREE.SphereGeometry(.14,8,8),mats.black);head.position.y=1.68;person.add(head);cylinder(person,0,1.79,0,.23,.08,mats.black);}
 const cart=new THREE.Group();cart.position.set(3,0,-17);g.add(cart);box(cart,0,1.65,0,2.2,2,3,mats.train);for(const xx of [-1.2,1.2])for(const zz of [-1.1,1.1]){const wh=new THREE.Mesh(new THREE.TorusGeometry(.65,.055,6,20),mats.iron);wh.rotation.y=Math.PI/2;wh.position.set(xx,.7,zz);cart.add(wh);}
 const horse=new THREE.Group();horse.position.set(3,0,-13.5);g.add(horse);const body=new THREE.Mesh(new THREE.CapsuleGeometry(.37,.9,4,8),mats.black);body.rotation.x=Math.PI/2;body.position.y=1.4;horse.add(body);for(const xx of [-.24,.24])for(const zz of [-.4,.4])line(horse,V(xx,1.3,zz),V(xx,.1,zz+.1),.07,mats.black);line(horse,V(0,1.5,.5),V(0,2.2,.9),.18,mats.black);box(horse,0,2.2,1,.28,.32,.55,mats.black);fogBanks(o,11,85);rain(o,650,90);return o;}

function makeStudy(name='study'){const atPort=name==='ending';const o=sceneBase(name,{background:atPort?0x233d49:0x101d22,fog:.011,light:.8});const g=o.scene;
 const wmat=new THREE.MeshStandardMaterial({map:tex.wood,color:atPort?0x879e9b:0xbaa88d,roughness:.78});
 // BoxGeometry's third material group is the upper face. Keep the grain local to this desktop.
 const desktop=box(g,0,1,0,13,.45,7.5,[wmat,wmat,mats.desktop,wmat,wmat,wmat]);desktop.name='Study writing desk';
 for(const x of [-5.5,5.5])for(const z of [-2.7,2.7])box(g,x,-.6,z,.45,3,.45,mats.wood);
 const floor=new THREE.Mesh(new THREE.PlaneGeometry(50,45),mats.wood);floor.rotation.x=-Math.PI/2;floor.position.y=-2;g.add(floor);
 const wallMat=new THREE.MeshStandardMaterial({map:tex.wall,color:atPort?0x68949c:0x718582,roughness:1});box(g,-7,4,-4.6,5,13,.4,wallMat);box(g,6,4,-4.6,6,13,.4,wallMat);box(g,0,9,-4.6,10,3,.4,wallMat);box(g,0,0,-4.6,10,2,.4,wallMat);
 box(g,-.3,5.2,-5,7.2,7.2,.1,new THREE.MeshBasicMaterial({color:0x30454b,transparent:true,opacity:.25,depthWrite:false}));for(const xx of [-3.6,-.3,3])box(g,xx,5,-4.7,.12,7.8,.2,mats.iron);for(const y of [1.6,5.2,8.6])box(g,-.3,y,-4.7,6.9,.13,.2,mats.iron);
 const silhou=new THREE.Group();silhou.position.set(0,1,-12);g.add(silhou);if(atPort){const portTower=tower(silhou,-19,-25,18,.7);portTower.position.y=-2;box(silhou,-19,-2.5,-25,32,1.2,10,mats.stoneDark);for(const [x,z,w,h,d,seed,scale] of [[-25,-27,5,5,5,2,.7],[-14,-28,6,7,5,3,.65],[-9,-29,5,4,5,4,.7]]){const b=building(silhou,x,z,w,h,d,seed,scale);b.position.y=-2;}water(o,{y:-2.1,color:0x17333f});const buoy=new THREE.Mesh(new THREE.TorusGeometry(.8,.18,12,48),new THREE.MeshStandardMaterial({color:0xb8b19b,roughness:.9}));buoy.position.set(5.5,5.8,-4.15);g.add(buoy);line(g,V(4.6,6.7,-4),V(6.4,4.9,-4),.035,mats.wood);const sign=canvasTexture(768,192,(c,w,h)=>{c.fillStyle='#273f43';c.fillRect(0,0,w,h);c.strokeStyle='#919e8c';c.lineWidth=4;c.strokeRect(7,7,w-14,h-14);c.fillStyle='#c1c6ae';c.textAlign='center';c.font='49px Georgia';c.fillText('The Records Room',w/2,87);c.font='28px Georgia';c.fillText('Quarantine Station',w/2,146);});plane(g,sign,3.8,.95,5.7,3.8,-4.15,0);}else{building(silhou,0,0,5,5,4,1);tower(silhou,5,-10,14,.55);}
 const cert=plane(g,tex.certificate,3.7,5.05,-.7,1.255,.65);cert.rotation.z=.035;
 const letter=plane(g,tex.letter,3.8,5.2,1.85,1.28,1.2);letter.rotation.z=-.075;
 const bookBase=makeStudyJournal(g,mats.studyProps);const sketch=plane(g,tex.sketch,3.92,5.36,-1.9,1.41,1.2);if(atPort){bookBase.position.x=1.4;sketch.position.x+=1.4;}makeClosedNotebook(g,mats.studyProps,tex.cover);
 makeStudyDeskProps(g,mats.studyProps);
 const hero=portrait(o,-3.1,3.6,-2.2,11.5,.98,0xd7dedd);hero.userData.cameraLayer=true;hero.material.depthTest=false;hero.material.fog=false;hero.renderOrder=9;const light=new THREE.DirectionalLight(0xe6bd83,.6);light.position.set(5,5,8);g.add(light);
 o.updates.push((t,u,idx)=>{cert.visible=idx===1||idx===2;letter.visible=idx===1||idx===3;sketch.visible=idx===4||idx===END_INDEX;bookBase.visible=sketch.visible;hero.visible=idx===1||idx===END_INDEX;hero.scale.setScalar(atPort?.8:1);hero.position.copy(o.camera.localToWorld(V(atPort?-5.1:-4.0,(atPort?-1.3:-2.2)+Math.sin(t*.7)*.012,-12)));hero.material.color.set(idx===END_INDEX?0xcbd5d6:0xc8d1d1);});return o;}

function makeArm(){const o=sceneBase('arm',{background:0x111d22,fog:.008,light:.7});box(o.scene,0,4,-3,30,20,.3,new THREE.MeshStandardMaterial({map:tex.wall,color:0x394e51,roughness:1}));const hero=portrait(o,0,4.45,0,9.0,1,0xf0ece1);const rim=new THREE.PointLight(0xe7b86d,45,12);rim.position.set(3,5,2);o.scene.add(rim);const p=plane(o.scene,tex.fog,22,11,0,3,-1,0,.2);p.material.depthWrite=false;o.updates.push(t=>{hero.position.y=4.45+Math.sin(t*.65)*.015;p.position.x=Math.sin(t*.07)*3;});return o;}
function makeTrain(){
 const o=sceneBase('train',{background:0x354c58,fog:.009,light:.85}),g=o.scene;
 // The portrait supplies identity and blocking; the model supplies natural acting.
 box(g,0,-.65,0,25,.4,20,mats.wood);
 const panel=new THREE.MeshStandardMaterial({map:tex.wood,color:0x4c4b3b,roughness:.76});
 box(g,-8,3.7,-3.1,6.6,24,.6,panel);box(g,10,3.7,-3.1,5,24,.6,panel);
 box(g,1.3,12.1,-3.1,12.5,10.2,.6,panel);box(g,1.3,-.2,-3.1,12.5,2.6,.6,panel);
 for(const x of [-4.7,2.5,7.3])box(g,x,4.1,-2.7,.16,6.1,.4,mats.brass);
 for(const y of [1.1,7.1])box(g,1.3,y,-2.7,12.2,.15,.4,mats.brass);
 box(g,1.3,.98,-2.35,12.5,.18,.85,mats.wood);
 // Keep the seat behind Nate; its back must not intersect his torso.
 box(g,-6.1,.8,-.9,2.1,1.5,2.0,mats.velvet);box(g,-6.8,2.2,-1.4,.4,3.8,2.1,mats.velvet);
 const hero=portrait(o,-3.3,1.9,.65,10.8,1,0xd4dce0);hero.material.fog=false;
 const city=new THREE.Group();g.add(city);
 box(city,25,-1.5,-26,114,1.2,21,mats.stoneDark);
 for(let i=0;i<8;i++)building(city,-18+i*11,-26-(i%2)*4,6.5,4+(i%4)*1.4,6,i);
 water(o,{y:-2.2,color:0x243e4b});
 box(g,0,-1.3,-8,400,1,8,mats.stoneDark);
 const coast=new THREE.Group();g.add(coast);
 for(let i=0;i<8;i++){const hill=new THREE.Mesh(new THREE.SphereGeometry(13,16,8),mats.stoneDark);hill.scale.set(1.9,.13,1);hill.position.set(-100+i*30,-1.7,-82-(i%3)*9);coast.add(hill);}
 const nearPoles=new THREE.Group();g.add(nearPoles);
 for(let i=0;i<6;i++){cylinder(nearPoles,-30+i*35,3.7,-10,.09,10,mats.iron);box(nearPoles,-30+i*35,7.8,-10,2.6,.1,.1,mats.iron);}
 const warm=new THREE.PointLight(0xe5b679,26,14,1.8);warm.position.set(-6,7.5,4);g.add(warm);
 o.updates.push(t=>{const elapsed=t-44;city.position.x=-elapsed*17;coast.position.x=-elapsed*.8;nearPoles.position.x=-elapsed*23;hero.position.y=1.9+Math.sin(elapsed*8)*.009;});return o;
}
function makeHarbor(){
 const o=sceneBase('harbor',{background:0x243d49,fog:.012,light:.85});water(o);
 station(o.scene,-10,-18);
 for(let i=0;i<15;i++)building(o.scene,-37+i*5.7,-76-(i%3)*5,5,4+(i%4)*1.2,6,i);
 // Keep the journal's pointed bell tower on the mainland, beyond open water.
 tower(o.scene,6,-77,25);box(o.scene,0,.1,-81,120,2,25,mats.stoneDark);
 const island=new THREE.Mesh(new THREE.DodecahedronGeometry(11,0),mats.stoneDark);
 island.scale.set(1.1,.18,1);island.position.set(-10,-1,-18);o.scene.add(island);
 const b=boat(o.scene);
 const nate=portrait(o,4,1.9,4.6,1.9,1,0xb0c2c9);
 // The upper-body crop blocks a seated passenger without distorting his identity.
 const seatedMap=tex.portrait.clone();seatedMap.repeat.set(1,.6);seatedMap.offset.set(0,.4);
 nate.material.map=seatedMap;nate.geometry.dispose();nate.geometry=new THREE.PlaneGeometry(1.9*(2/3)/.6,1.9);
 const wake=new THREE.Group();b.add(wake);
 for(const side of [-1,1]){
  const points=Array.from({length:18},(_,i)=>{const a=i/17;return V(side*(1.1+a*1.1),-.18,1.9+a*5.2);});
  wake.add(new THREE.Line(new THREE.BufferGeometry().setFromPoints(points),new THREE.LineBasicMaterial({color:0x9faeab,transparent:true,opacity:.18,depthWrite:false})));
 }
 o.updates.push((t,u)=>{const elapsed=t-51,bob=Math.sin(elapsed*.95)*.045;
  b.position.set(lerp(4,-1,u),.3+bob,lerp(5,-1.5,u));b.rotation.set(Math.sin(elapsed*.8)*.007,.65,Math.sin(elapsed*.7)*.012);
  nate.position.set(b.position.x,b.position.y+1.6,b.position.z-.4);nate.rotation.z=b.rotation.z;
 });
 lamp(o,-13,-12,4.8,11);fogBanks(o,12,110);return o;
}
function makeAbyss(){const o=sceneBase('abyss',{background:0x183a49,fog:.009,light:.65});water(o,{alpha:.30,color:0x244a5a});
 const fishTexture=canvasTexture(2048,768,(c,w,h)=>{c.clearRect(0,0,w,h);const shape=()=>{c.beginPath();c.moveTo(105,384);c.bezierCurveTo(145,260,400,205,710,225);c.bezierCurveTo(850,140,970,110,1100,175);c.lineTo(1020,246);c.bezierCurveTo(1300,250,1480,315,1660,350);c.bezierCurveTo(1750,325,1845,235,1940,170);c.lineTo(1895,370);c.lineTo(1960,595);c.bezierCurveTo(1810,530,1740,435,1660,420);c.bezierCurveTo(1480,465,1260,500,1030,506);c.lineTo(1160,655);c.bezierCurveTo(940,635,800,560,715,542);c.bezierCurveTo(400,566,155,505,105,384);c.closePath();};c.filter='blur(31px)';c.fillStyle='rgba(0,0,0,.72)';shape();c.fill();c.filter='blur(12px)';c.fillStyle='rgba(0,0,0,.60)';shape();c.fill();});
 const shadow=new THREE.Mesh(new THREE.PlaneGeometry(78,29.25),new THREE.MeshBasicMaterial({map:fishTexture,color:0x020b12,transparent:true,opacity:.9,side:THREE.DoubleSide,depthWrite:false,fog:false}));shadow.rotation.x=-Math.PI/2;shadow.position.set(43,-2.7,-10);o.scene.add(shadow);
 // A small portion of the actual boat anchors the enormous scale of the shadow.
 const b=boat(o.scene);b.position.set(12.5,.3,1.7);b.rotation.y=.1;
 o.updates.push((t,u)=>{const elapsed=t-59;
  shadow.position.x=lerp(56,-65,u);shadow.position.z=-10+Math.sin(u*Math.PI);
  shadow.rotation.z=Math.sin(u*Math.PI*2)*.018;
  shadow.material.opacity=smooth(u/.10)*(1-smooth((u-.91)/.09))*.93;
  b.position.y=.3+Math.sin(elapsed*.9)*.035;b.rotation.z=Math.sin(elapsed*.75)*.008;
 });return o;}
function makeResolve(){const o=sceneBase('resolve',{background:0x1b333e,fog:.022,light:.85});water(o);const hero=portrait(o,0,4.2,0,8.4,1,0xcbd9dd);const rim=new THREE.PointLight(0xd4a15e,16,13);rim.position.set(5,5,3);o.scene.add(rim);const b=boat(o.scene);b.position.set(0,-.3,0);const note=plane(o.scene,tex.notes,1.8,2.46,1,2.9,1.1,0);note.rotation.z=-.14;fogBanks(o,6,80);o.updates.push((t,u)=>{hero.position.y=4.2+Math.sin(t*.7)*.018;note.position.y=lerp(1.5,2.9,smooth(u/.5));});return o;}
function makeArrival(){
 const o=sceneBase('arrival',{background:0x203945,fog:.018,light:.9});water(o);station(o.scene,0,-8);
 const reef=new THREE.Mesh(new THREE.DodecahedronGeometry(11,0),mats.stoneDark);
 reef.scale.set(1.1,.18,1);reef.position.set(0,-1,-8);o.scene.add(reef);
 lamp(o,-4.6,-1,4.5,22);
 // The arrival cut begins after mooring; keep the boat beside the pier.
 const b=boat(o.scene);b.position.set(1.1,.25,3.3);
 line(o.scene,V(-.5,.95,0),V(0,1,.7),.025,mats.wood);
 line(o.scene,V(-.5,.95,5),V(0,1,5),.025,mats.wood);
 const hero=portrait(o,-2,2.01,4.8,3.1,1,0xb5c4c7);
 const glow=new THREE.PointLight(0xffcc86,45,16);glow.position.set(-2,3,-3.5);o.scene.add(glow);
 fogBanks(o,9,90);rain(o,280,45);
 o.updates.push((t,u)=>{const elapsed=t-76,walk=smooth((u-.1)/.75);
  hero.position.z=lerp(4.8,-2.4,walk);
  hero.position.y=2.01+smooth((-hero.position.z-1.4)/.5)*.09+Math.sin(walk*Math.PI*12)*.018*Math.sin(walk*Math.PI);
  b.position.y=.25+Math.sin(elapsed*.9)*.025;b.rotation.z=Math.sin(elapsed*.7)*.006;
 });return o;
}

function createPost(){postScene=new THREE.Scene();postCamera=new THREE.OrthographicCamera(-1,1,1,-1,0,1);postMat=new THREE.ShaderMaterial({uniforms:{tA:{value:null},tB:{value:null},blend:{value:0},time:{value:0},black:{value:0}},vertexShader:'varying vec2 vUv;void main(){vUv=uv;gl_Position=vec4(position.xy,0.,1.);}',fragmentShader:`uniform sampler2D tA;uniform sampler2D tB;uniform float blend;uniform float time;uniform float black;varying vec2 vUv;float hash(vec2 p){return fract(sin(dot(p,vec2(12.9898,78.233))+time*.13)*43758.5453);}void main(){vec3 col=mix(texture2D(tA,vUv).rgb,texture2D(tB,vUv).rgb,blend);vec2 q=vUv*(1.-vUv.yx);float vig=pow(clamp(q.x*q.y*18.,0.,1.),.24);col*=mix(.43,1.,vig);col+=vec3(hash(gl_FragCoord.xy)-.5)*.0045;col=mix(col,vec3(.012,.022,.03),black);gl_FragColor=vec4(col,1.);
#include <tonemapping_fragment>
#include <colorspace_fragment>
}`,depthTest:false,depthWrite:false});postScene.add(new THREE.Mesh(new THREE.PlaneGeometry(2,2),postMat));}
function resize(){if(exporting)return;const rect=$('#screen').getBoundingClientRect(),dpr=Math.min(window.devicePixelRatio||1,1.6);renderer.setPixelRatio(dpr);renderer.setSize(rect.width,rect.height,false);const w=Math.floor(rect.width*dpr),h=Math.floor(rect.height*dpr);rtA.setSize(w,h);rtB.setSize(w,h);for(const o of Object.values(scenes)){o.camera.aspect=rect.width/rect.height;o.camera.updateProjectionMatrix();}if(ready)render(now);}
function shotIndex(t){return t>=DURATION?END_INDEX:Math.max(0,shots.findIndex(s=>t>=s.start&&t<s.end));}
function renderShot(idx,t,target){const s=shots[idx],o=scenes[s.scene],u=clamp((t-s.start)/(s.end-s.start),0,1),e=smooth(u);
 const move=idx===END_INDEX?smooth(clamp((t-s.start)/6,0,1)):e;o.camera.position.set(...s.from).lerp(V(...s.to),move);const aim=V(...s.aim).lerp(V(...(s.aimEnd||s.aim)),move);o.camera.lookAt(aim);o.camera.fov=s.fov;o.camera.updateProjectionMatrix();o.update(t,u,idx);renderer.setRenderTarget(target);renderer.render(o.scene,o.camera);
}
function render(t){const idx=shotIndex(t),s=shots[idx];for(const m of waterMats)m.uniforms.uTime.value=t;renderShot(idx,t,rtA);const blend=idx<END_INDEX?smooth((t-(s.end-.65))/.65):0;if(blend>0)renderShot(idx+1,shots[idx+1].start+.06,rtB);postMat.uniforms.tA.value=rtA.texture;postMat.uniforms.tB.value=blend>0?rtB.texture:rtA.texture;postMat.uniforms.blend.value=blend;postMat.uniforms.time.value=t;postMat.uniforms.black.value=idx===END_INDEX?smooth((t-(DURATION-4))/2.6)*.82:0;renderer.setRenderTarget(null);renderer.render(postScene,postCamera);frameCount++;updateUI(idx,t);}
function updateUI(idx,t){const s=shots[idx],local=t-s.start;if(activeShot!==idx){activeShot=idx;$('#shotNumber').textContent=shotLabel(idx);$('#shotName').textContent=s.title;$('#chapterMark').textContent=`PROLOGUE / ${shotLabel(idx)}`;document.querySelectorAll('.chapter').forEach((el,i)=>el.classList.toggle('active',i===idx));if(s.card){$('#tourKicker').textContent=s.card.kicker;$('#tourTitle').textContent=s.card.title;$('#tourDetail').textContent=s.card.detail;}}
 $('#currentTime').textContent=format(t);$('#seek').value=t;$('#seek').style.setProperty('--progress',`${t/DURATION*100}%`);
 const sub=$('#subtitle'),subEnd=idx===END_INDEX?DURATION-4:s.end-.55;sub.textContent=s.sub?`[${s.sub}]`:'';sub.style.opacity=started&&s.sub&&local>.65&&t<subEnd?Math.min(smooth((local-.65)/.5),smooth((subEnd-t)/.5)):0;
 const era=$('#era');era.style.opacity=started&&idx===0?smooth((t-.6)/1.1)*(1-smooth((t-4.6)/.8)):0;
 $('#filmTitle').style.opacity=started&&idx===END_INDEX?smooth((t-(DURATION-4))/1.5):0;
 $('#locationMark').style.opacity=started&&idx===END_INDEX?smooth(local/.8)*(1-smooth((local-5)/1.2)):0;
 $('#tourLabel').style.opacity=started&&s.card?smooth(local/.65)*(1-smooth((t-(s.end-.6))/.6)):0;
 $('#endOverlay').style.display=started&&t>=DURATION?'flex':'none';$('#togglePlay').textContent=playing?'Ⅱ':'▶';$('#togglePlay').setAttribute('aria-label',playing?'Pause':'Play');
}
function format(t){return `${String(Math.floor(t/60)).padStart(2,'0')}:${String(Math.floor(t%60)).padStart(2,'0')}`;}
function begin(){if(!ready)return;started=true;$('#startOverlay').style.display='none';if(now>=DURATION)now=0;playing=true;lastFrame=performance.now();}
function setTime(t,{play}={}){now=clamp(Number(t)||0,0,DURATION);started=true;$('#startOverlay').style.display='none';if(play!==undefined)playing=play;if(now>=DURATION)playing=false;render(now);}
function toggle(){if(!started||now>=DURATION){begin();return;}playing=!playing;lastFrame=performance.now();updateUI(shotIndex(now),now);}
function setupControls(){shots.forEach((s,i)=>{const b=document.createElement('button');b.className='chapter';b.innerHTML=`<small>${shotLabel(i)} <em style="font-style:normal;opacity:.5;margin-left:4px">${format(s.start)}</em></small><span>${s.title}</span>`;b.title=`Jump to shot ${shotLabel(i)}: ${s.title}`;b.onclick=()=>setTime(s.start+1.5,{play:false});$('#chapters').append(b);if(i>0){const m=document.createElement('i');m.style.left=`${s.start/DURATION*100}%`;$('#timelineMarks').append(m);}});
 $('#startButton').onclick=begin;$('#togglePlay').onclick=toggle;$('#replay').onclick=()=>{setTime(0,{play:true});};$('#endReplay').onclick=()=>setTime(0,{play:true});$('#seek').addEventListener('input',e=>setTime(e.target.value));$('#speed').onchange=e=>{rate=Number(e.target.value);};
 const full=()=>{const p=$('#screen');if(document.fullscreenElement)document.exitFullscreen();else p.requestFullscreen().catch(()=>{});};$('#fullscreen').onclick=full;
 window.addEventListener('keydown',e=>{if(exporting||/INPUT|SELECT|BUTTON/.test(document.activeElement.tagName))return;if(e.code==='Space'){e.preventDefault();toggle();}if(e.code==='ArrowRight'){e.preventDefault();setTime(now+5);}if(e.code==='ArrowLeft'){e.preventDefault();setTime(now-5);}if(e.code==='KeyF')full();});
 document.addEventListener('visibilitychange',()=>{lastFrame=performance.now();});new ResizeObserver(resize).observe($('#screen'));document.addEventListener('fullscreenchange',resize);
}

async function init(){
 try{
 await document.fonts.load('32px PenHand');
 renderer=new THREE.WebGLRenderer({canvas:$('#film'),antialias:true,alpha:false,powerPreference:'high-performance'});renderer.outputColorSpace=THREE.SRGBColorSpace;renderer.toneMapping=THREE.ACESFilmicToneMapping;renderer.toneMappingExposure=1.15;
 rtA=new THREE.WebGLRenderTarget(1280,720);rtB=new THREE.WebGLRenderTarget(1280,720);
 tex.portrait=await new THREE.TextureLoader().loadAsync('./assets/nate-ward.png');tex.portrait.colorSpace=THREE.SRGBColorSpace;tex.portrait.anisotropy=renderer.capabilities.getMaxAnisotropy();tex.wood=woodTexture();tex.cobble=cobbleTexture();tex.glow=glowTexture();tex.fog=fogTexture();tex.wall=wallTexture();tex.facades=Array.from({length:5},(_,i)=>facadeTexture(i+10));for(const k of ['certificate','letter','sketch','notes','cover'])tex[k]=documentTexture(k);
 const deskLoader=new THREE.TextureLoader();
 const [deskColor,deskNormal,deskRoughness]=await Promise.all(['color.jpg','normal-gl.jpg','roughness-desk.png'].map(file=>deskLoader.loadAsync(`./assets/materials/wood-table/${file}`)));
 for(const map of [deskColor,deskNormal,deskRoughness]){map.wrapS=map.wrapT=THREE.RepeatWrapping;map.center.set(.5,.5);map.rotation=Math.PI/2;map.repeat.set(1,13/7.5);map.offset.set(.07,.13);map.anisotropy=renderer.capabilities.getMaxAnisotropy();}
 deskColor.colorSpace=THREE.SRGBColorSpace;
 mats.desktop=new THREE.MeshStandardMaterial({map:deskColor,normalMap:deskNormal,normalScale:new THREE.Vector2(.14,.14),roughnessMap:deskRoughness,color:0xa9bdcb,roughness:1,metalness:0});
 Object.assign(mats,{stone:mat(0x465354),stoneDark:mat(0x283e47),trim:mat(0x5d6663),roof:mat(0x1c2c32,.1),brick:mat(0x42433c),wood:new THREE.MeshStandardMaterial({map:tex.wood,color:0x9b8262,roughness:.8}),iron:mat(0x1e292b,.65,.5),brass:mat(0x9f7943,.7,.4),black:mat(0x111e26),train:mat(0x2b3636),velvet:mat(0x343b39),lamp:new THREE.MeshStandardMaterial({color:0xe9c380,emissive:0xe9ac4e,emissiveIntensity:1.4}),windowGlow:new THREE.MeshStandardMaterial({color:0xb7a073,emissive:0xd69e52,emissiveIntensity:.8}),book:mat(0x192b2b,.1),ink:mat(0x0e1c20,.1,.2),wax:mat(0x713e2f,.05,.6)});
 mats.studyProps=createStudyPropMaterials(renderer);
 makeCity();makeStudy();makeArm();makeTrain();makeHarbor();makeAbyss();makeResolve();makeArrival();makeStudy('ending');const home=await loadHomeAssets(new THREE.TextureLoader());for(const kind of ['homeOverview','doctorTour','ferryTour','shrineTour','studyTour'])makeHomeTour(sceneBase,home,kind);createPost();setupControls();resize();
 ready=true;$('#startButton').disabled=false;$('#startButton span').textContent='Play the full animatic';render(0);
 installShotExport({
  begin(spec){playing=false;exporting=true;renderer.setPixelRatio(1);renderer.setSize(spec.width,spec.height,false);rtA.setSize(spec.width,spec.height);rtB.setSize(spec.width,spec.height);const camera=scenes[shots[spec.index].scene].camera;camera.aspect=spec.width/spec.height;camera.updateProjectionMatrix();},
  frame(localTime,spec){const t=spec.start+localTime;for(const m of waterMats)m.uniforms.uTime.value=t;renderShot(spec.index,t,rtA);postMat.uniforms.tA.value=rtA.texture;postMat.uniforms.tB.value=rtA.texture;postMat.uniforms.blend.value=0;postMat.uniforms.time.value=t;postMat.uniforms.black.value=0;renderer.setRenderTarget(null);renderer.render(postScene,postCamera);return new Promise((resolve,reject)=>renderer.domElement.toBlob(blob=>blob?resolve(blob):reject(new Error('Frame encoding failed')),'image/png'));},
  end(){exporting=false;lastFrame=performance.now();resize();}
 });
 const params=new URLSearchParams(location.search);if(params.has('t'))setTime(Number(params.get('t')),{play:params.get('play')==='1'});else if(params.get('autoplay')==='1')begin();
 renderer.setAnimationLoop(()=>{if(exporting)return;const tick=performance.now(),dt=Math.min((tick-lastFrame)/1000,.15);lastFrame=tick;const wasPlaying=playing;if(playing&&!document.hidden){now=Math.min(DURATION,now+dt*rate);if(now>=DURATION)playing=false;}if(playing||wasPlaying||frameCount<3)render(now);});
 window.preview={get ready(){return ready;},shots,seek:t=>setTime(t,{play:false}),play:begin,pause(){playing=false;},get state(){return{time:now,playing,shot:shotLabel(shotIndex(now)),duration:DURATION,ready,frameCount,threeRevision:THREE.REVISION,renderFailure,drawCalls:renderer.info.render.calls,geometries:renderer.info.memory.geometries,textures:renderer.info.memory.textures};},capture(){return renderer.domElement.toDataURL('image/png');}};
 }catch(err){renderFailure=String(err?.stack||err);const e=$('#error');e.hidden=false;e.textContent=`Unable to load the scene\n${err.message}\nOpen this page through the local preview server.`;console.error(err);}
}
init();
