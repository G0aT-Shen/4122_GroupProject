// Explicit local frame receiver for individual shot handoffs.
const http=require('node:http'),fs=require('node:fs'),path=require('node:path');
const root=__dirname;
const specs={
 '01':{width:1920,height:1080,fps:30,frames:180,duration:6,start:0,scene:'city'},
 '02':{width:1280,height:720,fps:30,frames:240,duration:8,start:6,scene:'study'},
 '03':{width:1280,height:720,fps:30,frames:180,duration:6,start:14,scene:'study'},
 '04':{width:1280,height:720,fps:30,frames:240,duration:8,start:20,scene:'study'},
 '05':{width:1280,height:720,fps:30,frames:240,duration:8,start:28,scene:'study'},
 '07':{width:1280,height:720,fps:30,frames:210,duration:7,start:44,scene:'train'},
 '08':{width:1280,height:720,fps:30,frames:240,duration:8,start:51,scene:'harbor'},
 '09':{width:1280,height:720,fps:30,frames:270,duration:9,start:59,scene:'abyss'},
 '10':{width:1280,height:720,fps:30,frames:240,duration:8,start:68,scene:'resolve'},
 '11':{width:1280,height:720,fps:30,frames:300,duration:10,start:76,scene:'arrival'},
 '11A':{width:1280,height:720,fps:30,frames:180,duration:6,start:86,scene:'homeOverview'},
 '11B':{width:1280,height:720,fps:30,frames:180,duration:6,start:92,scene:'doctorTour'},
 '11C':{width:1280,height:720,fps:30,frames:180,duration:6,start:98,scene:'ferryTour'},
 '11D':{width:1280,height:720,fps:30,frames:180,duration:6,start:104,scene:'shrineTour'},
 '12':{width:1280,height:720,fps:30,frames:300,duration:10,start:116,scene:'ending'}
};
const port=Number(process.env.OPENING_EXPORT_PORT||4179);
const types={'.html':'text/html; charset=utf-8','.js':'text/javascript; charset=utf-8','.css':'text/css; charset=utf-8','.json':'application/json; charset=utf-8','.txt':'text/plain; charset=utf-8','.md':'text/plain; charset=utf-8','.png':'image/png','.jpg':'image/jpeg','.ttf':'font/ttf','.mp4':'video/mp4'};
function json(res,status,data){res.writeHead(status,{'Content-Type':'application/json'});res.end(JSON.stringify(data));}
http.createServer(async(req,res)=>{
 try{
  const url=new URL(req.url,`http://127.0.0.1:${port}`),name=decodeURIComponent(url.pathname);
  if(name.startsWith('/__export/')){
   const route=/^\/__export\/shot-(01|02|03|04|05|07|08|09|10|11|11[A-D]|12)\/(status|complete|frame\/(\d{5}))$/.exec(name);
   if(!route){json(res,404,{error:'Unknown export action'});return;}
   const id=route[1],spec=specs[id],frameRoot=path.join(root,'.render-frames',`shot-${id}`);
   if(route[2]==='status'&&req.method==='GET'){json(res,200,{ready:true,width:spec.width,height:spec.height,fps:spec.fps,frames:spec.frames});return;}
   if(req.method!=='POST'||req.headers.origin!==`http://127.0.0.1:${port}`){json(res,403,{error:'Local export origin required'});return;}
   if(route[3]!==undefined&&Number(route[3])<spec.frames){
    const parts=[];let bytes=0;
    for await(const part of req){bytes+=part.length;if(bytes>12*1024*1024){json(res,413,{error:'Frame is too large'});return;}parts.push(part);}
    const png=Buffer.concat(parts);
    if(png.length<24||png.subarray(0,8).toString('hex')!=='89504e470d0a1a0a'||png.readUInt32BE(16)!==spec.width||png.readUInt32BE(20)!==spec.height){json(res,400,{error:`Expected a ${spec.width} x ${spec.height} PNG`});return;}
    await fs.promises.mkdir(frameRoot,{recursive:true});
    await fs.promises.writeFile(path.join(frameRoot,`frame-${route[3]}.png`),png);json(res,200,{saved:Number(route[3])});return;
   }
   if(route[2]==='complete'){
    for(let i=0;i<spec.frames;i++)await fs.promises.access(path.join(frameRoot,`frame-${String(i).padStart(5,'0')}.png`));
    const capture={shot:id,scene:spec.scene,width:spec.width,height:spec.height,fps:spec.fps,frameCount:spec.frames,durationSeconds:spec.duration,timelineStart:spec.start,firstSample:spec.start,lastSample:spec.start+(spec.frames-1)/spec.fps,audio:false,overlays:false,transitionToNextShot:false};
    await fs.promises.writeFile(path.join(frameRoot,'capture.json'),JSON.stringify(capture,null,2)+'\n');json(res,200,capture);return;
   }
   json(res,404,{error:'Unknown export action'});return;
  }
  if(!['GET','HEAD'].includes(req.method)){res.writeHead(405).end();return;}
  const file=path.resolve(root,'.'+name+(name.endsWith('/')?'index.html':''));
  if(!file.startsWith(root+path.sep)){res.writeHead(403).end();return;}
  const stat=await fs.promises.stat(file);if(!stat.isFile()){res.writeHead(404).end();return;}
  const headers={'Content-Type':types[path.extname(file)]||'application/octet-stream','Cache-Control':'no-cache','Accept-Ranges':'bytes','X-Content-Type-Options':'nosniff'};
  const range=/^bytes=(\d+)-(\d*)$/.exec(req.headers.range||'');
  if(range){const start=Number(range[1]),end=range[2]?Math.min(Number(range[2]),stat.size-1):stat.size-1;if(start>end){res.writeHead(416,{'Content-Range':`bytes */${stat.size}`}).end();return;}res.writeHead(206,{...headers,'Content-Length':end-start+1,'Content-Range':`bytes ${start}-${end}/${stat.size}`});if(req.method==='HEAD')res.end();else fs.createReadStream(file,{start,end}).pipe(res);}
  else{res.writeHead(200,{...headers,'Content-Length':stat.size});if(req.method==='HEAD')res.end();else fs.createReadStream(file).pipe(res);}
 }catch(err){if(!res.headersSent)res.writeHead(err.code==='ENOENT'?404:500);res.end('Local export request failed');}
}).listen(port,'127.0.0.1',()=>console.log(`Shot export: http://127.0.0.1:${port}/ — shots ${Object.keys(specs).join(', ')}`));
