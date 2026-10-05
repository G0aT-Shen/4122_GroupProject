// LibreSprite native script: recover the original RGB with a geometric alpha mask.
// The reference includes matching black silhouettes exactly 512 pixels below the views.
// Unlike a color flood, this preserves dark cloth connected to the background colors.
var sourcePath='E:/4122Game/4122_GroupProject/gdd/design/art/concepts/pixel_art_character_sprite_she_2026-09-26T12-28-54.png';
var outputRoot='E:/4122Game/4122_GroupProject/gdd/design/art/source/chr_hushed_ca01/alpha_repair_2026-10-05/';
var doc=app.open(sourcePath);
var image=doc.sprite.layer(0).cel(0).image;
if(image.width!==1024 || image.height!==1024)throw new Error('Reference geometry changed; review silhouette registration.');
var original=image.getImageData();
var result=new Uint8Array(original.length);
var views=[{id:'f',left:32,right:320,dx:0},{id:'b',left:363,right:675,dx:0},{id:'s',left:704,right:995,dx:1}];
var metrics=[];
for(var v=0;v<views.length;v++){
 var view=views[v],count=0;
 for(var y=30;y<488;y++)for(var x=view.left;x<view.right;x++){
  var p=(y*1024+x)*4;
  var q=((y+512)*1024+x-view.dx)*4;
  var silhouette=original[q]<20 && original[q+1]<20 && original[q+2]<20;
  // The drawing and silhouette differ slightly at some outer pixels, notably side boots.
  // Preserve certain actual drawing pixels without making dark cloth into background.
  var maximum=Math.max(original[p],original[p+1],original[p+2]);
  var certain=maximum<26 || maximum>95;
  if(silhouette || certain){
   result[p]=original[p];result[p+1]=original[p+1];result[p+2]=original[p+2];result[p+3]=255;count++;
  }
 }
 metrics.push({direction:view.id,opaqueNativePixels:count,silhouetteShift:[view.dx,512]});
}
// A source RGB PNG becomes a background layer in LibreSprite and flattens alpha on save.
// Write into an RGBA canvas so the saved native source really retains transparency.
var target=app.open(outputRoot+'rgba_canvas.png');
target.sprite.layer(0).cel(0).image.putImageData(result);
target.sprite.saveAs(outputRoot+'reference_cutouts.ase',false);
target.sprite.saveAs(outputRoot+'reference_cutouts.png',false);
console.log(JSON.stringify({method:'registered original silhouette plus certain drawing pixels',rgb:'original reference pixels unchanged',alpha:'0 or 255',views:metrics}));
