// An explicit local export action, available only in the production export view.
export function installShotExport(capture){
 const id=new URLSearchParams(location.search).get('export');
 const specs={
  '01':{id:'01',index:0,start:0,duration:6,width:1920,height:1080,fps:30,frameCount:180},
  '02':{id:'02',index:1,start:6,duration:8,width:1280,height:720,fps:30,frameCount:240},
  '03':{id:'03',index:2,start:14,duration:6,width:1280,height:720,fps:30,frameCount:180},
  '04':{id:'04',index:3,start:20,duration:8,width:1280,height:720,fps:30,frameCount:240},
  '05':{id:'05',index:4,start:28,duration:8,width:1280,height:720,fps:30,frameCount:240},
  '07':{id:'07',index:6,start:44,duration:7,width:1280,height:720,fps:30,frameCount:210},
  '08':{id:'08',index:7,start:51,duration:8,width:1280,height:720,fps:30,frameCount:240},
  '09':{id:'09',index:8,start:59,duration:9,width:1280,height:720,fps:30,frameCount:270},
  '10':{id:'10',index:9,start:68,duration:8,width:1280,height:720,fps:30,frameCount:240},
  '11':{id:'11',index:10,start:76,duration:10,width:1280,height:720,fps:30,frameCount:300},
  '11A':{id:'11A',index:11,start:86,duration:6,width:1280,height:720,fps:30,frameCount:180},
  '11B':{id:'11B',index:12,start:92,duration:6,width:1280,height:720,fps:30,frameCount:180},
  '11C':{id:'11C',index:13,start:98,duration:6,width:1280,height:720,fps:30,frameCount:180},
  '11D':{id:'11D',index:14,start:104,duration:6,width:1280,height:720,fps:30,frameCount:180},
  '12':{id:'12',index:16,start:116,duration:10,width:1280,height:720,fps:30,frameCount:300}
 };
 const spec=specs[id];if(!spec)return;
 const endpoint=`/__export/shot-${id}`;
 const panel=document.createElement('section');panel.className='shot-export';
 panel.innerHTML=`<h2>Shot ${id} · Blockout Export</h2><p>${spec.width} × ${spec.height} · ${spec.fps} fps · ${spec.duration} seconds · Clean picture · Silent</p><button type="button">Export Shot ${id} Frames</button><p role="status">Ready. Open with the local export server to save the frames.</p>`;
 document.querySelector('.transport').before(panel);
 const button=panel.querySelector('button'),status=panel.querySelector('[role=status]');
 button.addEventListener('click',async()=>{
  const controls=Array.from(document.querySelectorAll('button,input,select')).map(el=>[el,el.disabled]);
  controls.forEach(([el])=>el.disabled=true);
  try{
   const check=await fetch(`${endpoint}/status`);
   if(!check.ok)throw new Error('Use export-server.cjs for this action.');
   const receiver=await check.json();
   if(receiver.width!==spec.width||receiver.height!==spec.height||receiver.frames!==spec.frameCount)throw new Error('Export receiver settings differ from the selected shot.');
   capture.begin(spec);
   for(let i=0;i<spec.frameCount;i++){
    const blob=await capture.frame(i/spec.fps,spec);
    const saved=await fetch(`${endpoint}/frame/${String(i).padStart(5,'0')}`,{method:'POST',headers:{'Content-Type':'image/png'},body:blob});
    if(!saved.ok)throw new Error(`Unable to save frame ${i}: ${await saved.text()}`);
    status.textContent=`Saved ${i+1} / ${spec.frameCount} frames`;
   }
   const done=await fetch(`${endpoint}/complete`,{method:'POST'});
   if(!done.ok)throw new Error(await done.text());
   status.textContent=`Export complete: ${spec.frameCount} / ${spec.frameCount} frames saved. Ready for MP4 encoding.`;
  }catch(err){status.textContent=`Export failed: ${err.message}`;console.error(err);}
  finally{capture.end();controls.forEach(([el,disabled])=>el.disabled=disabled);}
 });
}
