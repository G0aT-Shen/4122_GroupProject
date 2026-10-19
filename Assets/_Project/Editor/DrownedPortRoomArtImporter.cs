using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Whisper.Editor
{
    // Image dimensions select a compatible import profile, not an art-quality approval.
    // JSON/collision coordinates always remain in the original 16px logical space.
    public static class DrownedPortRoomArtImporter
    {
        private static readonly string[] Layers = { "ground", "architecture", "props", "foreground" };
        private static readonly string[] Platforms = { "Standalone", "Android", "iPhone", "WebGL" };
        public const int MaxTextureSize = 4096;

        public static int ResolvePixelsPerUnit(Vector2Int logicalCanvas, Vector2Int[] sourceSizes,
            bool requirePpu48 = false)
        {
            if (logicalCanvas.x <= 0 || logicalCanvas.y <= 0)
                throw new ArgumentException("Room canvasPx must contain two positive logical dimensions.");
            if (sourceSizes == null || sourceSizes.Length != Layers.Length)
                throw new ArgumentException("A room requires ground, architecture, props and foreground.");

            bool legacy = sourceSizes[0] == logicalCanvas;
            int scale = legacy ? 1 : 3;
            for (int i = 0; i < sourceSizes.Length; i++)
            {
                var size = sourceSizes[i];
                if (size.x != (long)logicalCanvas.x * scale || size.y != (long)logicalCanvas.y * scale)
                    throw new InvalidOperationException($"Invalid {Layers[i]} source size {size.x}x{size.y}. " +
                        $"All four layers must use either {logicalCanvas.x}x{logicalCanvas.y} (legacy PPU16) " +
                        $"or {3L * logicalCanvas.x}x{3L * logicalCanvas.y} (PPU48); do not mix profiles or change canvasPx.");
                if (size.x > MaxTextureSize || size.y > MaxTextureSize)
                    throw new InvalidOperationException("Room layer exceeds 4096px; use a dedicated split-layer import workflow.");
            }
            if (requirePpu48 && legacy)
                throw new InvalidOperationException("This room still has legacy artwork. Supply all four native 3x layers " +
                    "before PPU48 validation; changing PPU or upscaling the old PNG is not a completed migration.");
            return legacy ? 16 : 48;
        }

        public static int Validate(string roomDirectory, string roomId, Vector2Int logicalCanvas,
            bool requirePpu48 = false)
        {
            var sizes = new Vector2Int[Layers.Length];
            for (int i = 0; i < Layers.Length; i++)
            {
                var path = LayerPath(roomDirectory, roomId, Layers[i]);
                if (!File.Exists(path)) throw new InvalidOperationException("Missing room layer: " + path);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Missing texture importer: " + path);
                // Imported Texture2D.width may already be reduced by the old 2048/platform limit.
                importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                sizes[i] = new Vector2Int(width, height);
            }
            try { return ResolvePixelsPerUnit(logicalCanvas, sizes, requirePpu48); }
            catch (InvalidOperationException error)
            {
                throw new InvalidOperationException($"Room '{roomId}': {error.Message}", error);
            }
        }

        public static int Import(string roomDirectory, string roomId, Vector2Int logicalCanvas,
            bool requirePpu48 = false)
        {
            // Validate the complete room before changing even the first layer.
            int ppu = Validate(roomDirectory, roomId, logicalCanvas, requirePpu48);
            foreach (var layer in Layers)
            {
                var path = LayerPath(roomDirectory, roomId, layer);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = ppu;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.crunchedCompression = false;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = MaxTextureSize;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                settings.spritePivot = new Vector2(.5f, .5f);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);

                var defaults = importer.GetDefaultPlatformTextureSettings();
                defaults.maxTextureSize = MaxTextureSize;
                defaults.format = TextureImporterFormat.Automatic;
                defaults.textureCompression = TextureImporterCompression.Uncompressed;
                defaults.crunchedCompression = false;
                importer.SetPlatformTextureSettings(defaults);

                // An enabled platform override can otherwise keep downsampling or compressing the new art.
                foreach (var platform in Platforms)
                {
                    var target = importer.GetPlatformTextureSettings(platform);
                    if (!target.overridden) continue;
                    target.maxTextureSize = MaxTextureSize;
                    target.format = TextureImporterFormat.RGBA32;
                    target.textureCompression = TextureImporterCompression.Uncompressed;
                    target.crunchedCompression = false;
                    target.allowsAlphaSplitting = false;
                    importer.SetPlatformTextureSettings(target);
                }
                importer.SaveAndReimport();
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                importer.GetSourceTextureWidthAndHeight(out int sourceWidth, out int sourceHeight);
                if (texture == null || texture.width != sourceWidth || texture.height != sourceHeight)
                    throw new InvalidOperationException("Imported resolution differs from source: " + path +
                        ". Check active platform/quality limits before rebuilding the room.");
            }
            return ppu;
        }

        private static string LayerPath(string directory, string id, string layer)
            => (directory + "/" + id + "_" + layer + ".png").Replace('\\', '/');
    }
}
