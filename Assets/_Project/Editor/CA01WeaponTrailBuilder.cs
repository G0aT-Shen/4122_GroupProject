using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Whisper.Editor
{
    /// <summary>Imports trails drawn in the exact canvas and pivot of each source character frame.</summary>
    public static class CA01WeaponTrailBuilder
    {
        public const string Root = "Assets/_Project/Resources/CA01WeaponTrails";
        public const string ManifestPath = Root + "/manifest.json";

        [Serializable] public sealed class Manifest { public int version; public float ppu; public ClipSpec[] clips; }
        [Serializable]
        public sealed class ClipSpec
        {
            public string name, family, sourceClip, sourceResource, resource;
            public int count, width, height, columns, padX, padY;
            public float pivotX, pivotY;
            public bool[] visible;
            public float[] tipX, tipY;
        }

        [MenuItem("Whisper/CA01/Weapon Trails/Import Frame Traces")]
        public static void Build()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var manifest = ReadManifest();
            foreach (var clip in manifest.clips)
            {
                string path = SheetPath(clip);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Missing weapon trail sheet: " + path);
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
                if (width != clip.width * clip.columns || height != clip.height * Mathf.CeilToInt((float)clip.count / clip.columns))
                    throw new InvalidOperationException(clip.name + ": weapon trail sheet does not match its frame grid.");
                var slices = new SpriteMetaData[clip.count];
                for (int i = 0; i < clip.count; i++)
                    slices[i] = new SpriteMetaData
                    {
                        name = clip.name + "_" + i.ToString("D3"),
                        alignment = (int)SpriteAlignment.Custom,
                        pivot = new Vector2(clip.pivotX, clip.pivotY),
                        rect = new Rect(i % clip.columns * clip.width,
                            height - (i / clip.columns + 1) * clip.height, clip.width, clip.height)
                    };
#pragma warning disable CS0618
                importer.spritesheet = slices;
#pragma warning restore CS0618
                importer.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[CA01 Weapon Trails] " + Validate());
        }

        [MenuItem("Whisper/CA01/Weapon Trails/Validate Frame Traces")]
        public static void ValidateMenu() => Debug.Log("[CA01 Weapon Trails] " + Validate());

        public static string Validate()
        {
            var manifest = ReadManifest();
            int total = 0;
            foreach (var clip in manifest.clips)
            {
                string path = SheetPath(clip);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null || importer.textureType != TextureImporterType.Sprite ||
                    importer.spriteImportMode != SpriteImportMode.Multiple || !Mathf.Approximately(importer.spritePixelsPerUnit, 48) ||
                    importer.filterMode != FilterMode.Point || importer.textureCompression != TextureImporterCompression.Uncompressed ||
                    importer.crunchedCompression || importer.mipmapEnabled || importer.wrapMode != TextureWrapMode.Clamp)
                    throw new InvalidOperationException(clip.name + ": import settings break the source pixel grid.");
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                if (settings.spriteMeshType != SpriteMeshType.FullRect)
                    throw new InvalidOperationException(clip.name + ": expected FullRect to retain empty and partially visible frame alignment.");
                var trails = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
                var sources = Resources.LoadAll<Sprite>(clip.sourceResource).OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
                if (trails.Length != clip.count || sources.Length != clip.count)
                    throw new InvalidOperationException(clip.name + ": source and trail frame counts must match.");
                int rows = Mathf.CeilToInt((float)clip.count / clip.columns);
                for (int i = 0; i < clip.count; i++)
                {
                    var trail = trails[i];
                    var source = sources[i];
                    var expected = new Rect(i % clip.columns * clip.width,
                        (rows - i / clip.columns - 1) * clip.height, clip.width, clip.height);
                    var pivot = new Vector2(clip.width * clip.pivotX, clip.height * clip.pivotY);
                    if (trail.name != clip.name + "_" + i.ToString("D3") || trail.rect != expected ||
                        (trail.pivot - pivot).sqrMagnitude > .001f || !Mathf.Approximately(trail.pixelsPerUnit, 48) ||
                        source.rect.size != new Vector2(clip.width - clip.padX * 2, clip.height - clip.padY * 2) ||
                        (source.pivot + new Vector2(clip.padX,clip.padY) - pivot).sqrMagnitude > .001f ||
                        !Mathf.Approximately(source.pixelsPerUnit, trail.pixelsPerUnit))
                        throw new InvalidOperationException(clip.name + ": trail frame " + i + " is not registered to its source sprite.");
                }
                total += clip.count;
            }
            return manifest.clips.Length + " clips / " + total + " frame traces registered to source sprites at 48 PPU.";
        }

        public static Manifest ReadManifest()
        {
            if (!File.Exists(ManifestPath)) throw new FileNotFoundException("Weapon trail manifest is not ready.", ManifestPath);
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
            if (manifest == null || manifest.version != 1 || !Mathf.Approximately(manifest.ppu, 48) ||
                manifest.clips == null || manifest.clips.Length == 0)
                throw new InvalidOperationException("Expected weapon trail manifest v1 at 48 PPU.");
            var names = new HashSet<string>(StringComparer.Ordinal);
            var sources = new HashSet<string>(StringComparer.Ordinal);
            var resources = new HashSet<string>(StringComparer.Ordinal);
            foreach (var clip in manifest.clips)
            {
                if (clip == null || string.IsNullOrEmpty(clip.name) || !names.Add(clip.name) ||
                    string.IsNullOrEmpty(clip.sourceClip) || !sources.Add(clip.sourceResource ?? "") || !resources.Add(clip.resource ?? "") ||
                    clip.family != "video" || clip.count <= 0 || clip.columns != 4 ||
                    clip.padX < 0 || clip.padX > 128 || clip.padY < 0 || clip.padY > 96 ||
                    clip.width != 256 + clip.padX * 2 || clip.height != 160 + clip.padY * 2 ||
                    !Mathf.Approximately(clip.pivotX,.5f) || !Mathf.Approximately(clip.pivotY,(28f+clip.padY)/clip.height) ||
                    clip.visible == null || clip.visible.Length != clip.count || clip.tipX == null || clip.tipX.Length != clip.count ||
                    clip.tipY == null || clip.tipY.Length != clip.count)
                    throw new InvalidOperationException("Invalid weapon trail metadata, canvas or frame trace arrays.");
                if (string.IsNullOrEmpty(clip.sourceResource) ||
                    !clip.sourceResource.StartsWith("CA01VideoTrial/", StringComparison.Ordinal))
                    throw new InvalidOperationException("Weapon trail sources must reference the current CA01 frame library.");
                for (int i = 0; i < clip.count; i++)
                    if (float.IsNaN(clip.tipX[i]) || float.IsInfinity(clip.tipX[i]) || float.IsNaN(clip.tipY[i]) || float.IsInfinity(clip.tipY[i]))
                        throw new InvalidOperationException(clip.name + ": non-finite weapon tip at frame " + i);
                SheetPath(clip);
            }
            return manifest;
        }

        private static string SheetPath(ClipSpec clip)
        {
            if (string.IsNullOrEmpty(clip.resource) || !clip.resource.StartsWith("CA01WeaponTrails/", StringComparison.Ordinal) ||
                clip.resource.Contains("..") || clip.resource.Contains("\\") || clip.resource.Contains(":"))
                throw new InvalidOperationException("Weapon trail sheets must stay inside CA01WeaponTrails.");
            return "Assets/_Project/Resources/" + clip.resource + ".png";
        }
    }
}
