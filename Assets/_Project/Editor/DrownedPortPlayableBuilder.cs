using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Whisper.Core;
using Whisper.Enemy;
using Whisper.Levels;

namespace Whisper.Editor
{
    public static class DrownedPortPlayableBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity";
        private const string ArtRoot = "Assets/_Project/Art/Levels/DrownedPortL01_25D";
        private static readonly string[] Rooms =
            { "entrance", "combat", "blessing", "elite", "rest", "shop", "treasure", "boss" };

        [MenuItem("Whisper/Levels/Build Playable Drowned Port")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var source = EditorSceneManager.OpenScene(Week2CombatRoomBuilder.ScenePath, OpenSceneMode.Additive);
            EditorSceneManager.SetActiveScene(scene);
            var playerSource = source.GetRootGameObjects().First(go => go.name == "Player");
            var enemySource = source.GetRootGameObjects().First(go => go.name == "Drowned Template");
            var player = UnityEngine.Object.Instantiate(playerSource);
            if (player.scene != scene) SceneManager.MoveGameObjectToScene(player, scene);
            player.name = "Player";
            var enemy = UnityEngine.Object.Instantiate(enemySource);
            if (enemy.scene != scene) SceneManager.MoveGameObjectToScene(enemy, scene);
            enemy.name = "Drowned Template";
            enemy.SetActive(false);
            var playerHealth = player.GetComponent<Health>();
            var chaser = new SerializedObject(enemy.GetComponent<EnemyChaser>());
            chaser.FindProperty("target").objectReferenceValue = player.transform;
            chaser.FindProperty("targetHealth").objectReferenceValue = playerHealth;
            chaser.ApplyModifiedPropertiesWithoutUndo();
            var damage = new SerializedObject(enemy.GetComponent<ContactDamage>());
            damage.FindProperty("targetHealth").objectReferenceValue = playerHealth;
            damage.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.CloseScene(source, true);

            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0, 0, -10);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 12.25f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(14, 20, 32, 255);
            cameraObject.AddComponent<AudioListener>();

            var root = new GameObject("Drowned Port Campaign");
            var campaign = root.AddComponent<DrownedPortCampaign>();
            var rooms = Rooms.Select(id => AssetDatabase.LoadAssetAtPath<GameObject>(ArtRoot + "/Prefabs/" + id + ".prefab")).ToArray();
            var metadata = Rooms.Select(id => AssetDatabase.LoadAssetAtPath<TextAsset>(ArtRoot + "/rooms/" + id + "_room.json")).ToArray();
            var collision = Rooms.Select(id => id == "entrance" ? null :
                AssetDatabase.LoadAssetAtPath<TextAsset>(ArtRoot + "/rooms/" + id + "_collision.csv")).ToArray();
            if (rooms.Any(x => x == null) || metadata.Any(x => x == null) || collision.Skip(1).Any(x => x == null))
                throw new InvalidOperationException("Import the eight Drowned Port room prefabs and metadata first.");
            var serialized = new SerializedObject(campaign);
            SetArray(serialized, "roomPrefabs", rooms);
            SetArray(serialized, "roomMetadata", metadata);
            SetArray(serialized, "collisionCsv", collision);
            serialized.FindProperty("player").objectReferenceValue = player;
            serialized.FindProperty("enemyTemplate").objectReferenceValue = enemy;
            var characterRoot = "Assets/_Project/Art/Sprites/drowned_port/";
            serialized.FindProperty("drownedSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(characterRoot + "drowned.png");
            serialized.FindProperty("keeperSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(characterRoot + "keeper.png");
            serialized.FindProperty("bishopSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(characterRoot + "bishop.png");
            if (serialized.FindProperty("drownedSprite").objectReferenceValue == null ||
                serialized.FindProperty("keeperSprite").objectReferenceValue == null ||
                serialized.FindProperty("bishopSprite").objectReferenceValue == null)
                throw new InvalidOperationException("Import the three Drowned Port character sprites first.");
            serialized.FindProperty("roomCamera").objectReferenceValue = camera;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            RoomExpansionGameplayBuilder.ConfigureCampaign(campaign);

            EditorSceneManager.SaveScene(scene, ScenePath);
            // The old scenes remain assets for tests and for this builder, but are not player entry points.
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = root;
            Debug.Log("[Drowned Port] Playable scene built: " + ScenePath);
        }

        private static void SetArray<T>(SerializedObject owner, string name, T[] values) where T : UnityEngine.Object
        {
            var property = owner.FindProperty(name);
            property.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
