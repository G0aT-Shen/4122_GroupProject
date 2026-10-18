using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Whisper.Presentation;

namespace Whisper.Editor
{
    /// <summary>Imports the current CA01 frame library used by gameplay and preview assets.</summary>
    public static class CA01VideoTrialBuilder
    {
        public const string Root = "Assets/_Project/Resources/CA01VideoTrial";
        public const string ManifestPath = Root + "/manifest.json";

        [MenuItem("Whisper/CA01/Import Current Frames")]
        public static void Build()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var manifest = ReadManifest();
            foreach (var clip in manifest.clips)
            {
                string path = SheetPath(clip);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Missing video sheet: " + path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.spritePixelsPerUnit = manifest.pixelsPerUnit;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.crunchedCompression = false;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 4096;
                importer.npotScale = TextureImporterNPOTScale.None;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteExtrude = 0;
                importer.SetTextureSettings(settings);
                importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                int rows = Mathf.CeilToInt((float)clip.count / clip.columns);
                if (width != clip.width * clip.columns || height != clip.height * rows)
                    throw new InvalidOperationException(clip.name + " sheet size " + width + "x" + height + " does not match its frame grid.");
                var slices = new SpriteMetaData[clip.count];
                for (int i = 0; i < clip.count; i++)
                    slices[i] = new SpriteMetaData
                    {
                        name = clip.name + "_" + i.ToString("D3"),
                        alignment = (int)SpriteAlignment.Custom,
                        pivot = new Vector2(clip.pivotX, clip.pivotY),
                        rect = new Rect((i % clip.columns) * clip.width, height - (i / clip.columns + 1) * clip.height, clip.width, clip.height)
                    };
#pragma warning disable CS0618
                importer.spritesheet = slices;
#pragma warning restore CS0618
                importer.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[CA01 Motion] " + Validate());
        }

        [MenuItem("Whisper/CA01/Validate Current Frames")]
        public static void ValidateMenu() => Debug.Log("[CA01 Motion] " + Validate());

        public static string Validate()
        {
            var manifest = ReadManifest();
            int frameCount = 0;
            foreach (var clip in manifest.clips)
            {
                string path = SheetPath(clip);
                var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
                if (sprites.Length != clip.count) throw new InvalidOperationException(clip.name + ": expected " + clip.count + " slices, got " + sprites.Length);
                for (int i = 0; i < sprites.Length; i++)
                {
                    var sprite = sprites[i];
                    if (sprite.name != clip.name + "_" + i.ToString("D3") || sprite.texture == null ||
                        sprite.rect.width != clip.width || sprite.rect.height != clip.height ||
                        !Mathf.Approximately(sprite.pixelsPerUnit, manifest.pixelsPerUnit) ||
                        (sprite.pivot - new Vector2(clip.pivotX * clip.width, clip.pivotY * clip.height)).sqrMagnitude > .01f)
                        throw new InvalidOperationException(clip.name + ": invalid frame " + i);
                }
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer.filterMode != FilterMode.Point || importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed)
                    throw new InvalidOperationException(clip.name + ": unexpected texture import settings.");
                frameCount += sprites.Length;
            }
            return "36 current clips / " + frameCount + " frames ready.";
        }

        private static CA01VideoMotionTrial.Manifest ReadManifest()
        {
            if (!File.Exists(ManifestPath)) throw new FileNotFoundException("Video trial manifest is not ready.", ManifestPath);
            var manifest = JsonUtility.FromJson<CA01VideoMotionTrial.Manifest>(File.ReadAllText(ManifestPath));
            if (manifest == null || manifest.version != 1 || manifest.clips == null || manifest.clips.Length != 36 ||
                manifest.frameWidth != 256 || manifest.frameHeight != 160 || !Mathf.Approximately(manifest.pixelsPerUnit, 48))
                throw new InvalidOperationException("Expected manifest v1 with 36 clips, 256x160 frames and 48 pixels per unit.");
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var clip in manifest.clips)
            {
                if (clip == null || string.IsNullOrEmpty(clip.name) || !names.Add(clip.name) ||
                    clip.width != 256 || clip.height != 160 || clip.columns != 4 || clip.count < 1 || clip.fps <= 0 ||
                    !Mathf.Approximately(clip.pivotX, .5f) || !Mathf.Approximately(clip.pivotY, .175f))
                    throw new InvalidOperationException("Invalid or duplicate video trial clip.");
                SheetPath(clip);
            }
            string[] actions = { "idle", "walk", "run", "attack", "attack2", "attack3", "dash", "hit", "death", "interact", "charge", "charge_release" };
            foreach (var action in actions)
                foreach (var direction in new[] { "f", "b", "s" })
                    if (!names.Contains(action + "_" + direction)) throw new InvalidOperationException("Missing clip: " + action + "_" + direction);
            return manifest;
        }

        private static string SheetPath(CA01VideoMotionTrial.ClipSpec clip)
        {
            if (string.IsNullOrEmpty(clip.resource) || !clip.resource.StartsWith("CA01VideoTrial/", StringComparison.Ordinal) ||
                clip.resource.Contains("..") || clip.resource.Contains("\\") || clip.resource.Contains(":"))
                throw new InvalidOperationException("Clip resource must stay inside CA01VideoTrial.");
            return "Assets/_Project/Resources/" + clip.resource + ".png";
        }
    }
}
