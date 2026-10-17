using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Whisper.Editor
{
    /// <summary>Read-only checks on explicitly selected assets; does not migrate legacy art.</summary>
    public static class Role6AssetAudit
    {
        [Serializable] public sealed class Entry
        {
            public string path;
            public int width, height;
            public float ppu;
            public string[] issues;
        }
        [Serializable] private sealed class Report
        {
            public string checkedUtc, unityVersion;
            public string limitation = "Importer checks only. Material, silhouette, animation and ENV-01–06 require visual review.";
            public Entry[] assets;
        }
        public static Entry Check(string path)
        {
            var issues = new List<string>();
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (importer == null || texture == null)
                return new Entry { path = path, issues = new[] { "Not an imported texture" } };
            if (importer.textureType != TextureImporterType.Sprite) issues.Add("Texture Type must be Sprite");
            if (importer.filterMode != FilterMode.Point) issues.Add("Filter must be Point");
            if (importer.textureCompression != TextureImporterCompression.Uncompressed) issues.Add("Compression must be None");
            if (importer.mipmapEnabled) issues.Add("Mip Maps must be disabled");
            if (importer.wrapMode != TextureWrapMode.Clamp) issues.Add("Wrap must be Clamp");
            if (importer.maxTextureSize < 4096) issues.Add("Max Size must be at least 4096");
            var ui = path.Contains("/UI/");
            if (!ui && !Mathf.Approximately(importer.spritePixelsPerUnit, 48)) issues.Add("Gameplay PPU must be 48; do not fix by rescaling legacy art");
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
            foreach (var sprite in sprites)
            {
                if (sprite.rect.width <= 0 || sprite.rect.height <= 0) issues.Add("Empty sprite rect: " + sprite.name);
                if (path.Contains("chr_hushed_ca01") &&
                    (Vector2.Distance(sprite.pivot, new Vector2(sprite.rect.width * .5f, sprite.rect.height * .175f)) > .1f))
                    issues.Add("CA-01 foot pivot must be (0.5, 0.175): " + sprite.name);
            }
            return new Entry { path = path, width = texture.width, height = texture.height,
                ppu = importer.spritePixelsPerUnit, issues = issues.ToArray() };
        }

        [MenuItem("Whisper/QA/Audit Selected Sprite Assets")]
        public static void AuditSelection()
        {
            var paths = Selection.objects.Select(AssetDatabase.GetAssetPath).Where(path => !string.IsNullOrEmpty(path))
                .Distinct().OrderBy(path => path).ToArray();
            if (paths.Length == 0) { Debug.LogWarning("Select the new sprite textures to audit. No assets were changed."); return; }
            var report = new Report { checkedUtc = DateTime.UtcNow.ToString("O"), unityVersion = Application.unityVersion,
                assets = paths.Select(Check).ToArray() };
            const string output = "docs/evidence/current/role6-asset-audit.json";
            Directory.CreateDirectory(Path.GetDirectoryName(output)); File.WriteAllText(output, JsonUtility.ToJson(report, true));
            var failures = report.assets.Count(entry => entry.issues.Length > 0);
            Debug.Log($"Sprite importer audit: {paths.Length} selected, {failures} need review. {output}. Importers unchanged.");
        }
    }
}
