using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Whisper.Editor
{
    /// <summary>Source validation and lossless import for the active PPU48 room artwork.</summary>
    public static class RoomArtworkImporter
    {
        public const int PixelsPerUnit = 48;
        public const int MaxTextureSize = 4096;
        private static readonly string[] Platforms = { "Standalone", "Android", "iPhone", "WebGL" };

        public static void ValidateSources(string[] paths, Vector2Int expectedSize)
        {
            foreach (var path in paths) ValidateSource(path, expectedSize);
        }

        public static void ValidateSource(string path, Vector2Int expectedSize)
        {
            if (expectedSize.x <= 0 || expectedSize.y <= 0)
                throw new InvalidOperationException("Invalid expected room source dimensions: " + path);
            var importer = GetImporter(path);
            var sourceSize = ReadSourceSize(importer, path);
            if (sourceSize != expectedSize)
                throw new InvalidOperationException($"Room source {path} is {sourceSize.x}x{sourceSize.y}; " +
                    $"expected {expectedSize.x}x{expectedSize.y}. Keep all room layers on their authored canvas.");
        }

        public static void Import(string path, bool readable)
        {
            var importer = GetImporter(path);
            var sourceSize = ReadSourceSize(importer, path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.crunchedCompression = false;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = MaxTextureSize;
            importer.isReadable = readable;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);

            var defaults = importer.GetDefaultPlatformTextureSettings();
            defaults.maxTextureSize = MaxTextureSize;
            defaults.format = TextureImporterFormat.Automatic;
            defaults.textureCompression = TextureImporterCompression.Uncompressed;
            defaults.crunchedCompression = false;
            importer.SetPlatformTextureSettings(defaults);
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
            if (texture == null || texture.width != sourceSize.x || texture.height != sourceSize.y)
                throw new InvalidOperationException("Room import did not preserve source resolution: " + path);
        }

        private static TextureImporter GetImporter(string path)
        {
            if (!File.Exists(path)) throw new InvalidOperationException("Missing room source: " + path);
            return AssetImporter.GetAtPath(path) as TextureImporter
                ?? throw new InvalidOperationException("Missing room texture importer: " + path);
        }

        private static Vector2Int ReadSourceSize(TextureImporter importer, string path)
        {
            // Imported Texture2D dimensions can already be reduced by an enabled platform override.
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            if (width <= 0 || height <= 0 || width > MaxTextureSize || height > MaxTextureSize)
                throw new InvalidOperationException("Room source must have positive dimensions up to 4096px: " + path);
            return new Vector2Int(width, height);
        }
    }
}
