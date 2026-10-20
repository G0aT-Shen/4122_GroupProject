using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Whisper.Editor
{
    // Art-only previews. No campaign registration, collision replacement or old room rebuild.
    public static class RoomExpansion48Builder
    {
        public const string ArtRoot = "Assets/_Project/Art/Environment/RoomExpansion48";
        private const string SceneRoot = "Assets/_Project/Scenes/RoomExpansion48";
        private const string EvidenceRoot = "gdd/design/art/source/room_expansion_2026_10_20/previews/unity";
        private static readonly string[] Layers = { "ground", "architecture", "props", "foreground" };
        private static readonly int[] Orders = { -100, -30, 10, 2000 };

        [Serializable] private sealed class Pack { public int expectedNewRooms; public Room[] rooms; }
        [Serializable] private sealed class Room { public string id, name, type; public int[] canvasPx; }
        [Serializable] private sealed class ImportProof
        {
            public string path, sha256;
            public int width, height;
            public float ppu;
            public bool correctSettings;
        }
        [Serializable] private sealed class Report
        {
            public string authorRecord = "Shen Hanyang";
            public string pipeline;
            public int roomCount, textureCount;
            public bool allImportsValid, runtimeIntegrated = false, gameplayVerified = false;
            public ImportProof[] imports;
            public string[] renderedPreviews;
        }

        [MenuItem("Whisper/Levels/Build New Room Art Previews 48")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Build art previews in Edit Mode.");
            var pack = JsonUtility.FromJson<Pack>(File.ReadAllText(ArtRoot + "/manifest.json"));
            if (pack?.rooms == null || pack.rooms.Length == 0) throw new InvalidOperationException("No room art to import.");
            var originalScene = SceneManager.GetActiveScene();
            Directory.CreateDirectory(ArtRoot + "/Prefabs");
            Directory.CreateDirectory(SceneRoot);
            Directory.CreateDirectory(EvidenceRoot);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var imports = new List<ImportProof>();
            foreach (var room in pack.rooms)
            {
                foreach (var file in Layers.Concat(new[] { "composite", "plate_reference" }))
                {
                    var path = ArtRoot + "/" + room.id + "/" + file + ".png";
                    ImportTexture(path);
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    var correct = sprite != null && sprite.rect.width == room.canvasPx[0] &&
                        sprite.rect.height == room.canvasPx[1] && Mathf.Approximately(sprite.pixelsPerUnit, 48) &&
                        importer.filterMode == FilterMode.Point && !importer.mipmapEnabled &&
                        importer.textureCompression == TextureImporterCompression.Uncompressed &&
                        importer.wrapMode == TextureWrapMode.Clamp && importer.maxTextureSize >= 4096 &&
                        importer.npotScale == TextureImporterNPOTScale.None;
                    imports.Add(new ImportProof { path = path, sha256 = FileHash(path), width = sprite == null ? 0 : (int)sprite.rect.width,
                        height = sprite == null ? 0 : (int)sprite.rect.height,
                        ppu = sprite == null ? 0 : sprite.pixelsPerUnit, correctSettings = correct });
                    if (!correct) throw new InvalidOperationException("Invalid actual Sprite import: " + path);
                }
            }

            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) throw new InvalidOperationException("Missing unlit Sprite shader.");
            var materialPath = ArtRoot + "/room_preview_unlit.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, materialPath);
            }
            var captures = new List<string>();
            try
            {
                foreach (var room in pack.rooms)
                {
                    var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                    try
                    {
                        SceneManager.SetActiveScene(scene);
                        var root = BuildRoom(room, material);
                        PrefabUtility.SaveAsPrefabAsset(root, ArtRoot + "/Prefabs/" + room.id + ".prefab");
                        AddScaleReference(root, room, material);
                        var camera = new GameObject("Art Preview Camera").AddComponent<Camera>();
                        SetupCamera(camera, room);
                        EditorSceneManager.SaveScene(scene, SceneRoot + "/" + room.id + ".unity");
                        captures.Add(Capture(room, root));
                    }
                    finally { EditorSceneManager.CloseScene(scene, true); }
                }
            }
            finally
            {
                if (originalScene.IsValid() && originalScene.isLoaded) SceneManager.SetActiveScene(originalScene);
            }
            AssetDatabase.SaveAssets();
            var pipeline = GraphicsSettings.currentRenderPipeline;
            var report = new Report { pipeline = pipeline == null ? "BuiltIn" : pipeline.GetType().FullName,
                roomCount = pack.rooms.Length, textureCount = imports.Count,
                allImportsValid = imports.All(p => p.correctSettings), imports = imports.ToArray(),
                renderedPreviews = captures.ToArray() };
            File.WriteAllText("gdd/design/art/source/room_expansion_2026_10_20/unity-import-report.json", JsonUtility.ToJson(report, true));
            Debug.Log($"[RoomExpansion48] Imported {imports.Count} Sprites, built {pack.rooms.Length} art-only prefabs/scenes; existing campaign untouched.");
        }

        private static void ImportTexture(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Missing texture importer: " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 48;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 4096;
            importer.isReadable = false;
            importer.SaveAndReimport();
        }

        private static GameObject BuildRoom(Room room, Material material)
        {
            var root = new GameObject(room.name + " - Art Preview Only");
            for (var i = 0; i < Layers.Length; i++)
            {
                var child = new GameObject(Layers[i]);
                child.transform.SetParent(root.transform, false);
                var renderer = child.AddComponent<SpriteRenderer>();
                renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + "/" + room.id + "/" + Layers[i] + ".png");
                renderer.sortingOrder = Orders[i];
                renderer.sharedMaterial = material;
            }
            return root;
        }

        private static void AddScaleReference(GameObject root, Room room, Material material)
        {
            var hero = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Sprites/chr_hushed_ca01/ca01_character.prefab");
            var source = hero == null ? null : hero.GetComponentsInChildren<SpriteRenderer>(true).FirstOrDefault(r => r.sprite != null);
            if (source == null) throw new InvalidOperationException("CA-01 Sprite required for in-engine scale inspection.");
            var child = new GameObject("CA-01 scale reference (visual only)");
            child.transform.SetParent(root.transform, false);
            var foot = room.id == "combat_04_tide_archive" ? new Vector2(.62f, .66f) :
                room.type == "elite" ? new Vector2(.50f, .61f) :
                room.type == "boss" ? new Vector2(.58f, .62f) :
                room.type == "blessing" ? new Vector2(.68f, .64f) :
                room.type == "shop" ? new Vector2(.72f, .64f) :
                room.type == "treasure" ? new Vector2(.68f, .65f) : new Vector2(.70f, .56f);
            child.transform.localPosition = new Vector3(room.canvasPx[0] * (foot.x - .5f) / 48,
                room.canvasPx[1] * (.5f - foot.y) / 48, 0);
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = source.sprite;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = 100;
        }

        private static void SetupCamera(Camera camera, Room room)
        {
            camera.transform.position = new Vector3(0, 0, -10);
            camera.orthographic = true;
            camera.orthographicSize = room.canvasPx[1] / 96f;
            camera.aspect = (float)room.canvasPx[0] / room.canvasPx[1];
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(14, 20, 32, 255);
            camera.allowHDR = camera.allowMSAA = camera.allowDynamicResolution = false;
            camera.nearClipPlane = .01f;
            camera.farClipPlane = 100f;
            var data = camera.GetComponent<UniversalAdditionalCameraData>();
            if (data == null) data = camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            data.antialiasing = AntialiasingMode.None;
            data.dithering = false;
        }

        private static string Capture(Room room, GameObject root)
        {
            var preview = new PreviewRenderUtility(true, true);
            Texture2D texture = null;
            try
            {
                var clone = Object.Instantiate(root);
                preview.AddSingleGO(clone);
                SetupCamera(preview.camera, room);
                preview.ambientColor = Color.white;
                preview.BeginStaticPreview(new Rect(0, 0, room.canvasPx[0], room.canvasPx[1]));
                // Unity's static preview target can request MSAA independently of camera.allowMSAA.
                var target = preview.camera.targetTexture;
                if (target != null)
                {
                    if (target.antiAliasing != 1)
                    {
                        target.Release();
                        target.antiAliasing = 1;
                        target.Create();
                    }
                    target.filterMode = FilterMode.Point;
                }
                preview.Render(true, false);
                texture = preview.EndStaticPreview();
                var path = EvidenceRoot + "/" + room.id + ".png";
                File.WriteAllBytes(path, texture.EncodeToPNG());
                return path;
            }
            finally
            {
                if (texture != null) Object.DestroyImmediate(texture);
                preview.Cleanup();
            }
        }

        public static void RenderAvailablePreviews()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Render previews in Edit Mode.");
            var pack = JsonUtility.FromJson<Pack>(File.ReadAllText(ArtRoot + "/manifest.json"));
            var originalScene = SceneManager.GetActiveScene();
            try
            {
                foreach (var room in pack.rooms)
                {
                    var scene = EditorSceneManager.OpenScene(SceneRoot + "/" + room.id + ".unity", OpenSceneMode.Additive);
                    try
                    {
                        SceneManager.SetActiveScene(scene);
                        var root = scene.GetRootGameObjects().First(g => g.name.EndsWith(" - Art Preview Only", StringComparison.Ordinal));
                        Capture(room, root);
                    }
                    finally { EditorSceneManager.CloseScene(scene, true); }
                }
            }
            finally
            {
                if (originalScene.IsValid() && originalScene.isLoaded) SceneManager.SetActiveScene(originalScene);
            }
        }

        private static string FileHash(string path)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
        }
    }
}
