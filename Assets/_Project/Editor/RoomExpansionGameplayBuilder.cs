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
        [Serializable] private sealed class Slice
        {
            public string file, name;
            public int[] rect;
            public float footYPx;
            public bool behindActors;
        }
        [Serializable] private sealed class Slices { public string id; public int[] canvasPx; public Slice[] pieces; }

        [MenuItem("Whisper/Levels/Integrate Expansion Rooms Into Playable")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            AssetDatabase.Refresh();
            foreach (var id in CampaignRoomCatalog.ExpansionIds) ValidateRoomSources(id);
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
                    var order = piece.behindActors ? -4800 : YSortRenderer.CalculateSortingOrder(footY, 1000, 100);
                    AddLayer(root, piece.name, folder + "/" + piece.file, order, center, !piece.behindActors);
                }
                if (id == "shop_01_manifest_exchange" && File.Exists(folder + "/doorway_backdrop.png"))
                {
                    var goods = root.transform.Find("right_wall_goods");
                    AddLayer(root, "Doorway floor behind actors", folder + "/doorway_backdrop.png", -4800,
                        goods.localPosition, false);
                }
                PrefabUtility.SaveAsPrefabAsset(root, Root + "/PlayablePrefabs/" + id + ".prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void ValidateRoomSources(string id)
        {
            var folder = Root + "/GameplaySprites/" + id;
            var slices = JsonUtility.FromJson<Slices>(File.ReadAllText(folder + "/slices.json"));
            if (slices?.canvasPx == null || slices.canvasPx.Length != 2 || slices.pieces == null)
                throw new InvalidOperationException("Invalid gameplay room slices: " + id);
            var canvas = new Vector2Int(slices.canvasPx[0], slices.canvasPx[1]);
            RoomArtworkImporter.ValidateSource(Root + "/" + id + "/ground.png", canvas);
            RoomArtworkImporter.ValidateSources(new[] { "architecture", "props", "foreground" }
                .Select(layer => folder + "/" + layer + ".png").ToArray(), canvas);
            foreach (var piece in slices.pieces)
            {
                var rect = piece.rect;
                if (rect == null || rect.Length != 4 || rect[0] < 0 || rect[1] < 0 ||
                    rect[2] > canvas.x || rect[3] > canvas.y || rect[2] <= rect[0] || rect[3] <= rect[1])
                    throw new InvalidOperationException("Invalid room object rectangle: " + id + "/" + piece.file);
                RoomArtworkImporter.ValidateSource(folder + "/" + piece.file,
                    new Vector2Int(rect[2] - rect[0], rect[3] - rect[1]));
            }
        }

        public static void RebuildCathedral()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            AssetDatabase.Refresh();
            ValidateRoomSources(ChapelPipeNetwork.RoomId);
            BuildPrefab(ChapelPipeNetwork.RoomId);
            AssetDatabase.SaveAssets();
        }

        public static void RebuildShopDoor()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            AssetDatabase.Refresh();
            ValidateRoomSources("shop_01_manifest_exchange");
            BuildPrefab("shop_01_manifest_exchange");
            AssetDatabase.SaveAssets();
        }

        private static void AddLayer(GameObject root, string name, string path, int order, Vector2 center, bool fade)
        {
            // Alpha silhouette tests require readable derived sprites only.
            RoomArtworkImporter.Import(path, fade);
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
