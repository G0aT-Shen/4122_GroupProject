using System.Linq;
using Whisper.Narrative;
var frames=UnityEngine.Resources.LoadAll<UnityEngine.Sprite>("Home/DoctorAssembly");
var specs=frames.Select(s=> {
    var t=(UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(UnityEditor.AssetDatabase.GetAssetPath(s));
    return new{name=s.name,width=s.rect.width,height=s.rect.height,ppu=s.pixelsPerUnit,pivot=new[]{s.pivot.x,s.pivot.y},filter=t.filterMode.ToString(),mip=t.mipmapEnabled,compression=t.textureCompression.ToString(),wrap=t.wrapMode.ToString()};
}).ToArray();
System.IO.File.WriteAllText("E:/4122Game/4122_GroupProject/docs/evidence/current/local-map-sequences-2026-11-09/doctor/unity-import-audit.json",Newtonsoft.Json.JsonConvert.SerializeObject(specs,Newtonsoft.Json.Formatting.Indented));
return new{count=frames.Length,profile=NarrativeRuntimeOptions.ProfilePathOverride,playing=UnityEditor.EditorApplication.isPlaying};
