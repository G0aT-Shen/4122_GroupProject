// LibreSprite native cleanup of the generated RGBA sheet. Preserve material RGB.
// The generator left almost-transparent studio glow; threshold it before pixel resampling.
var root='E:/4122Game/4122_GroupProject/gdd/design/art/source/weapon_tidehook/';
var doc=app.open(root+'generated/weapon_sheet.png');
var image=doc.sprite.layer(0).cel(0).image;
var bytes=image.getImageData(),count=0;
for(var p=0;p<bytes.length;p+=4){
 if(bytes[p+3]>=180){bytes[p+3]=255;count++;}
 else{bytes[p]=bytes[p+1]=bytes[p+2]=bytes[p+3]=0;}
}
image.putImageData(bytes);
doc.sprite.saveAs(root+'weapon_sheet.ase',false);
doc.sprite.saveAs(root+'weapon_sheet.png',false);
console.log('opaqueWeaponPixels='+count);
