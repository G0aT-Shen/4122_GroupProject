"""Self-contained local review page: no network dependencies or fetch required."""
import json,shutil,hashlib,math
from pathlib import Path
from PIL import Image
from package_webbed_delivery import ROOT,SOURCE,OUT,DIRS

def main():
    clips={}
    atlas_dir=OUT/'sheets';atlas_dir.mkdir(exist_ok=True)
    for action,count,dirs in [('walk',16,DIRS),('attack',28,['s','e','n','w'])]:
        for d in dirs:
            name=action+'_'+d;files=[f'skin/{name}/{f:03d}.png' for f in range(count)];cols=4 if count==16 else 7;sheet=Image.new('RGBA',(cols*256,((count+cols-1)//cols)*256))
            for f,file in enumerate(files):sheet.paste(Image.open(OUT/file),(f%cols*256,f//cols*256))
            sheet.save(atlas_dir/(name+'.png'))
            clips[name]=dict(frames=count,files=files,sheet='sheets/'+name+'.png',columns=cols,fps=24 if action=='attack' else None,strideWorldUnits=.7 if action=='walk' else None,activeFrames=[13,17] if action=='attack' else None)
    projected={d:33.6*math.hypot(math.sin(math.radians(a)),math.sin(math.radians(12))*math.cos(math.radians(a))) for d,a in {'s':0,'sw':-45,'w':-90,'nw':-135,'n':180,'ne':135,'e':90,'se':45}.items()}
    manifest=dict(status='candidate for user visual review; not installed over current resources',blender='5.2.3 LTS',ppu=48,canvas=[256,256],pivotTopLeft=[128,208],unityNormalizedPivot=[.5,.1875],filter='Point',compression='None',mipmaps=False,alpha='binary',outline='native 1px black outside silhouette plus fine surface overlap ink',clips=clips,projectedStridePixelsByDirection=projected,integrationNote='0.7 units is the 3D ground-space gait distance. The low camera foreshortens S/N. Current Unity movement is 2D; direction-aware phase/speed must be evaluated before replacing live movement sprites.',referenceVideo='Existing E attack; W was its mirrored view, not independent motion capture',generativeModelCalls=False)
    manifest['geometryVersion']='v19'
    manifest['sourceBlendSHA256']=hashlib.sha256((OUT/'webbed_juvenile.blend').read_bytes()).hexdigest()
    (OUT/'manifest.json').write_text(json.dumps(manifest,indent=2)+'\n')
    movie=ROOT/'gdd/design/art/source/enemy_boss_pilots_2026_11_09/reviews/2026-11-13-user-e-attack/source.mp4'
    if movie.exists():shutil.copy2(movie,OUT/'reference-attack.mp4')
    html='''<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>蹼裔幼体 · 三渲二审阅</title>
<style>*{box-sizing:border-box}body{margin:0;background:#17232a;color:#d6e3e8;font:15px system-ui,"Microsoft YaHei",sans-serif}main{max-width:1200px;margin:32px auto;padding:0 24px}h1{font-size:26px;margin:4px 0 12px}p{color:#9db4c0;line-height:1.6}.badge{font-size:12px;color:#b5e7d0;background:#29443e;padding:5px 10px;border-radius:20px}nav{display:flex;flex-wrap:wrap;gap:12px;align-items:center;margin:20px 0}button,select,a.link{background:#30434e;color:#e2eff4;border:1px solid #526772;padding:9px 14px;border-radius:7px;font:inherit;cursor:pointer}button:hover,a.link:hover{background:#3a5a62}label{display:flex;gap:7px;align-items:center}.grid{display:grid;grid-template-columns:1fr 1fr;gap:18px}.card{background:#22323b;border:1px solid #3b4e59;border-radius:12px;padding:16px}.caption{color:#aac0cb;margin:0 0 8px}.sprite{display:block;width:100%;aspect-ratio:1;image-rendering:pixelated;background:radial-gradient(ellipse at 50% 80%,#344c54 0%,#26333e 60%)}input[type=range]{accent-color:#86c8b4;min-width:180px;flex:1}.timeline{display:flex;align-items:center;gap:15px;margin:16px 0}output{font-variant-numeric:tabular-nums;min-width:90px}canvas.context{width:100%;image-rendering:pixelated;background:#283740;border-radius:8px}.media{width:100%;image-rendering:pixelated;border-radius:6px}details{margin:20px 0}summary{cursor:pointer;padding:12px 0}a{color:#a0d9c6}.shots{display:flex;gap:14px;flex-wrap:wrap;margin:18px 0}.legend{font-size:13px;color:#b3c4cb}@media(max-width:700px){.grid{grid-template-columns:1fr}main{padding:0 14px}}</style>
<main><span class="badge">可修改候选 · 2026.11.15</span><h1>蹼裔幼体 · 模型与动作审阅</h1><p>先看造型，再看动作。可切换八向移动、四向攻击、转台和灰模；拖动进度条逐帧比较。</p>
<nav><label>内容 <select id="action"><option value="attack">四向攻击</option><option value="walk">八向移动</option><option value="idle">八向静态</option><option value="turntable">模型转台</option></select></label><label>朝向 <select id="direction"></select></label><label><input id="clay" type="checkbox">灰模</label><label><input id="skeleton" type="checkbox">骨架透视</label><label><input id="ground" type="checkbox" checked>步行地面</label><button id="play">暂停</button><button id="previous">← 上一帧</button><button id="next">下一帧 →</button><label>速度 <select id="fps"><option>6</option><option selected>12</option><option>24</option></select> 帧/秒</label></nav>
<div class="grid"><div class="card"><p class="caption">原八向参考</p><canvas class="sprite" id="reference" width="256" height="256"></canvas></div><div class="card"><p class="caption" id="newCaption">三渲二候选</p><canvas class="sprite" id="candidate" width="256" height="256"></canvas></div></div>
<div class="timeline"><input id="frame" type="range" min="0" max="27" value="0"><output id="frameLabel">0 / 27</output></div><p class="legend">空格：播放／暂停；左右箭头：逐帧。灰模使用同一个模型和同一套骨骼动作。转台固定一套姿势，八向静态含参考姿势校准。</p>
<div class="card"><p class="caption">主角与小怪 · 相同像素密度（PPU 48）</p><canvas class="context" id="context" width="960" height="300"></canvas><p class="legend">左：当前主角　中：原小怪　右：当前选中的候选帧。这里按原生像素绘制；窗口缩小时仅整体缩放预览。</p></div>
<div class="shots"><a class="link" href="previews/eight-view-textured.png">八向原图／成品对照</a><a class="link" href="previews/eight-view-clay.png">八向灰模对照</a><a class="link" href="previews/attack-four-directions.gif">四向攻击 GIF</a><a class="link" href="previews/walk-eight-directions.gif">八向移动 GIF</a><a class="link" href="webbed_juvenile.blend">带贴图模型</a><a class="link" href="README.md">制作说明</a></div>
<details><summary>原有右向攻击参考视频</summary><video src="reference-attack.mp4" controls loop preload="metadata" style="width:min(100%,512px)"></video><p>动作以原右向视频为参考，肩带动整臂划弧、肘部屈伸、手掌转面；新候选未添加遮挡手臂的刀光。</p></details>
<details><summary>本轮检查与仍需判断的部分</summary><p>已经导出全部帧、检查网格与骨链，并提供完整逐帧表。原生大小、色调、纹理与主角的协调程度仍需你看产出判断；候选没有覆盖当前游戏资源。详细检查范围与剩余问题见制作说明。</p></details>
</main><script>
const bones=__BONES__;
const directions={s:'下 / S',sw:'左下 / SW',w:'左 / W',nw:'左上 / NW',n:'上 / N',ne:'右上 / NE',e:'右 / E',se:'右下 / SE'};
const $=id=>document.getElementById(id), cache=new Map();let frame=0,playing=true,last=0,cycles=0;
function load(src){if(!cache.has(src)){let im=new Image();im.onload=draw;im.src=src;cache.set(src,im)}return cache.get(src)}
function length(){return {attack:28,walk:16,idle:1,turntable:48}[$('action').value]}
function file(){let a=$('action').value,d=$('direction').value,s=$('clay').checked?'clay':'skin';return a==='idle'?`${s}/idle_${d}.png`:a==='turntable'?`${s}/turntable/${String(frame).padStart(3,'0')}.png`:`${s}/${a}_${d}/${String(frame).padStart(3,'0')}.png`}
function image(c,src,x=0,y=0){let im=load(src);if(im.complete&&im.naturalWidth)c.drawImage(im,x,y)}
function ground(c,d){if($('action').value!=='walk'||!$('ground').checked)return;let yaw=({s:0,sw:-45,w:-90,nw:-135,n:180,ne:135,e:90,se:45}[d])*Math.PI/180,dist=(cycles+frame/16)*33.6,dx=(Math.sin(yaw)*dist)%32,dy=(-Math.cos(yaw)*dist)%32,sy=Math.sin(Math.PI/15);c.strokeStyle='#3c5058';c.lineWidth=.5;for(let x=-160;x<416;x+=32){c.beginPath();c.moveTo(128+x-dx,0);c.lineTo(128+x-dx,256);c.stroke()}for(let y=-700;y<900;y+=32){let py=208-sy*(y-dy)-6*Math.cos(Math.PI/15);c.beginPath();c.moveTo(0,py);c.lineTo(256,py);c.stroke()}}
function overlay(c,d){if(!$('skeleton').checked)return;let row=bones[$('action').value+'_'+d]?.[frame];if(!row)return;c.lineWidth=.7;for(let [name,p] of Object.entries(row)){if(name==='root')continue;c.strokeStyle=c.fillStyle=name.endsWith('.R')?'#efb65e':name.endsWith('.L')?'#5bc4e5':'#e6e8ed';c.beginPath();c.moveTo(p[0],p[1]);c.lineTo(p[2],p[3]);c.stroke();c.beginPath();c.arc(p[0],p[1],1,0,Math.PI*2);c.fill()}}
function draw(){let d=$('direction').value,a=$('action').value;let src=file();for(let name of ['reference','candidate']){let c=$(name).getContext('2d');c.imageSmoothingEnabled=false;c.clearRect(0,0,256,256);if(name==='candidate')ground(c,d);image(c,name==='reference'?`reference_${d}.png`:src);if(name==='candidate')overlay(c,d)}let c=$('context').getContext('2d');c.imageSmoothingEnabled=false;c.clearRect(0,0,960,300);c.strokeStyle='#50636e';c.beginPath();c.moveTo(0,250);c.lineTo(960,250);c.stroke();image(c,'current-player.png',32,118);image(c,'original-enemy.png',352,42);image(c,src,672,42);$('frame').max=length()-1;$('frame').value=frame;$('frameLabel').textContent=`${frame} / ${length()-1}`;$('newCaption').textContent=($('clay').checked?'灰模':'三渲二候选')+' · '+directions[d]+' · '+({attack:'攻击',walk:'移动',idle:'静态',turntable:'转台'}[a]);}
function updateDirections(){let old=$('direction').value,items=$('action').value==='attack'?['s','e','n','w']:Object.keys(directions);$('direction').replaceChildren(...items.map(d=>{let o=document.createElement('option');o.value=d;o.textContent=directions[d];return o}));if(items.includes(old))$('direction').value=old;$('direction').disabled=$('action').value==='turntable';frame=0;last=0;draw()}
function step(n){playing=false;$('play').textContent='播放';frame=(frame+n+length())%length();draw()}
$('action').onchange=updateDirections;$('direction').onchange=()=>{frame=0;cycles=0;draw()};$('clay').onchange=draw;$('skeleton').onchange=draw;$('ground').onchange=draw;$('previous').onclick=()=>step(-1);$('next').onclick=()=>step(1);$('frame').oninput=()=>{playing=false;$('play').textContent='播放';frame=+$('frame').value;draw()};$('play').onclick=()=>{playing=!playing;$('play').textContent=playing?'暂停':'播放'};
document.addEventListener('keydown',e=>{if(['SELECT','INPUT'].includes(document.activeElement.tagName))return;if(e.code==='Space'){e.preventDefault();$('play').click()}if(e.code==='ArrowRight'){e.preventDefault();step(1)}if(e.code==='ArrowLeft'){e.preventDefault();step(-1)}});
function tick(t){if(playing&&t-last>=1000/(+$('fps').value)){frame=(frame+1)%length();if(!frame)cycles++;last=t;draw()}requestAnimationFrame(tick)}updateDirections();requestAnimationFrame(tick);
</script></html>'''
    bones=json.loads((ROOT/'Temp/WebbedBlender/delivery-audit/projected-bones.json').read_text())
    html=html.replace('__BONES__',json.dumps(bones,separators=(',',':')))
    (OUT/'review.html').write_text(html,encoding='utf-8')
    print('Review page and 12 sprite sheets built.')
if __name__=='__main__':main()
