using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Tilemaps;
using Whisper.Presentation;
using Object = UnityEngine.Object;

namespace Whisper.Editor
{
    public static class CombatTilemapBuilder
    {
        public const string ArtRoot = "Assets/_Project/Art/Environment/CombatTilemap48";
        public const string PrefabPath = "Assets/_Project/Art/Levels/DrownedPortL01_25D/Prefabs/combat.prefab";
        private const string RoomName = "Drowned Port - combat";
        private const int Width = 1920, Height = 1344, Columns = 40, Rows = 28, TileSize = 48;
        private static readonly string[] Families = { "stone", "water", "timber" };
        [Serializable] private sealed class Cutout
        {
            public string asset;
            public int[] pixelRect;
            public float footY;
            public bool @fixed;
        }
        [Serializable] private sealed class SurfaceStamp
        {
            public string asset;
            public int[] cell;
        }
        [Serializable] private sealed class Manifest { public Cutout[] occluders; public SurfaceStamp[] surfaceStamps; }
        public static bool HasArtwork => File.Exists(ArtRoot + "/manifest.json");

        [MenuItem("Whisper/Levels/Rebuild Combat Tilemap 48")]
        public static void Build()
        {
            var root = new GameObject(RoomName);
            PopulateRoom(root);
            SaveRoom(root);
        }

        public static void BeginAuthoring(string gridName)
        {
            var grid = GameObject.Find(gridName);
            if (grid == null || grid.GetComponent<Grid>() == null) throw new InvalidOperationException("MCP combat Grid is missing.");
            var root = new GameObject(RoomName);
            grid.transform.SetParent(root.transform, false);
            PopulateRoom(root);
        }

        public static void SaveAuthoring()
        {
            var root = GameObject.Find(RoomName);
            if (root == null) throw new InvalidOperationException("Combat authoring root is missing.");
            SaveRoom(root);
        }

        private static void SaveRoom(GameObject root)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PrefabUtility.InstantiatePrefab(prefab, scene);
            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera"; camera.orthographic = true;
            camera.orthographicSize = 14; camera.transform.position = new Vector3(0, 0, -10);
            camera.backgroundColor = new Color32(14, 20, 32, 255);
            EditorSceneManager.SaveScene(scene, "Assets/_Project/Scenes/DrownedPortL01_25D/combat.unity");
            EditorSceneManager.OpenScene(DrownedPortPlayableBuilder.ScenePath);
        }

        public static void PopulateRoom(GameObject root)
        {
            ImportArtwork();
            if (root.GetComponent<CombatRoomArtwork>() == null) root.AddComponent<CombatRoomArtwork>();
            var grid = root.GetComponentInChildren<Grid>();
            if (grid == null)
            {
                var go = new GameObject("CombatRoomGrid"); go.transform.SetParent(root.transform, false);
                grid = go.AddComponent<Grid>();
            }
            grid.cellSize = new Vector3(1, 1, 0);
            grid.transform.localPosition = new Vector3(-Width / 96f, -Height / 96f, 0);
            var map = grid.GetComponentInChildren<Tilemap>();
            if (map == null) map = CreateMap(grid.transform, "ground", -100);
            map.name = "ground"; map.tileAnchor = new Vector3(.5f, .5f, 0);
            map.GetComponent<TilemapRenderer>().sortingOrder = -100;
            var library = BuildGroundTiles();
            var tiles = new TileBase[Columns * Rows];
            for (int y = 0; y < Rows; y++) for (int x = 0; x < Columns; x++) tiles[x + y * Columns] = library[$"ground_{x:D2}_{y:D2}"];
            map.SetTilesBlock(new BoundsInt(0, 0, 0, Columns, Rows, 1), tiles);
            map.CompressBounds(); map.RefreshAllTiles();
            CreateMap(grid.transform, "material_edits", -90);
            CreateLayer(root.transform, "architecture", "architecture_base", -30, Vector3.zero);
            CreateLayer(root.transform, "props", "props_base", 20, Vector3.zero);
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(ArtRoot + "/manifest.json"));
            if (manifest.surfaceStamps != null)
            {
                var details = CreateMap(grid.transform, "surface_details", -80);
                foreach (var stamp in manifest.surfaceStamps)
                    details.SetTile(new Vector3Int(stamp.cell[0], stamp.cell[1], 0), SurfaceTile(stamp.asset));
                details.CompressBounds(); details.RefreshAllTiles();
            }
            foreach (var part in manifest.occluders)
            {
                var box = part.pixelRect;
                var center = new Vector3((box[0] + box[2] - Width) / 96f, (Height - box[1] - box[3]) / 96f, 0);
                float foot = (Height * .5f - part.footY * 3f) / TileSize;
                var renderer = CreateLayer(root.transform, part.asset, part.asset,
                    part.@fixed ? 3000 : YSortRenderer.CalculateSortingOrder(foot, 1000, 100) + 1, center);
                renderer.gameObject.AddComponent<ForegroundOccluder2D>();
                renderer.gameObject.AddComponent<EntranceLayerOccluder>().Configure(foot, part.@fixed);
            }
            // Same foot point as the authored back/right exit; state changes use silhouettes.
            var gate = CreateLayer(root.transform, "exit_gate", "gate_closed", 750, new Vector3(8, 4 + 80f / 48, 0));
            root.GetComponent<CombatRoomArtwork>().ConfigureGate(gate, gate.sprite,
                AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + "/gate_open.png"));
            BuildPalette();
        }

        private static Tilemap CreateMap(Transform parent, string name, int order)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var map = go.AddComponent<Tilemap>(); var renderer = go.AddComponent<TilemapRenderer>();
            renderer.sortingOrder = order; renderer.mode = TilemapRenderer.Mode.Chunk;
            return map;
        }

        private static SpriteRenderer CreateLayer(Transform parent, string name, string sprite, int order, Vector3 center)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = center;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + "/" + sprite + ".png");
            if (renderer.sprite == null) throw new InvalidOperationException("Missing combat layer " + sprite);
            renderer.sortingOrder = order;
            return renderer;
        }

        public static void ImportArtwork()
        {
            Directory.CreateDirectory(ArtRoot + "/Tiles");
            AssetDatabase.Refresh();
            var cuts = JsonUtility.FromJson<Manifest>(File.ReadAllText(ArtRoot + "/manifest.json")).occluders;
            var readable = new HashSet<string>(cuts.Select(c => c.asset));
            foreach (var file in Directory.GetFiles(ArtRoot, "*.png", SearchOption.AllDirectories))
            {
                var path = file.Replace('\\', '/'); var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                var isAtlas = Path.GetFileNameWithoutExtension(file) == "ground_tiles";
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = isAtlas ? SpriteImportMode.Multiple : SpriteImportMode.Single;
                importer.spritePixelsPerUnit = TileSize;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false; importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 4096; importer.npotScale = TextureImporterNPOTScale.None;
                importer.alphaIsTransparency = true; importer.isReadable = readable.Contains(Path.GetFileNameWithoutExtension(file));
                var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect; settings.spriteAlignment = (int)SpriteAlignment.Center;
                settings.spritePivot = new Vector2(.5f, .5f); importer.SetTextureSettings(settings);
                if (isAtlas)
                {
                    var slices = new List<SpriteMetaData>();
                    for (int y = 0; y < Rows; y++) for (int x = 0; x < Columns; x++) slices.Add(new SpriteMetaData {
                        name = $"ground_{x:D2}_{y:D2}", rect = new Rect(x * TileSize, y * TileSize, TileSize, TileSize),
                        pivot = new Vector2(.5f, .5f), alignment = (int)SpriteAlignment.Center });
                    importer.spritesheet = slices.ToArray();
                }
                importer.SaveAndReimport();
            }
        }

        private static Dictionary<string, Tile> BuildGroundTiles()
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(ArtRoot + "/ground_tiles.png").OfType<Sprite>().ToArray();
            if (sprites.Length != Columns * Rows) throw new InvalidOperationException("Expected 1120 combat atlas slices.");
            var path = ArtRoot + "/Tiles/ground_tiles.asset";
            string Key(Sprite sprite) => $"ground_{Mathf.RoundToInt(sprite.rect.x / TileSize):D2}_{Mathf.RoundToInt(sprite.rect.y / TileSize):D2}";
            var existing = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Tile>().Where(t => t.sprite != null).ToDictionary(t => Key(t.sprite));
            var result = new Dictionary<string, Tile>();
            foreach (var sprite in sprites)
            {
                var key = Key(sprite);
                if (!existing.TryGetValue(key, out var tile))
                {
                    tile = ScriptableObject.CreateInstance<Tile>(); tile.name = key;
                    if (existing.Count == 0) AssetDatabase.CreateAsset(tile, path); else AssetDatabase.AddObjectToAsset(tile, path);
                    existing.Add(key, tile);
                }
                tile.name = key; tile.sprite = sprite; tile.colliderType = Tile.ColliderType.None; tile.color = Color.white;
                result.Add(key, tile); EditorUtility.SetDirty(tile);
            }
            return result;
        }

        private static Tile SurfaceTile(string name)
        {
            var path = ArtRoot + "/Tiles/" + name + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.name = name; AssetDatabase.CreateAsset(tile, path);
            }
            tile.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + "/Decals/" + name + ".png");
            if (tile.sprite == null) throw new InvalidOperationException("Missing surface decal " + name);
            tile.colliderType = Tile.ColliderType.None; tile.color = Color.white;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static void BuildPalette()
        {
            var path = ArtRoot + "/Tiles/CombatTerrainPalette.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                GridPaletteUtility.CreateNewPalette(ArtRoot + "/Tiles", "CombatTerrainPalette", GridLayout.CellLayout.Rectangle,
                    GridPalette.CellSizing.Manual, new Vector3(1, 1, 0), GridLayout.CellSwizzle.XYZ, TransparencySortMode.Default, Vector3.zero);
            var palette = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var map = palette.GetComponentInChildren<Tilemap>(); map.ClearAllTiles();
                for (int f = 0; f < Families.Length; f++)
                {
                    var shared = EntranceTilemapBuilder.ArtRoot + "/Tiles/";
                    var rule = AssetDatabase.LoadAssetAtPath<RuleTile>(shared + Families[f] + ".asset");
                    if (rule == null || rule.m_TilingRules.Count != 47) throw new InvalidOperationException("Shared 47-tile terrain is missing: " + Families[f]);
                    for (int y = 0; y < 5; y++) for (int x = 0; x < 5; x++) if (x != 2 || y != 2) map.SetTile(new Vector3Int(f * 7 + x, y, 0), rule);
                    for (int state = 0; state < 2; state++) map.SetTile(new Vector3Int(f * 7 + state, -2, 0),
                        AssetDatabase.LoadAssetAtPath<Tile>(shared + Families[f] + "_" + (state == 0 ? "wet" : "broken") + ".asset"));
                }
                var stamps = JsonUtility.FromJson<Manifest>(File.ReadAllText(ArtRoot + "/manifest.json")).surfaceStamps;
                if (stamps != null)
                {
                    var names = stamps.Select(stamp => stamp.asset).Distinct().ToArray();
                    for (int index = 0; index < names.Length; index++)
                        map.SetTile(new Vector3Int(index * 4, -6, 0), SurfaceTile(names[index]));
                }
                map.RefreshAllTiles(); PrefabUtility.SaveAsPrefabAsset(palette, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(palette); }
        }
    }
}
