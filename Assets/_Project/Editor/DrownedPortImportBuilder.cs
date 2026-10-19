using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Whisper.Editor
{
    // Rebuilds room prefabs and preview scenes from authored room artwork.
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
            public float artScale;
            public Markers markers;
        }

        [MenuItem("Whisper/Levels/Build Entrance Room")]
        public static void BuildEntrance()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(SceneRoot);
            Directory.CreateDirectory(ArtRoot + "/Prefabs");
            AssetDatabase.Refresh();
            if (!EntranceTilemapBuilder.HasArtwork)
                ImportLegacyTexture(ArtRoot + "/rooms/entrance_harbor.png");
            BuildRoomPrefab("entrance");
            AssetDatabase.SaveAssets();
            Debug.Log("[Drowned Port] Entrance artwork, prefab and preview scene rebuilt.");
        }

        [MenuItem("Whisper/Levels/Build Drowned Port Previews")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            // Check every layered room before changing importers, prefabs or scenes.
            foreach (var id in Rooms)
                if (UsesLayerArtwork(id)) ValidateLayerArtwork(id);
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(SceneRoot);
            Directory.CreateDirectory(ArtRoot + "/Prefabs");

            foreach (var id in Rooms)
            {
                if (UsesLayerArtwork(id)) ImportLayerArtwork(id);
            }
            if (!EntranceTilemapBuilder.HasArtwork)
                ImportLegacyTexture(ArtRoot + "/rooms/entrance_harbor.png");
            // Posters use their existing 16px camera scale; guides/samples are not runtime layers.
            ImportLegacyTexture(ArtRoot + "/preview/level_overview_25d.png");
            ImportLegacyTexture(ArtRoot + "/preview/room_flow_25d.png");

            foreach (var id in Rooms) BuildRoomPrefab(id);

            BuildPosterScene("LevelOverview", "preview/level_overview_25d.png", 1920);
            BuildPosterScene("RoomFlow", "preview/room_flow_25d.png", 1080);
            AssetDatabase.SaveAssets();
            Debug.Log("[Drowned Port] Imported 8 rooms, 8 room preview scenes, overview and flow scenes.");
        }

        [MenuItem("Whisper/Levels/Validate Blessing PPU48 Sources")]
        public static void ValidateBlessingPpu48()
        {
            AssetDatabase.Refresh();
            ValidateLayerArtwork("blessing", true);
            Debug.Log("[Drowned Port] Blessing sources match PPU48 dimensions. Pixel quality and gameplay alignment still require review.");
        }

        [MenuItem("Whisper/Levels/Build Blessing PPU48 Room")]
        public static void BuildBlessingPpu48()
        {
            AssetDatabase.Refresh();
            ValidateLayerArtwork("blessing", true);
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(SceneRoot);
            Directory.CreateDirectory(ArtRoot + "/Prefabs");
            ImportLayerArtwork("blessing", true);
            BuildRoomPrefab("blessing");
            AssetDatabase.SaveAssets();
            Debug.Log("[Drowned Port] Blessing PPU48 prefab and preview rebuilt. Verify doors, collision and rewards in Playable.");
        }

        private static bool UsesLayerArtwork(string id)
            => id != "entrance" && !(id == "combat" && CombatTilemapBuilder.HasArtwork);

        private static RoomData ReadRoomData(string id)
        {
            var data = JsonUtility.FromJson<RoomData>(File.ReadAllText(ArtRoot + "/rooms/" + id + "_room.json"));
            if (data?.canvasPx == null || data.canvasPx.Length != 2 || data.canvasPx[0] <= 0 || data.canvasPx[1] <= 0)
                throw new InvalidOperationException("Invalid logical room dimensions: " + id);
            return data;
        }

        private static void ValidateLayerArtwork(string id, bool requirePpu48 = false)
        {
            var data = ReadRoomData(id);
            DrownedPortRoomArtImporter.Validate(ArtRoot + "/rooms", id,
                new Vector2Int(data.canvasPx[0], data.canvasPx[1]), requirePpu48);
        }

        private static void ImportLayerArtwork(string id, bool requirePpu48 = false)
        {
            var data = ReadRoomData(id);
            var ppu = DrownedPortRoomArtImporter.Import(ArtRoot + "/rooms", id,
                new Vector2Int(data.canvasPx[0], data.canvasPx[1]), requirePpu48);
            Debug.Log($"[Drowned Port] {id}: PPU{ppu}" + (ppu == 16 ? " (legacy artwork; not migrated)." : " (3x source canvas)."));
        }

        private static void ImportLegacyTexture(string assetPath)
        {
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

        private static void BuildRoomPrefab(string id)
        {
            var data = ReadRoomData(id);
            var root = new GameObject("Drowned Port - " + id);
            if (id == "entrance")
            {
                if (EntranceTilemapBuilder.HasArtwork)
                {
                    EntranceTilemapBuilder.PopulateRoom(root);
                }
                else
                {
                    var child = new GameObject("ground");
                    child.transform.SetParent(root.transform, false);
                    child.transform.localScale = new Vector3(data.artScale, data.artScale, 1f);
                    var renderer = child.AddComponent<SpriteRenderer>();
                    renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Resources/Courtyard/ground.png")
                        ?? LoadSprite(ArtRoot + "/rooms/entrance_harbor.png");
                    renderer.sortingOrder = Orders[0];
                }
            }
            else if (id == "combat" && CombatTilemapBuilder.HasArtwork)
            {
                CombatTilemapBuilder.PopulateRoom(root);
            }
            else
            {
                for (var i = 0; i < Layers.Length; i++)
                {
                    var sprite = LoadSprite(ArtRoot + "/rooms/" + id + "_" + Layers[i] + ".png");
                    var child = new GameObject(Layers[i]);
                    child.transform.SetParent(root.transform, false);
                    var renderer = child.AddComponent<SpriteRenderer>();
                    renderer.sprite = sprite;
                    renderer.sortingOrder = Orders[i];
                }
            }
            var prefabPath = ArtRoot + "/Prefabs/" + id + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            if (prefab == null) throw new InvalidOperationException("Prefab creation failed: " + id);
            BuildRoomScene(id, data, prefab);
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
            var camera = CreateCamera(data.canvasPx[1]);
            if (id == "entrance") camera.orthographicSize = data.canvasPx[1] * data.artScale / 32f;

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
                var scale = data.artScale > 0f ? data.artScale : 1f;
                hero.transform.position = new Vector3(
                    (marker.screenFootPx[0] - data.canvasPx[0] * .5f) * scale / 16f,
                    (data.canvasPx[1] * .5f - marker.screenFootPx[1]) * scale / 16f, 0);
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
