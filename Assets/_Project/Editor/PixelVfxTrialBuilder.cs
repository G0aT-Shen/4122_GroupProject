using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Whisper.Editor
{
    /// <summary>Imports the current native pixel effects library.</summary>
    public static class PixelVfxTrialBuilder
    {
        public const string Root = "Assets/_Project/Resources/PixelVfxTrial";
        public const string ManifestPath = Root + "/manifest.json";

        [Serializable]
        public sealed class Manifest
        {
            public int version;
            public float ppu;
            public ClipSpec[] clips;
        }

        [Serializable]
        public sealed class ClipSpec
        {
            public string name, resource;
            public int count, width, height, columns;
            public float pivotX, pivotY, fps;
            public bool loop;
        }

        [MenuItem("Whisper/Art/Import Pixel Effects")]
        public static void Build()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var manifest = ReadManifest();
            foreach (var clip in manifest.clips)
            {
                string path = SheetPath(clip);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Missing pixel effect sheet: " + path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.spritePixelsPerUnit = 48;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.crunchedCompression = false;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 4096;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.isReadable = false;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteExtrude = 0;
                importer.SetTextureSettings(settings);
                importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                int rows = Mathf.CeilToInt((float)clip.count / clip.columns);
                if (width != clip.width * clip.columns || height != clip.height * rows || width > 4096 || height > 4096)
                    throw new InvalidOperationException(clip.name + ": source sheet does not match its declared frame grid.");
                var slices = new SpriteMetaData[clip.count];
                for (int i = 0; i < clip.count; i++)
                    slices[i] = new SpriteMetaData
                    {
                        name = clip.name + "_" + i.ToString("D3"),
                        alignment = (int)SpriteAlignment.Custom,
                        pivot = new Vector2(.5f, .5f),
                        rect = new Rect(i % clip.columns * clip.width,
                            height - (i / clip.columns + 1) * clip.height, clip.width, clip.height)
                    };
#pragma warning disable CS0618
                importer.spritesheet = slices;
#pragma warning restore CS0618
                importer.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Pixel VFX] " + Validate());
        }

        [MenuItem("Whisper/Art/Validate Pixel Effects")]
        public static void ValidateMenu() => Debug.Log("[Pixel VFX] " + Validate());

        public static string Validate()
        {
            var manifest = ReadManifest();
            int total = 0;
            foreach (var clip in manifest.clips)
            {
                string path = SheetPath(clip);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null || importer.textureType != TextureImporterType.Sprite ||
                    importer.spriteImportMode != SpriteImportMode.Multiple ||
                    !Mathf.Approximately(importer.spritePixelsPerUnit, 48) || importer.filterMode != FilterMode.Point ||
                    importer.textureCompression != TextureImporterCompression.Uncompressed || importer.crunchedCompression ||
                    importer.mipmapEnabled || importer.wrapMode != TextureWrapMode.Clamp || importer.npotScale != TextureImporterNPOTScale.None)
                    throw new InvalidOperationException(clip.name + ": import settings do not preserve the 48 PPU pixel grid.");
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                if (settings.spriteMeshType != SpriteMeshType.FullRect)
                    throw new InvalidOperationException(clip.name + ": expected a full rectangle sprite mesh.");
                importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
                if (sprites.Length != clip.count) throw new InvalidOperationException(clip.name + ": frame count does not match the manifest.");
                for (int i = 0; i < sprites.Length; i++)
                {
                    var sprite = sprites[i];
                    var expected = new Rect(i % clip.columns * clip.width,
                        height - (i / clip.columns + 1) * clip.height, clip.width, clip.height);
                    if (sprite.name != clip.name + "_" + i.ToString("D3") || sprite.rect != expected || sprite.texture == null ||
                        sprite.texture.width != width || sprite.texture.height != height || !Mathf.Approximately(sprite.pixelsPerUnit, 48) ||
                        (sprite.pivot - new Vector2(clip.width * .5f, clip.height * .5f)).sqrMagnitude > .001f)
                        throw new InvalidOperationException(clip.name + ": invalid row-major frame " + i);
                }
                total += sprites.Length;
            }
            return manifest.clips.Length + " clips / " + total + " frames ready at 48 PPU.";
        }

        public static Manifest ReadManifest()
        {
            if (!File.Exists(ManifestPath)) throw new FileNotFoundException("Pixel effects manifest is not ready.", ManifestPath);
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
            if (manifest == null || manifest.version != 1 || !Mathf.Approximately(manifest.ppu, 48) ||
                manifest.clips == null || manifest.clips.Length == 0)
                throw new InvalidOperationException("Expected pixel effects manifest v1 at 48 PPU.");
            var names = new HashSet<string>(StringComparer.Ordinal);
            var resources = new HashSet<string>(StringComparer.Ordinal);
            foreach (var clip in manifest.clips)
            {
                if (clip == null || string.IsNullOrEmpty(clip.name) || !names.Add(clip.name) ||
                    !resources.Add(clip.resource ?? "") || clip.width <= 0 || clip.height <= 0 ||
                    clip.width % 2 != 0 || clip.height % 2 != 0 || clip.columns != 4 || clip.count <= 0 ||
                    !Mathf.Approximately(clip.pivotX, .5f) || !Mathf.Approximately(clip.pivotY, .5f))
                    throw new InvalidOperationException("Pixel effect clips need unique resources, even frame sizes, four columns and an integer center pivot.");
                SheetPath(clip);
            }
            return manifest;
        }

        public static string SheetPath(ClipSpec clip)
        {
            if (string.IsNullOrEmpty(clip.resource) || !clip.resource.StartsWith("PixelVfxTrial/", StringComparison.Ordinal) ||
                clip.resource.Contains("..") || clip.resource.Contains("\\") || clip.resource.Contains(":"))
                throw new InvalidOperationException("Effect resources must stay inside PixelVfxTrial.");
            return "Assets/_Project/Resources/" + clip.resource + ".png";
        }
    }
}
