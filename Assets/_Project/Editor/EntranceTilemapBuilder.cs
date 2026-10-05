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
    public static class EntranceTilemapBuilder
    {
        public const string ArtRoot = "Assets/_Project/Art/Environment/EntranceTilemap48";
        public const string PrefabPath = "Assets/_Project/Art/Levels/DrownedPortL01_25D/Prefabs/entrance.prefab";
        private const string RoomName = "Drowned Port - entrance";
        private static readonly string[] Families = { "stone", "water", "timber" };
        private static readonly Vector3Int[] Neighbors = {
            new(0,1,0),new(1,1,0),new(1,0,0),new(1,-1,0),
            new(0,-1,0),new(-1,-1,0),new(-1,0,0),new(-1,1,0) };
        [Serializable] private sealed class Cutout { public string asset; public int[] pixelRect; public float footY; public bool @fixed; }
        [Serializable] private sealed class Manifest { public Cutout[] occluders; }
        public static bool HasArtwork => File.Exists(ArtRoot + "/manifest.json");

        [MenuItem("Whisper/Levels/Rebuild Entrance Tilemap 48")]
        public static void Build()
        {
            var root = new GameObject(RoomName);
            PopulateRoom(root);
            SaveRoom(root);
        }

        // MCP creates the real Grid/Tilemap; this batch fills the non-uniform authored atlas.
        public static void BeginAuthoring(string gridName)
        {
            var grid = GameObject.Find(gridName);
            if (grid == null || grid.GetComponent<Grid>() == null) throw new InvalidOperationException("MCP Grid is missing.");
            var root = new GameObject(RoomName);
            grid.transform.SetParent(root.transform, false);
            PopulateRoom(root);
        }

        public static void SaveAuthoring()
        {
            var root = GameObject.Find(RoomName);
            if (root == null) throw new InvalidOperationException("Entrance authoring root is missing.");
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
            camera.orthographicSize = 11; camera.transform.position = new Vector3(0,0,-10);
            camera.backgroundColor = new Color32(14,20,32,255);
            EditorSceneManager.SaveScene(scene, "Assets/_Project/Scenes/DrownedPortL01_25D/entrance.unity");
            EditorSceneManager.OpenScene(DrownedPortPlayableBuilder.ScenePath);
        }

        public static void PopulateRoom(GameObject root)
        {
            ImportArtwork();
            if (root.GetComponent<EntranceRoomArtwork>() == null) root.AddComponent<EntranceRoomArtwork>();
            var grid = root.GetComponentInChildren<Grid>();
            if (grid == null)
            {
                var go = new GameObject("EntranceRoomGrid"); go.transform.SetParent(root.transform,false);
                grid = go.AddComponent<Grid>();
            }
            grid.cellSize = new Vector3(1,1,0);
            grid.transform.localPosition = new Vector3(-1648f/96,-1056f/96,0);
            var map = grid.GetComponentInChildren<Tilemap>();
            if (map == null) map = CreateMap(grid.transform,"ground",-100);
            map.name = "ground"; map.tileAnchor = new Vector3(.5f,.5f,0);
            map.GetComponent<TilemapRenderer>().sortingOrder = -100;
            var library = BuildGroundTiles();
            var tiles = new TileBase[35*22];
            for (int y=0;y<22;y++) for (int x=0;x<35;x++) tiles[x+y*35] = library[$"ground_{x:D2}_{y:D2}"];
            map.SetTilesBlock(new BoundsInt(0,0,0,35,22,1),tiles);
            map.CompressBounds(); map.RefreshAllTiles();
            // Optional RuleTile painting overrides the registered plate without affecting its collision.
            CreateMap(grid.transform,"material_edits",-90);
            CreateLayer(root.transform,"architecture", "architecture_base",-30,Vector3.zero);
            CreateLayer(root.transform,"props", "props_base",20,Vector3.zero);
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(ArtRoot+"/manifest.json"));
            foreach (var part in manifest.occluders)
            {
                var box = part.pixelRect;
                var center = new Vector3((box[0]+box[2]-1648)/96f,(1056-box[1]-box[3])/96f,0);
                float foot = (410-part.footY)*.4292683f/16;
                var renderer = CreateLayer(root.transform,part.asset,part.asset,
                    part.@fixed ? 3000 : YSortRenderer.CalculateSortingOrder(foot,1000,100)+1,center);
                renderer.gameObject.AddComponent<ForegroundOccluder2D>();
                renderer.gameObject.AddComponent<EntranceLayerOccluder>().Configure(foot,part.@fixed);
            }
            BuildTerrainRules();
            BuildPalette();
        }

        private static Tilemap CreateMap(Transform parent,string name,int order)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);
            var map=go.AddComponent<Tilemap>();var renderer=go.AddComponent<TilemapRenderer>();
            renderer.sortingOrder=order;renderer.mode=TilemapRenderer.Mode.Chunk;
            return map;
        }

        private static SpriteRenderer CreateLayer(Transform parent,string name,string sprite,int order,Vector3 center)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=center;
            var renderer=go.AddComponent<SpriteRenderer>();
            renderer.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot+"/"+sprite+".png");
            if(renderer.sprite==null)throw new InvalidOperationException("Missing entrance layer "+sprite);
            renderer.sortingOrder=order;return renderer;
        }

        public static void ImportArtwork()
        {
            Directory.CreateDirectory(ArtRoot+"/Tiles");
            AssetDatabase.Refresh();
            var cuts=JsonUtility.FromJson<Manifest>(File.ReadAllText(ArtRoot+"/manifest.json")).occluders;
            var readable=new HashSet<string>(cuts.Select(c=>c.asset));
            foreach(var file in Directory.GetFiles(ArtRoot,"*.png",SearchOption.AllDirectories))
            {
                var path=file.Replace('\\','/');var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                var isAtlas=Path.GetFileNameWithoutExtension(file)=="ground_tiles";
                var mode=isAtlas?SpriteImportMode.Multiple:SpriteImportMode.Single;
                bool read=readable.Contains(Path.GetFileNameWithoutExtension(file));
                bool changed=importer.textureType!=TextureImporterType.Sprite || importer.spritePixelsPerUnit!=48 ||
                    importer.filterMode!=FilterMode.Point || importer.textureCompression!=TextureImporterCompression.Uncompressed ||
                    importer.mipmapEnabled || importer.wrapMode!=TextureWrapMode.Clamp || importer.maxTextureSize!=4096 ||
                    importer.spriteImportMode!=mode || importer.isReadable!=read;
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=mode;
                importer.spritePixelsPerUnit=48;importer.spritePivot=new Vector2(.5f,.5f);
                importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled=false;importer.wrapMode=TextureWrapMode.Clamp;importer.maxTextureSize=4096;
                importer.npotScale=TextureImporterNPOTScale.None;importer.alphaIsTransparency=true;importer.isReadable=read;
                var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);
                settings.spriteMeshType=SpriteMeshType.FullRect;settings.spriteAlignment=(int)SpriteAlignment.Center;
                importer.SetTextureSettings(settings);
                if(isAtlas && (changed || AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count()!=770))
                {
                    var slices=new List<SpriteMetaData>();
                    for(int y=0;y<22;y++)for(int x=0;x<35;x++) slices.Add(new SpriteMetaData {
                        name=$"ground_{x:D2}_{y:D2}",rect=new Rect(x*48,y*48,48,48),
                        pivot=new Vector2(.5f,.5f),alignment=(int)SpriteAlignment.Center });
                    importer.spritesheet=slices.ToArray();changed=true;
                }
                if(changed)importer.SaveAndReimport();
            }
        }

        private static Dictionary<string,Tile> BuildGroundTiles()
        {
            var sprites=AssetDatabase.LoadAllAssetsAtPath(ArtRoot+"/ground_tiles.png").OfType<Sprite>().ToArray();
            if(sprites.Length!=770)throw new InvalidOperationException("Expected 770 ground atlas slices, got "+sprites.Length);
            var path=ArtRoot+"/Tiles/ground_tiles.asset";
            string Key(Sprite sprite) => $"ground_{Mathf.RoundToInt(sprite.rect.x/48):D2}_{Mathf.RoundToInt(sprite.rect.y/48):D2}";
            var existing=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Tile>()
                .Where(t=>t.sprite!=null).ToDictionary(t=>Key(t.sprite));
            var result=new Dictionary<string,Tile>();
            foreach(var sprite in sprites)
            {
                var key=Key(sprite);
                if(!existing.TryGetValue(key,out var tile))
                {
                    tile=ScriptableObject.CreateInstance<Tile>();tile.name=key;
                    if(existing.Count==0)AssetDatabase.CreateAsset(tile,path);else AssetDatabase.AddObjectToAsset(tile,path);
                    existing.Add(key,tile);
                }
                tile.name=key;result.Add(key,tile);
                tile.sprite=sprite;tile.colliderType=Tile.ColliderType.None;tile.color=Color.white;
                EditorUtility.SetDirty(tile);
            }
            return result;
        }

        public static IEnumerable<int> BlobMasks()
        {
            for(int mask=0;mask<256;mask++)
            {
                bool valid=true;
                for(int d=1;d<8;d+=2)
                    if((mask&(1<<d))!=0 && ((mask&(1<<(d-1)))==0 || (mask&(1<<((d+1)%8)))==0))valid=false;
                if(valid)yield return mask;
            }
        }

        private static void BuildTerrainRules()
        {
            foreach(var family in Families)
            {
                var path=ArtRoot+"/Tiles/"+family+".asset";
                var rule=AssetDatabase.LoadAssetAtPath<RuleTile>(path);
                if(rule==null){rule=ScriptableObject.CreateInstance<RuleTile>();AssetDatabase.CreateAsset(rule,path);}
                rule.m_DefaultSprite=AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot+$"/Terrain/{family}_surface_0.png");
                rule.m_DefaultColliderType=Tile.ColliderType.None;rule.m_TilingRules.Clear();
                foreach(var mask in BlobMasks())
                {
                    var r=new RuleTile.TilingRule {m_Id=mask,m_ColliderType=Tile.ColliderType.None,
                        m_Output=RuleTile.TilingRuleOutput.OutputSprite.Single,
                        m_NeighborPositions=new List<Vector3Int>(Neighbors),m_Neighbors=new List<int>(),
                        m_Sprites=new[]{AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot+$"/Terrain/{family}_blob_{mask:D3}.png")}};
                    for(int i=0;i<8;i++)
                    {
                        bool ignored=i%2==1 && ((mask&(1<<(i-1)))==0 || (mask&(1<<((i+1)%8)))==0);
                        r.m_Neighbors.Add(ignored?0:(mask&(1<<i))!=0?1:2);
                    }
                    if(mask==255){r.m_Output=RuleTile.TilingRuleOutput.OutputSprite.Random;
                        r.m_Sprites=Enumerable.Range(0,4).Select(i=>AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot+$"/Terrain/{family}_surface_{i}.png")).ToArray();}
                    rule.m_TilingRules.Add(r);
                }
                rule.UpdateNeighborPositions();EditorUtility.SetDirty(rule);
                foreach(var state in new[]{"wet","broken"})
                {
                    var statePath=ArtRoot+"/Tiles/"+family+"_"+state+".asset";
                    var tile=AssetDatabase.LoadAssetAtPath<Tile>(statePath);
                    if(tile==null){tile=ScriptableObject.CreateInstance<Tile>();AssetDatabase.CreateAsset(tile,statePath);}
                    tile.name=family+"_"+state;
                    tile.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot+"/Terrain/"+family+"_"+state+".png");
                    tile.colliderType=Tile.ColliderType.None;EditorUtility.SetDirty(tile);
                }
            }
        }

        private static void BuildPalette()
        {
            var path=ArtRoot+"/Tiles/EntranceTerrainPalette.prefab";
            if(AssetDatabase.LoadAssetAtPath<GameObject>(path)==null)
                GridPaletteUtility.CreateNewPalette(ArtRoot+"/Tiles","EntranceTerrainPalette",GridLayout.CellLayout.Rectangle,
                    GridPalette.CellSizing.Manual,new Vector3(1,1,0),GridLayout.CellSwizzle.XYZ,
                    TransparencySortMode.Default,Vector3.zero);
            var palette=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var map=palette.GetComponentInChildren<Tilemap>();map.ClearAllTiles();
                for(int f=0;f<Families.Length;f++)
                {
                    var rule=AssetDatabase.LoadAssetAtPath<RuleTile>(ArtRoot+"/Tiles/"+Families[f]+".asset");
                    for(int y=0;y<5;y++)for(int x=0;x<5;x++)if(x!=2 || y!=2)map.SetTile(new Vector3Int(f*7+x,y,0),rule);
                    for(int state=0;state<2;state++)
                        map.SetTile(new Vector3Int(f*7+state,-2,0),AssetDatabase.LoadAssetAtPath<Tile>(
                            ArtRoot+"/Tiles/"+Families[f]+"_"+(state==0?"wet":"broken")+".asset"));
                }
                map.RefreshAllTiles();PrefabUtility.SaveAsPrefabAsset(palette,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(palette);}
        }
    }
}
