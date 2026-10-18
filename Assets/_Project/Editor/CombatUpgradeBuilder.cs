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
    }
}
