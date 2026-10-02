using System.IO;
using UnityEditor;
using UnityEngine;

namespace Whisper.Editor
{
    public static class CourtyardPolishBuilder
    {
        [MenuItem("Whisper/Levels/Import Courtyard Polish")]
        public static void Import()
        {
            const string root = "Assets/_Project/Resources/Courtyard";
            foreach (var file in Directory.GetFiles(root, "*.png"))
            {
                var path = file.Replace('\\', '/');
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) { AssetDatabase.ImportAsset(path); importer = AssetImporter.GetAtPath(path) as TextureImporter; }
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                var name = Path.GetFileNameWithoutExtension(path);
                importer.spritePixelsPerUnit = name == "ground" || name.StartsWith("front_") || name.EndsWith("cargo") || name.EndsWith("statue") || name.EndsWith("pier") ? 16 : 48;
                importer.spritePivot = new Vector2(.5f, .5f);
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
            var prefabPath = "Assets/_Project/Art/Levels/DrownedPortL01_25D/Prefabs/entrance.prefab";
            var prefab = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                prefab.transform.Find("ground").GetComponent<SpriteRenderer>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>(root + "/ground.png");
                PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            AssetDatabase.SaveAssets();
            Debug.Log("[Courtyard] Imported crisp art, occluders, water and lamp sprites. Playable generates presentation from room metadata.");
        }
    }
}
