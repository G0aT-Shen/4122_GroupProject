using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Whisper.Editor
{
    // Rebuilds inspectable room prefabs and preview scenes from the exported LibreSprite layers.
    public static class DrownedPortImportBuilder
    {
        private const string ArtRoot = "Assets/_Project/Art/Levels/DrownedPortL01_25D";
        private const string SceneRoot = "Assets/_Project/Scenes/DrownedPortL01_25D";
        private static readonly string[] Rooms =
            { "entrance", "combat", "blessing", "elite", "rest", "shop", "treasure", "boss" };
        private static readonly string[] Layers = { "ground", "architecture", "props", "foreground" };
        private static readonly int[] Orders = { -100, -30, 10, 2000 };

        [Serializable] private sealed class Marker { public int[] screenFootPx; }
        [Serializable] private sealed class Markers { public Marker player, arrival; }
        [Serializable] private sealed class RoomData
        {
            public string name;
            public int[] canvasPx;
            public Markers markers;
        }

        [MenuItem("Whisper/Levels/Build Drowned Port Previews")]
        public static void Build()
        {
            Directory.CreateDirectory(SceneRoot);
            Directory.CreateDirectory(ArtRoot + "/Prefabs");
            AssetDatabase.Refresh();

            foreach (var path in Directory.GetFiles(ArtRoot, "*.png", SearchOption.AllDirectories))
            {
                var assetPath = path.Replace('\\', '/');
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Missing texture importer: " + assetPath);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 16;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }

            foreach (var id in Rooms)
            {
                var data = JsonUtility.FromJson<RoomData>(File.ReadAllText(ArtRoot + "/rooms/" + id + "_room.json"));
                if (data.canvasPx == null || data.canvasPx.Length != 2) throw new InvalidOperationException("Invalid room dimensions: " + id);
                var root = new GameObject("Drowned Port - " + id);
                for (var i = 0; i < Layers.Length; i++)
                {
                    var sprite = LoadSprite(ArtRoot + "/rooms/" + id + "_" + Layers[i] + ".png");
                    var child = new GameObject(Layers[i]);
                    child.transform.SetParent(root.transform, false);
                    var renderer = child.AddComponent<SpriteRenderer>();
                    renderer.sprite = sprite;
                    renderer.sortingOrder = Orders[i];
                }
                var prefabPath = ArtRoot + "/Prefabs/" + id + ".prefab";
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                UnityEngine.Object.DestroyImmediate(root);
                if (prefab == null) throw new InvalidOperationException("Prefab creation failed: " + id);
                BuildRoomScene(id, data, prefab);
            }

            BuildPosterScene("LevelOverview", "preview/level_overview_25d.png", 1920);
            BuildPosterScene("RoomFlow", "preview/room_flow_25d.png", 1080);
            AssetDatabase.SaveAssets();
            Debug.Log("[Drowned Port] Imported 8 layered rooms, 8 room preview scenes, overview and flow scenes.");
        }

        private static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new InvalidOperationException("Sprite missing: " + path);
            return sprite;
        }

        private static Camera CreateCamera(float verticalPixels)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0, 0, -10);
            var camera = go.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = verticalPixels / 32f + 1.25f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(14, 20, 32, 255);
            return camera;
        }

        private static void BuildRoomScene(string id, RoomData data, GameObject prefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PrefabUtility.InstantiatePrefab(prefab, scene);
            CreateCamera(data.canvasPx[1]);

            // The marker is a projected foot position in the source image.
            var marker = data.markers?.player;
            if (marker?.screenFootPx == null || marker.screenFootPx.Length != 2)
                marker = data.markers?.arrival;
            var heroPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Art/Sprites/chr_hushed_ca01/ca01_character.prefab");
            if (marker?.screenFootPx != null && marker.screenFootPx.Length == 2 && heroPrefab != null)
            {
                var hero = (GameObject)PrefabUtility.InstantiatePrefab(heroPrefab, scene);
                hero.name = "CA-01 scale reference";
                hero.transform.position = new Vector3(
                    (marker.screenFootPx[0] - data.canvasPx[0] * .5f) / 16f,
                    (data.canvasPx[1] * .5f - marker.screenFootPx[1]) / 16f, 0);
            }
            EditorSceneManager.SaveScene(scene, SceneRoot + "/" + id + ".unity");
        }

        private static void BuildPosterScene(string name, string source, int assumedHeight)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sprite = LoadSprite(ArtRoot + "/" + source);
            var display = new GameObject(name);
            display.AddComponent<SpriteRenderer>().sprite = sprite;
            CreateCamera(sprite.rect.height > 0 ? sprite.rect.height : assumedHeight);
            EditorSceneManager.SaveScene(scene, SceneRoot + "/" + name + ".unity");
        }
    }
}
