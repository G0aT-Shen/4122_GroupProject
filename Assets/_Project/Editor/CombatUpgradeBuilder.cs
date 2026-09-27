using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Whisper.Combat;
using Whisper.Player;
using Whisper.Presentation;

namespace Whisper.Editor
{
    public static class CombatUpgradeBuilder
    {
        public const string ProfilePath="Assets/_Project/Combat/ca01_combat.asset";
        private const string EffectsRoot="Assets/_Project/Art/CombatEffects";
        [MenuItem("Whisper/Combat/Upgrade Current Scene")]
        public static void UpgradeCurrentScene()
        {
            var profile=EnsureAssets();
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            int count=0;
            foreach(var root in scene.GetRootGameObjects())
                foreach(var player in root.GetComponentsInChildren<PlayerController>(true))
                { ConfigurePlayer(player.gameObject,profile); count++; }
            if(count==0)throw new System.InvalidOperationException("Open a combat scene with a player.");
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[Combat] Upgraded "+count+" player; save scene to retain changes.");
        }
        public static CombatProfile EnsureAssets()
        {
            AssetDatabase.Refresh();
            if(!AssetDatabase.IsValidFolder("Assets/_Project/Combat"))AssetDatabase.CreateFolder("Assets/_Project","Combat");
            var profile=AssetDatabase.LoadAssetAtPath<CombatProfile>(ProfilePath);
            if(profile==null){profile=ScriptableObject.CreateInstance<CombatProfile>();AssetDatabase.CreateAsset(profile,ProfilePath);}
            profile.slashFrames=Import("fx_cane_slash",128,128,8);
            profile.impactFrames=Import("fx_impact",48,48,6);
            profile.skillFrames=Import("fx_brass_breaker",160,160,8);
            profile.dustFrames=Import("fx_dash_dust",96,48,6);
            profile.swingSound=AssetDatabase.LoadAssetAtPath<AudioClip>(EffectsRoot+"/sfx_cane_swing.wav");
            profile.impactSound=AssetDatabase.LoadAssetAtPath<AudioClip>(EffectsRoot+"/sfx_cane_impact.wav");
            profile.dashSound=AssetDatabase.LoadAssetAtPath<AudioClip>(EffectsRoot+"/sfx_dash.wav");
            profile.skillSound=AssetDatabase.LoadAssetAtPath<AudioClip>(EffectsRoot+"/sfx_brass_breaker.wav");
            EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();return profile;
        }
        public static void ConfigurePlayer(GameObject player,CombatProfile profile=null)
        {
            if(profile==null)profile=AssetDatabase.LoadAssetAtPath<CombatProfile>(ProfilePath)??EnsureAssets();
            var attack=player.GetComponent<PlayerAttack>();
            var serialized=new SerializedObject(attack);
            serialized.FindProperty("profile").objectReferenceValue=profile;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if(player.GetComponent<CombatEffects>()==null)Undo.AddComponent<CombatEffects>(player);
        }
        private static Sprite[] Import(string name,int width,int height,int count)
        {
            string path=EffectsRoot+"/"+name+".png";
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer==null)throw new FileNotFoundException("Run generate_combat_feedback.py first",path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit=48;importer.filterMode=FilterMode.Point;
            importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency=true;importer.wrapMode=TextureWrapMode.Clamp;importer.npotScale=TextureImporterNPOTScale.None;
            var slices=new SpriteMetaData[count];
            for(int i=0;i<count;i++)slices[i]=new SpriteMetaData{name=name+"_"+i.ToString("00"),rect=new Rect(i*width,0,width,height),alignment=0,pivot=new Vector2(.5f,.5f)};
#pragma warning disable CS0618
            importer.spritesheet=slices;
#pragma warning restore CS0618
            importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(x=>x.name).ToArray();
        }
    }
}
