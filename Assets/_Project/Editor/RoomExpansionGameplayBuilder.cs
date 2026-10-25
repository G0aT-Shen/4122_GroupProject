using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Whisper.Levels;
using Whisper.Presentation;

namespace Whisper.Editor
{
    /// <summary>Builds derived gameplay prefabs and updates the existing playable scene in place.</summary>
    public static class RoomExpansionGameplayBuilder
    {
        private const string Root = "Assets/_Project/Art/Environment/RoomExpansion48";
        [Serializable] private sealed class Slice { public string file, name; public int[] rect; public float footYPx; }
        [Serializable] private sealed class Slices { public string id; public int[] canvasPx; public Slice[] pieces; }

        [MenuItem("Whisper/Levels/Integrate Expansion Rooms Into Playable")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            AssetDatabase.Refresh();
            Directory.CreateDirectory(Root + "/PlayablePrefabs");
            foreach (var id in CampaignRoomCatalog.ExpansionIds) BuildPrefab(id);
            var scene = EditorSceneManager.OpenScene(DrownedPortPlayableBuilder.ScenePath);
            var campaign = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<DrownedPortCampaign>(true)).Single();
            ConfigureCampaign(campaign);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Room expansion] Integrated 11 authored rooms; preserved original scene player, entrance and first combat.");
        }

        public static void ConfigureCampaign(DrownedPortCampaign campaign)
        {
            var owner = new SerializedObject(campaign);
            var prefabs = owner.FindProperty("roomPrefabs");
            var metadata = owner.FindProperty("roomMetadata");
            var csv = owner.FindProperty("collisionCsv");
            // Keep the original eight as explicit compatible legacy assets; all six special types resolve to new art.
            if (prefabs.arraySize < 8) throw new InvalidOperationException("Original campaign catalog is missing.");
            prefabs.arraySize = metadata.arraySize = csv.arraySize = 8 + CampaignRoomCatalog.ExpansionIds.Count;
            for (var i = 0; i < CampaignRoomCatalog.ExpansionIds.Count; i++)
            {
                var id = CampaignRoomCatalog.ExpansionIds[i];
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/PlayablePrefabs/" + id + ".prefab");
                var json = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/" + id + "/room.json");
                if (prefab == null || json == null) throw new InvalidOperationException("Build gameplay assets first: " + id);
                prefabs.GetArrayElementAtIndex(i + 8).objectReferenceValue = prefab;
                metadata.GetArrayElementAtIndex(i + 8).objectReferenceValue = json;
                csv.GetArrayElementAtIndex(i + 8).objectReferenceValue = null;
            }
            owner.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(campaign);
        }

        private static void BuildPrefab(string id)
        {
            var folder = Root + "/GameplaySprites/" + id;
            var slices = JsonUtility.FromJson<Slices>(File.ReadAllText(folder + "/slices.json"));
            var root = new GameObject(id + " gameplay");
            try
            {
                root.AddComponent<ExpansionRoomArtwork>().Configure(new Vector2(slices.canvasPx[0], slices.canvasPx[1]));
                AddLayer(root, "ground", Root + "/" + id + "/ground.png", -10000, Vector2.zero, false);
                AddLayer(root, "architecture", folder + "/architecture.png", -5000, Vector2.zero, false);
                AddLayer(root, "props", folder + "/props.png", -4900, Vector2.zero, false);
                AddLayer(root, "foreground", folder + "/foreground.png", 10000, Vector2.zero, true);
                foreach (var piece in slices.pieces)
                {
                    var rect = piece.rect;
                    var center = new Vector2((rect[0] + rect[2]) * .5f - slices.canvasPx[0] * .5f,
                        slices.canvasPx[1] * .5f - (rect[1] + rect[3]) * .5f) / 48f;
                    var footY = (slices.canvasPx[1] * .5f - piece.footYPx) / 48f;
                    var order = YSortRenderer.CalculateSortingOrder(footY, 1000, 100);
                    AddLayer(root, piece.name, folder + "/" + piece.file, order, center, true);
                }
                PrefabUtility.SaveAsPrefabAsset(root, Root + "/PlayablePrefabs/" + id + ".prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        public static void RebuildCathedral()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            AssetDatabase.Refresh();
            BuildPrefab(ChapelPipeNetwork.RoomId);
            AssetDatabase.SaveAssets();
        }

        private static void AddLayer(GameObject root, string name, string path, int order, Vector2 center, bool fade)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Import missing: " + path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 48;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 4096;
            importer.isReadable = fade; // Alpha silhouette tests require readable derived sprites only.
            importer.SaveAndReimport();
            var obj = new GameObject(name);
            obj.transform.SetParent(root.transform, false);
            obj.transform.localPosition = center;
            var renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            renderer.sortingOrder = order;
            var material = AssetDatabase.LoadAssetAtPath<Material>(Root + "/room_preview_unlit.mat");
            if (material != null) renderer.sharedMaterial = material;
            if (fade) obj.AddComponent<EntranceLayerOccluder>().Configure(0, order == 10000);
        }
    }
}
