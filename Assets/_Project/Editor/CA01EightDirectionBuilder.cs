using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using Whisper.Presentation;

namespace Whisper.Editor
{
    /// <summary>Imports a complete, independently authored eight-direction attack library.</summary>
    public static class CA01EightDirectionBuilder
    {
        public const string Root = "Assets/_Project/Resources/CA01EightDirection";
        public const string ManifestPath = Root + "/manifest.json";
        private const int MaxSheetSize = 4096;
        private const string LogPrefix = "[CA01 Eight Direction] ";

        private sealed class SourceSheet
        {
            public string path;
            public int width, height;
        }

        [MenuItem("Whisper/CA01/Import Eight Direction Attacks")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Import eight-direction attacks outside Play Mode.");

            var manifest = ReadManifest();
            // Reject an incomplete or opaque source library before changing any importer.
            var sources = PreflightSources(manifest);
            var platforms = PlatformNames();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var clip in manifest.clips)
                ImportSheet(manifest, clip, sources[clip.name], platforms);
            AssetDatabase.SaveAssets();

            // There is no placeholder manifest or success marker: all 24 real sheets must pass.
            Debug.Log(LogPrefix + ValidateImported(manifest, sources, platforms));
        }

        [MenuItem("Whisper/CA01/Validate Eight Direction Attacks")]
        public static void ValidateMenu() => Debug.Log(LogPrefix + Validate());

        public static string Validate()
        {
            var manifest = ReadManifest();
            return ValidateImported(manifest, PreflightSources(manifest), PlatformNames());
        }

        private static CA01EightDirectionLibrary.Manifest ReadManifest()
        {
            if (!File.Exists(ManifestPath))
                throw new FileNotFoundException("Eight-direction artwork is not ready: supply the complete manifest and 24 RGBA sheets before importing.", ManifestPath);
            var manifest = JsonUtility.FromJson<CA01EightDirectionLibrary.Manifest>(File.ReadAllText(ManifestPath));
            // The runtime and Editor share the exact names, timing, geometry and trace contract.
            CA01EightDirectionLibrary.ValidateManifest(manifest);
            return manifest;
        }

        private static Dictionary<string, SourceSheet> PreflightSources(CA01EightDirectionLibrary.Manifest manifest)
        {
            var sources = new Dictionary<string, SourceSheet>(StringComparer.Ordinal);
            foreach (var clip in manifest.clips)
            {
                string path = SheetPath(clip);
                if (!File.Exists(path)) throw new FileNotFoundException("Missing eight-direction sheet: " + clip.name, path);
                int width = checked(clip.width * clip.columns);
                int height = checked(clip.height * ((clip.count + clip.columns - 1) / clip.columns));
                if (width > MaxSheetSize || height > MaxSheetSize)
                    throw new InvalidOperationException(clip.name + ": a source sheet must fit within 4096x4096 without resizing.");
                ValidateSourcePng(clip, File.ReadAllBytes(path), width, height);
                sources.Add(clip.name, new SourceSheet { path = path, width = width, height = height });
            }
            return sources;
        }

        private static void ValidateSourcePng(CA01EightDirectionLibrary.ClipSpec clip, byte[] bytes, int width, int height)
        {
            byte[] signature = { 137, 80, 78, 71, 13, 10, 26, 10 };
            if (bytes.Length < 33 || !signature.SequenceEqual(bytes.Take(8)) ||
                ReadBigEndian(bytes, 8) != 13 || bytes[12] != 'I' || bytes[13] != 'H' || bytes[14] != 'D' || bytes[15] != 'R' ||
                ReadBigEndian(bytes, 16) != width || ReadBigEndian(bytes, 20) != height ||
                bytes[24] != 8 || bytes[25] != 6 || bytes[26] != 0 || bytes[27] != 0 || bytes[28] > 1)
                throw new InvalidOperationException(clip.name + ": expected an 8-bit RGBA PNG with the exact manifest grid; a grey/RGB background is not transparency.");

            var decoded = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!ImageConversion.LoadImage(decoded, bytes, false) || decoded.width != width || decoded.height != height)
                    throw new InvalidOperationException(clip.name + ": the source PNG could not be decoded at its declared size.");
                var pixels = decoded.GetPixels32();
                var opaque = new bool[clip.count];
                var transparent = new bool[clip.count];
                for (int y = 0; y < height; y++)
                {
                    int row = (height - 1 - y) / clip.height;
                    for (int x = 0; x < width; x++)
                    {
                        byte alpha = pixels[y * width + x].a;
                        if (alpha != 0 && alpha != 255)
                            throw new InvalidOperationException(clip.name + ": alpha must be binary (0 or 255); found a partially transparent source pixel.");
                        int frame = row * clip.columns + x / clip.width;
                        if (frame >= clip.count)
                        {
                            if (alpha != 0)
                                throw new InvalidOperationException(clip.name + ": unused grid cells must be fully transparent.");
                            continue;
                        }
                        if (alpha == 0) transparent[frame] = true;
                        else opaque[frame] = true;
                    }
                }
                for (int i = 0; i < clip.count; i++)
                    if (!opaque[i] || !transparent[i])
                        throw new InvalidOperationException(clip.name + ": frame " + i + " must contain both visible artwork and real transparent pixels.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(decoded);
            }
        }

        private static uint ReadBigEndian(byte[] bytes, int offset) =>
            ((uint)bytes[offset] << 24) | ((uint)bytes[offset + 1] << 16) | ((uint)bytes[offset + 2] << 8) | bytes[offset + 3];

        private static void ImportSheet(CA01EightDirectionLibrary.Manifest manifest, CA01EightDirectionLibrary.ClipSpec clip,
            SourceSheet source, HashSet<string> platforms)
        {
            AssetDatabase.ImportAsset(source.path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(source.path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Missing texture importer: " + source.path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = manifest.pixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.crunchedCompression = false;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = MaxSheetSize;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            // The runtime verifies pixel alpha before enabling this optional library.
            importer.isReadable = true;
            var defaults = importer.GetDefaultPlatformTextureSettings();
            defaults.format = TextureImporterFormat.RGBA32;
            defaults.maxTextureSize = MaxSheetSize;
            defaults.crunchedCompression = false;
            importer.SetPlatformTextureSettings(defaults);
            foreach (var platform in platforms) importer.ClearPlatformTextureSettings(platform);

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteExtrude = 0;
            importer.SetTextureSettings(settings);
            var slices = new SpriteMetaData[clip.count];
            for (int i = 0; i < slices.Length; i++)
                slices[i] = new SpriteMetaData
                {
                    name = clip.name + "_" + i.ToString("D3"),
                    alignment = (int)SpriteAlignment.Custom,
                    pivot = new Vector2(clip.pivotX, clip.pivotY),
                    rect = new Rect((i % clip.columns) * clip.width,
                        source.height - (i / clip.columns + 1) * clip.height, clip.width, clip.height)
                };
#pragma warning disable CS0618
            importer.spritesheet = slices;
#pragma warning restore CS0618
            importer.SaveAndReimport();
        }

        private static string ValidateImported(CA01EightDirectionLibrary.Manifest manifest,
            Dictionary<string, SourceSheet> sources, HashSet<string> platforms)
        {
            int frames = 0;
            foreach (var clip in manifest.clips)
            {
                var source = sources[clip.name];
                var importer = AssetImporter.GetAtPath(source.path) as TextureImporter;
                if (importer == null) throw new InvalidOperationException(clip.name + ": texture has not been imported.");
                importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                var defaults = importer.GetDefaultPlatformTextureSettings();
                if (width != source.width || height != source.height || importer.textureType != TextureImporterType.Sprite ||
                    importer.spriteImportMode != SpriteImportMode.Multiple || !Mathf.Approximately(importer.spritePixelsPerUnit, manifest.pixelsPerUnit) ||
                    importer.filterMode != FilterMode.Point || importer.wrapMode != TextureWrapMode.Clamp ||
                    importer.textureCompression != TextureImporterCompression.Uncompressed || importer.crunchedCompression ||
                    importer.mipmapEnabled || importer.npotScale != TextureImporterNPOTScale.None ||
                    importer.maxTextureSize < Math.Max(width, height) || defaults.maxTextureSize < Math.Max(width, height) ||
                    defaults.format != TextureImporterFormat.RGBA32 || defaults.crunchedCompression ||
                    importer.alphaSource != TextureImporterAlphaSource.FromInput || !importer.alphaIsTransparency || !importer.isReadable ||
                    settings.spriteMeshType != SpriteMeshType.FullRect || settings.spriteExtrude != 0)
                    throw new InvalidOperationException(clip.name + ": import settings must preserve RGBA pixels, grid, PPU, alpha and pivot without scaling, mipmaps or compression.");
                foreach (var platform in platforms)
                    if (importer.GetPlatformTextureSettings(platform).overridden)
                        throw new InvalidOperationException(clip.name + ": remove the " + platform + " texture override so it cannot rescale or compress the artwork.");
                var sprites = AssetDatabase.LoadAllAssetsAtPath(source.path).OfType<Sprite>()
                    .OrderBy(sprite => sprite.name, StringComparer.Ordinal).ToArray();
                CA01EightDirectionLibrary.ValidateSprites(manifest, clip, sprites);
                frames += sprites.Length;
            }
            return "24 complete eight-direction attack clips / " + frames + " frames ready. Artwork identity and gameplay timing still require Play Mode review.";
        }

        private static HashSet<string> PlatformNames()
        {
            var names = new HashSet<string>(StringComparer.Ordinal) { NamedBuildTarget.Server.TargetName };
            foreach (BuildTargetGroup group in Enum.GetValues(typeof(BuildTargetGroup)))
            {
                if (group == BuildTargetGroup.Unknown) continue;
                try
                {
                    string name = NamedBuildTarget.FromBuildTargetGroup(group).TargetName;
                    if (!string.IsNullOrEmpty(name)) names.Add(name);
                }
                catch (ArgumentException)
                {
                    // Obsolete enum values do not necessarily have a NamedBuildTarget.
                }
            }
            return names;
        }

        private static string SheetPath(CA01EightDirectionLibrary.ClipSpec clip)
        {
            // Exact resource-to-name matching also rejects traversal, extensions and duplicate paths.
            if (clip == null || string.IsNullOrEmpty(clip.name) ||
                !string.Equals(clip.resource, "CA01EightDirection/" + clip.name, StringComparison.Ordinal) ||
                clip.name.IndexOfAny(new[] { '/', '\\', ':', '.' }) >= 0)
                throw new InvalidOperationException("Attack resources must be named CA01EightDirection/{clip.name} without a file extension.");
            string path = Root + "/" + clip.name + ".png";
            string fullRoot = Path.GetFullPath(Root) + Path.DirectorySeparatorChar;
            if (!Path.GetFullPath(path).StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Attack sheet path must stay inside " + Root + ".");
            return path;
        }
    }
}
