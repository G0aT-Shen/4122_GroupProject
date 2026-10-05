// Native LibreSprite paint-bucket cleanup. Only stone-face islands inside the arena are changed.
// Keeps mortar lines and hard edges; no blur, filtering, antialias or alpha modification.
var path = "E:/4122Game/4122_GroupProject/Assets/_Project/Art/Environment/CombatTilemap48/ground.png";
var document = app.open(path);
var sprite = document.sprite;
var img = sprite.layer(0).cel(0).image;
var bytes = img.getImageData();
var width = 1920, height = 1344;
var visited = new Uint8Array(width*height);
var tones = {"46,59,78":true,"74,96,112":true,"57,78,88":true,"98,113,123":true};
var fills=0, changed=0;
function eligible(index) {
    var x=index%width, y=Math.floor(index/width);
    if (Math.abs(x-960)/768+Math.abs(y-672)/384 > .96) return false;
    if (Math.pow((x-960)/310,2)+Math.pow((y-650)/140,2) < 1.05) return false;
    var p=index*4;
    return bytes[p+3]===255 && tones[bytes[p]+","+bytes[p+1]+","+bytes[p+2]]===true;
}
for (var y=290;y<1055;y++) for (var x=193;x<1727;x++) {
    var start=y*width+x;
    if (visited[start] || !eligible(start)) continue;
    var stack=[start], island=[], counts={}; visited[start]=1;
    while(stack.length) {
        var current=stack.pop(),p=current*4;
        island.push(current);
        var key=bytes[p]+","+bytes[p+1]+","+bytes[p+2]; counts[key]=(counts[key]||0)+1;
        var neighbors=[current-width,current+width,current-1,current+1];
        for(var n=0;n<4;n++) {var next=neighbors[n];if(next>=0 && next<width*height && !visited[next] && eligible(next)){visited[next]=1;stack.push(next);}}
    }
    // Slab-face-sized islands only. Tiny bevels remain; overly broad regions are left untouched.
    if(island.length<64 || island.length>14000) continue;
    var selected=null, best=0;
    for(var color in counts) if(counts[color]>best){selected=color;best=counts[color];}
    var rgb=selected.split(",");
    for(var i=0;i<island.length;i++) {
        var q=island[i]*4;
        if(bytes[q]!=rgb[0] || bytes[q+1]!=rgb[1] || bytes[q+2]!=rgb[2]) changed++;
        bytes[q]=Number(rgb[0]);bytes[q+1]=Number(rgb[1]);bytes[q+2]=Number(rgb[2]);
    }
    fills++;
}
img.putImageData(bytes);sprite.saveAs(path,false);
console.log(JSON.stringify({stoneFaceIslands:fills,recoloredPixels:changed,alphaUnchanged:true,method:"LibreSprite native flood-fill of bounded slab-face color islands; mortar, pool and alpha preserved"}));
