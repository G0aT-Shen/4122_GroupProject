import * as THREE from 'three';

export function random(seed=73){let n=seed;return()=>{n=(n*1664525+1013904223)>>>0;return n/4294967296;};}
export function canvasTexture(w,h,draw){const c=document.createElement('canvas');c.width=w;c.height=h;draw(c.getContext('2d'),w,h);const t=new THREE.CanvasTexture(c);t.colorSpace=THREE.SRGBColorSpace;t.anisotropy=4;return t;}
const serif='PenHand, cursive';
function paperBase(c,w,h,seed=5){const r=random(seed);c.fillStyle='#c4b590';c.fillRect(0,0,w,h);for(let i=0;i<42000;i++){const v=80+r()*110;c.fillStyle=`rgba(${v},${v*.88},${v*.63},${r()*.11})`;c.fillRect(r()*w,r()*h,1+r()*3,1+r()*4);}const g=c.createRadialGradient(w*.5,h*.45,40,w*.5,h*.5,w*.72);g.addColorStop(0,'#e5d7b111');g.addColorStop(.65,'#96775211');g.addColorStop(1,'#33221980');c.fillStyle=g;c.fillRect(0,0,w,h);c.strokeStyle='#66513922';c.lineWidth=2;c.beginPath();c.moveTo(w*.5,0);c.lineTo(w*.496,h);c.stroke();c.strokeStyle='#efe2c633';c.beginPath();c.moveTo(w*.502,0);c.lineTo(w*.499,h);c.stroke();}
function text(c,s,x,y,size=32,color='#3b382c',font=serif){c.font=`${size}px ${font}`;c.fillStyle=color;c.fillText(s,x,y);}
function ruled(c,w,h){c.strokeStyle='#62554225';c.lineWidth=1;for(let y=230;y<h-100;y+=60){c.beginPath();c.moveTo(100,y);c.lineTo(w-100,y);c.stroke();}}
function seal(c,x,y,r,label='W'){c.save();c.translate(x,y);c.rotate(-.15);c.strokeStyle='#803b32b0';c.lineWidth=4;c.beginPath();c.arc(0,0,r,0,Math.PI*2);c.stroke();c.lineWidth=1.4;c.beginPath();c.arc(0,0,r-8,0,Math.PI*2);c.stroke();c.textAlign='center';text(c,label,0,r*.3,r*.85,'#803b32bb','Georgia');c.restore();}
function strokes(c,lines,x,y,w){const r=random(43);c.strokeStyle='#55432d44';c.lineWidth=1.5;for(let l=0;l<lines;l++){c.beginPath();c.moveTo(x,y+l*26);for(let p=0;p<35;p++)c.lineTo(x+(p/35)*w,y+l*26+(r()-.5)*9);c.stroke();}}
export function documentTexture(kind){return canvasTexture(1024,1400,(c,w,h)=>{
  paperBase(c,w,h,kind.length*41);c.textBaseline='alphabetic';
  if(kind==='certificate'){
    c.strokeStyle='#564d36';c.lineWidth=3;c.strokeRect(55,55,w-110,h-110);c.lineWidth=1;c.strokeRect(67,67,w-134,h-134);
    c.textAlign='center';text(c,'Investigator’s Register',w/2,160,48);text(c,'Certificate of Apprenticeship',w/2,255,58);c.textAlign='left';
    text(c,'Trainee',115,380,36);text(c,'Nathaniel Elias Ward',115,460,64);text(c,'Occupation: Investigator',115,512,32,'#69604a');
    c.fillStyle='#6d5c3c';c.fillRect(115,550,790,2);text(c,'Instructor',115,645,36);text(c,'Elias Ward',115,730,70);text(c,'Field documentation',115,788,34,'#69604a');
    text(c,'Evidence, testimony and deductions',115,918,44);text(c,'must be recorded separately.',115,985,44);seal(c,400,590,190);strokes(c,3,120,1150,410);
  }else if(kind==='letter'){
    ruled(c,w,h);text(c,'Private Correspondence',110,115,32,'#73634b');text(c,'Nate, my son,',110,250,64);
    const lines=['I enclose your old investigator’s papers.','My name is still listed as your instructor.','','I am going to Mist Harbor to find','the missing sailors. Their names were','removed from the ledger. No one will talk.','','Check the original records first.','Verify even what I tell you.'];
    lines.forEach((s,i)=>text(c,s,110,355+i*76,40));text(c,'Elias Ward',555,1215,64);text(c,'E. Ward',670,1290,42,'#49402e');
  }else if(kind==='sketch'){
    text(c,'Mist Harbor',95,120,44,'#5b513d');text(c,'The Chapel · North Bell Tower',95,190,52);c.save();c.translate(120,260);c.strokeStyle='#4c4638';c.lineWidth=3;
    // Hand-drawn elevation: the same slim tower and pointed roof used in the harbor.
    const path=(points)=>{c.beginPath();points.forEach(([x,y],i)=>i?c.lineTo(x,y):c.moveTo(x,y));c.stroke();};
    path([[60,700],[60,425],[320,280],[580,425],[580,700],[60,700]]);path([[40,425],[320,250],[610,425]]);
    path([[495,700],[495,165],[640,165],[640,700]]);path([[480,165],[568,20],[654,165],[480,165]]);path([[568,20],[568,-10]]);
    c.strokeRect(515,210,105,135);c.beginPath();c.arc(568,420,40,0,Math.PI*2);c.stroke();path([[568,392],[568,420],[590,430]]);
    for(let x=130;x<460;x+=105){path([[x,635],[x,490],[x+30,455],[x+60,490],[x+60,635],[x,635]]);path([[x+30,470],[x+30,625]]);}
    path([[270,700],[270,600],[320,545],[370,600],[370,700]]);path([[20,730],[675,730]]);path([[180,785],[450,785]]);
    for(let i=0;i<24;i++){const x=72+(i%8)*65,y=446+Math.floor(i/8)*70;path([[x,y],[x+50,y-10]]);}
    c.setLineDash([8,6]);path([[645,400],[740,330],[780,330]]);c.setLineDash([]);text(c,'Bell tower',650,303,35);c.restore();
    text(c,'Keep hearsay separate from what you see.',100,1175,42);text(c,'Do not fill in what you have not seen.',100,1240,42);c.fillStyle='#6b604833';c.fillRect(98,1300,820,2);
  }else if(kind==='notes'){
    text(c,'Investigation Journal',100,120,38,'#5a5039');text(c,'Field Notes',100,220,72);ruled(c,w,h);text(c,'Location: the outer reef',110,370,54);text(c,'Bells',110,560,80);c.beginPath();c.strokeStyle='#4d4335';c.lineWidth=2;c.moveTo(110,610);c.lineTo(820,610);c.stroke();text(c,'Source:',110,715,50);text(c,'Seen',110,960,46);text(c,'Heard',500,960,46);c.strokeStyle='#73624b55';c.beginPath();c.moveTo(465,900);c.lineTo(465,1250);c.stroke();
  }else{
    c.fillStyle='#202c2d';c.fillRect(50,50,w-100,h-100);c.strokeStyle='#a98f57';c.lineWidth=3;c.strokeRect(78,78,w-156,h-156);c.textAlign='center';text(c,'N. E. Ward',w/2,540,82,'#a38d5c');text(c,'Field Journal',w/2,680,76,'#a38d5c');text(c,'Private records',w/2,780,42,'#a38d5c');
  }
});}

export function woodTexture(){const t=canvasTexture(1024,1024,(c,w,h)=>{const r=random(24);c.fillStyle='#30271f';c.fillRect(0,0,w,h);for(let y=0;y<h;y+=2){c.strokeStyle=`rgba(${50+r()*65},${31+r()*40},${15+r()*25},.45)`;c.beginPath();c.moveTo(0,y);for(let x=0;x<w;x+=40)c.lineTo(x,y+Math.sin(x*.01+y*.1)*3);c.stroke();}for(let y=0;y<h;y+=256){c.fillStyle='#090d0c90';c.fillRect(0,y,w,5);}for(let i=0;i<70;i++){c.strokeStyle='#a88a5120';c.beginPath();const x=r()*w,y=r()*h;c.moveTo(x,y);c.lineTo(x+r()*300,y+r()*2);c.stroke();}});t.wrapS=t.wrapT=THREE.RepeatWrapping;return t;}
export function facadeTexture(seed=10){return canvasTexture(512,768,(c,w,h)=>{const r=random(seed);c.fillStyle=['#343738','#3b3632','#414441','#333d40'][seed%4];c.fillRect(0,0,w,h);for(let y=0;y<h;y+=18){c.strokeStyle='#b1a48b13';c.beginPath();c.moveTo(0,y);c.lineTo(w,y);c.stroke();for(let x=(y%36?0:-30);x<w;x+=62){c.fillStyle='#c7b8a011';c.fillRect(x,y,1,18);}}for(let y=100;y<h-40;y+=180)for(let x=62;x<w-45;x+=128){c.fillStyle='#9b948049';c.fillRect(x-8,y-12,83,139);c.fillStyle='#0c171d';c.fillRect(x,y,66,119);if(r()>.50){const g=c.createLinearGradient(x,y,x+66,y+120);g.addColorStop(0,'#d5b36f');g.addColorStop(1,'#735237');c.fillStyle=g;c.fillRect(x+6,y+6,54,109);c.fillStyle='#26262170';c.fillRect(x+6,y+6,13,109);}c.fillStyle='#211f1c';c.fillRect(x+30,y,5,120);c.fillRect(x,y+52,66,5);c.fillStyle='#a29c8744';c.fillRect(x-12,y+120,92,10);}c.fillStyle='#a2a29244';c.fillRect(0,26,w,13);c.fillRect(0,49,w,5);});}
export function cobbleTexture(){const t=canvasTexture(1024,1024,(c,w,h)=>{const r=random(8);c.fillStyle='#141e22';c.fillRect(0,0,w,h);for(let y=0;y<h;y+=65)for(let x=(y%130?0:-50);x<w;x+=100){const v=33+r()*28;c.fillStyle=`rgb(${v},${v+8},${v+10})`;c.beginPath();c.roundRect(x+4,y+4,91,55,8);c.fill();c.fillStyle='#b6b6a012';c.fillRect(x+15,y+7,65,2);}});t.wrapS=t.wrapT=THREE.RepeatWrapping;t.repeat.set(6,12);return t;}
export function glowTexture(){return canvasTexture(128,128,(c,w,h)=>{const g=c.createRadialGradient(64,64,0,64,64,64);g.addColorStop(0,'rgba(255,230,170,1)');g.addColorStop(.08,'rgba(255,206,120,.8)');g.addColorStop(.25,'rgba(245,172,70,.22)');g.addColorStop(1,'rgba(235,154,60,0)');c.fillStyle=g;c.fillRect(0,0,w,h);});}
export function fogTexture(){return canvasTexture(256,128,(c,w,h)=>{const r=random(18);for(let i=0;i<40;i++){const x=r()*w,y=r()*h,rad=20+r()*55;const g=c.createRadialGradient(x,y,0,x,y,rad);g.addColorStop(0,'rgba(164,188,186,.06)');g.addColorStop(1,'rgba(164,188,186,0)');c.fillStyle=g;c.fillRect(0,0,w,h);}});}
export function wallTexture(){const t=canvasTexture(512,512,(c,w,h)=>{const r=random(36);c.fillStyle='#263131';c.fillRect(0,0,w,h);for(let y=0;y<h;y+=70){c.fillStyle='#111b1c';c.fillRect(0,y,w,5);for(let x=(y%140?0:-60);x<w;x+=140){c.fillStyle='#72807822';c.fillRect(x+3,y+5,134,63);c.fillStyle='#131c1d';c.fillRect(x,y,4,70);}}for(let i=0;i<15000;i++){c.fillStyle=`rgba(0,0,0,${r()*.1})`;c.fillRect(r()*w,r()*h,2,4);}});t.wrapS=t.wrapT=THREE.RepeatWrapping;return t;}

export const waterVertex=`varying vec3 vWorld;varying vec3 vNormal;uniform float uTime;void main(){vec3 p=position;p.z+=sin(p.x*.38+uTime*.6)*.09+sin(p.y*.31+uTime*.35)*.065;vec4 wp=modelMatrix*vec4(p,1.);vWorld=wp.xyz;vNormal=normal;gl_Position=projectionMatrix*viewMatrix*wp;}`;
export const waterFragment=`
uniform float uTime;uniform float uAlpha;uniform vec3 uColor;varying vec3 vWorld;
float hash(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
float noise(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y);}
void main(){
 vec2 p=vWorld.xz;float n=noise(p*.17+vec2(uTime*.02,-uTime*.045));
 float wave=sin(p.y*2.5+p.x*.12+n*8.+uTime*.65)*.5+.5;
 float broken=noise(vec2(p.x*1.3,p.y*.4)+vec2(uTime*.05,0));
 float foam=pow(wave,24.)*smoothstep(.43,.82,broken);
 float fine=pow(sin(p.y*9.+noise(p*.65)*5.+uTime)*.5+.5,22.)*noise(p*.3);
 float reflected=exp(-pow((p.x+9.+n*2.)/(1.2+abs(p.y+18.)*.025),2.))*foam;
 vec3 col=uColor*(.8+n*.5)+vec3(.026,.040,.045)*foam+vec3(.006,.01,.011)*fine+vec3(.22,.12,.035)*reflected;
 float fresnel=pow(1.-abs(normalize(cameraPosition-vWorld).y),3.);
 col=mix(col,vec3(.044,.072,.085),fresnel*.6);
 gl_FragColor=vec4(col,uAlpha);
}`;
