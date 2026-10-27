// Shen Hanyang · 2026-10-20 · Import the approved home plate as independent runtime sprites.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Whisper.Editor
{
    public static class HomeArtBuilder
    {
        private const string Root = "Assets/_Project/Resources/";

        // JsonUtility populates these fields from the authored asset manifest.
#pragma warning disable 0649
        [Serializable] private sealed class Point { public float x; public float y; }
        [Serializable] private sealed class Layer
        {
            public string id;
            public string resource;
            public int[] rectPx;
            public Point footPx;
            public string sorting;
            public int order;
        }
        [Serializable] private sealed class Layout
        {
            public float pixelsPerUnit;
            public Layer[] layers;
        }
#pragma warning restore 0649
        [Serializable] private sealed class Report
        {
            public string author = "Shen Hanyang";
            public string date = "2026-10-20";
            public int importedSprites;
            public float pixelsPerUnit;
            public bool sourcePixelsPreserved = true;
            public string[] resources;
        }

        [MenuItem("Whisper/Art/Import Home Layers")]
        public static void Build()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var layout = JsonUtility.FromJson<Layout>(File.ReadAllText(Root + "Home/layout.json"));
            if (layout == null || layout.layers == null || layout.pixelsPerUnit <= 0)
                throw new InvalidDataException("Home layout is absent or invalid.");
            var imported = new List<string>();
            foreach (var layer in layout.layers)
            {
                if (layer.rectPx == null || layer.rectPx.Length != 4 || layer.footPx == null)
                    throw new InvalidDataException("Invalid home layer: " + layer.id);
                var r = layer.rectPx;
                var pivot = new Vector2((layer.footPx.x - r[0]) / r[2],
                    (r[1] + r[3] - layer.footPx.y) / r[3]);
                bool occludes = layer.sorting == "y" || layer.sorting == "wall" || (layer.sorting == "fixed" && layer.order > 0 &&
                    layer.resource != "Home/layers/boat_front");
                Import(layer.resource, layout.pixelsPerUnit, pivot, r[2], r[3], readable: occludes);
                imported.Add(layer.resource);
            }
            foreach (var name in new[] { "doctor", "ferryman", "ferryman-body", "ferryman-oar" })
            {
                var resource = "Home/npcs/" + name;
                Import(resource, layout.pixelsPerUnit, new Vector2(.5f, 20f / 192f), 160, 192);
                imported.Add(resource);
            }
            Import("Home/sea-tile", layout.pixelsPerUnit, new Vector2(.5f, .5f), 280, 100, true);
            imported.Add("Home/sea-tile");
            File.WriteAllText(Root + "Home/import-report.json", JsonUtility.ToJson(new Report
            {
                importedSprites = imported.Count,
                pixelsPerUnit = layout.pixelsPerUnit,
                resources = imported.ToArray()
            }, true));
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("HomeArtBuilder: imported and verified " + imported.Count + " independent sprites at " + layout.pixelsPerUnit + " PPU.");
        }

        private static void Import(string resource, float ppu, Vector2 pivot, int width, int height, bool repeat = false, bool readable = false)
        {
            if (pivot.x < 0 || pivot.x > 1 || pivot.y < 0 || pivot.y > 1)
                throw new InvalidDataException("Pivot outside sprite: " + resource + " " + pivot);
            var path = Root + resource + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new FileNotFoundException("Missing home art texture", path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.spritePivot = pivot;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.isReadable = readable; // Only foreground cutouts need runtime alpha coverage.
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null || !Mathf.Approximately(sprite.pixelsPerUnit, ppu) ||
                !Mathf.Approximately(sprite.rect.width, width) || !Mathf.Approximately(sprite.rect.height, height) ||
                Vector2.Distance(sprite.pivot, new Vector2(width * pivot.x, height * pivot.y)) > .05f)
                throw new InvalidDataException("Imported home sprite validation failed: " + path);
        }
    }
}
