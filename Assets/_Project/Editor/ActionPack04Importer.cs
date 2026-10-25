using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Whisper.Presentation;

namespace Whisper.Editor
{
    public static class ActionPack04Importer
    {
        private const string Root = "Assets/_Project/Resources/ActionPack04";
        [MenuItem("Whisper/Characters/Import Approved Action Pack 04")]
        public static void SelectAndImport()
        {
            var path = EditorUtility.OpenFilePanel("Action Pack 04 delivery.json", "", "json");
            if (!string.IsNullOrEmpty(path)) Import(path);
        }
        [MenuItem("Whisper/Characters/Import Integrated Action Pack 04 Candidate")]
        public static void SelectIntegratedCandidate() => SelectAndImport();

        public static string ResolveSourceFolder(string inputRoot, ActionPack04Library.ClipSpec clip)
        {
            var relative = string.IsNullOrEmpty(clip.sourceFrames) ? Path.Combine("frames", clip.action + "_" + clip.direction) : clip.sourceFrames;
            if (Path.IsPathRooted(relative)) throw new InvalidOperationException("Source frames must be relative to the delivery folder.");
            var root = Path.GetFullPath(inputRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var source = Path.GetFullPath(Path.Combine(root, relative));
            if (!source.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Source frames escape the delivery folder.");
            return source;
        }
        public static void Import(string manifestPath)
        {
            var manifest = JsonUtility.FromJson<ActionPack04Library.Manifest>(File.ReadAllText(manifestPath));
            ActionPack04Library.Validate(manifest);
            var inputRoot = Path.GetDirectoryName(Path.GetFullPath(manifestPath));
            var sources = new Dictionary<string, string[]>();
            // Complete preflight before copying any resource or changing its importer.
            foreach (var clip in manifest.clips)
            {
                var id = clip.action + "_" + clip.direction;
                var folder = ResolveSourceFolder(inputRoot, clip);
                if (!Directory.Exists(folder)) throw new InvalidOperationException("Missing source frames: " + folder);
                var files = Directory.GetFiles(folder, "*.png"); Array.Sort(files, StringComparer.Ordinal);
                if (files.Length != clip.count) throw new InvalidOperationException("Frame count mismatch: " + id);
                foreach (var file in files) ValidateFrame(file);
                sources.Add(id, files);
            }
            foreach (var pair in sources)
            {
                var folder = Root + "/" + pair.Key; Directory.CreateDirectory(folder);
                for (int i = 0; i < pair.Value.Length; i++) File.Copy(pair.Value[i], folder + $"/frame_{i:D4}.png", true);
                // Only this importer's generated frame names can be retired.
                foreach (var file in Directory.GetFiles(folder, "frame_*.png"))
                    if (int.TryParse(Path.GetFileNameWithoutExtension(file).Substring(6), out int number) && number >= pair.Value.Length)
                        AssetDatabase.DeleteAsset(file.Replace('\\', '/'));
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var pair in sources)
                for (int i = 0; i < pair.Value.Length; i++) Configure(Root + "/" + pair.Key + $"/frame_{i:D4}.png");
            File.WriteAllText(Root + "/manifest.json", JsonUtility.ToJson(manifest, true));
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[Action Pack 04] Clips imported. Technical integration does not grant art approval; verify direction, feet, death hold and combat contact frames in Playable.");
        }
        public static void ValidateFrame(string path)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!texture.LoadImage(File.ReadAllBytes(path)) || texture.width != 256 || texture.height != 160)
                    throw new InvalidOperationException("Expected native 256x160 PNG: " + path);
                bool transparent = false, visible = false;
                foreach (var pixel in texture.GetPixels32())
                {
                    if (pixel.a != 0 && pixel.a != 255) throw new InvalidOperationException("Non-binary alpha: " + path);
                    transparent |= pixel.a == 0; visible |= pixel.a == 255;
                }
                if (!transparent || !visible) throw new InvalidOperationException("Frame needs real transparency and a visible subject: " + path);
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }
        private static void Configure(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 48; importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.crunchedCompression = false; importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp; importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 4096; importer.alphaIsTransparency = true;
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom; settings.spritePivot = new Vector2(.5f, .175f);
            settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings);
            var defaults = importer.GetDefaultPlatformTextureSettings();
            defaults.format = TextureImporterFormat.Automatic; defaults.maxTextureSize = 4096;
            defaults.textureCompression = TextureImporterCompression.Uncompressed; defaults.crunchedCompression = false;
            importer.SetPlatformTextureSettings(defaults);
            var desktop = importer.GetPlatformTextureSettings("Standalone");
            if (desktop.overridden)
            {
                desktop.format = TextureImporterFormat.RGBA32; desktop.maxTextureSize = 4096;
                desktop.textureCompression = TextureImporterCompression.Uncompressed; desktop.crunchedCompression = false;
                importer.SetPlatformTextureSettings(desktop);
            }
            importer.SaveAndReimport();
        }
    }
}
