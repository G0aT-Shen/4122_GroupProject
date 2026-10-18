using System;
using System.IO;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Whisper.Editor;
using Whisper.Presentation;
using Object = UnityEngine.Object;

namespace Whisper.Tests.EditMode
{
    public sealed class PixelVfxTrialAssetTests
    {
        [Serializable] private sealed class BlessingEntry { public string id, resource, acquisition; }
        [Serializable] private sealed class BlessingManifest { public BlessingEntry[] entries; }

        [Test]
        public void AllBlessingMappingsResolveInTheCurrentEffectLibrary()
        {
            var asset = Resources.Load<TextAsset>("PixelVfxTrial/blessing-vfx");
            Assert.That(asset, Is.Not.Null);
            var entries = JsonUtility.FromJson<BlessingManifest>(asset.text).entries;
            Assert.That(entries.Length, Is.EqualTo(18));
            var ids = new HashSet<string>();
            foreach (var entry in entries)
            {
                Assert.That(ids.Add(entry.id), Is.True, "Duplicate blessing mapping: " + entry.id);
                Assert.That(PixelVfxLibrary.Load(entry.resource), Is.Not.Null, entry.id + ": combat effect");
                Assert.That(PixelVfxLibrary.Load(entry.acquisition), Is.Not.Null, entry.id + ": acquisition effect");
            }
        }

        [Test]
        public void SourceSheetsHaveHardAlphaAndVisiblePixelArt()
        {
            var manifest = PixelVfxTrialBuilder.ReadManifest();
            foreach (var clip in manifest.clips)
            {
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    Assert.That(ImageConversion.LoadImage(texture, File.ReadAllBytes(PixelVfxTrialBuilder.SheetPath(clip))),
                        Is.True, clip.name + ": invalid PNG");
                    Assert.That(texture.width, Is.EqualTo(clip.width * clip.columns), clip.name);
                    Assert.That(texture.height, Is.EqualTo(clip.height * Mathf.CeilToInt((float)clip.count / clip.columns)), clip.name);
                    var pixels = texture.GetPixels32();
                    int visible = 0;
                    for (int i = 0; i < pixels.Length; i++)
                    {
                        if (pixels[i].a != 0 && pixels[i].a != 255)
                            Assert.Fail(clip.name + ": soft alpha " + pixels[i].a + " at source pixel " + i);
                        if (pixels[i].a == 255) visible++;
                    }
                    Assert.That(visible, Is.GreaterThan(0), clip.name + ": empty effect sheet");
                    Assert.That(visible, Is.LessThan(pixels.Length), clip.name + ": effect has no transparent background");
                }
                finally { Object.DestroyImmediate(texture); }
            }
        }

        [Test]
        public void RuntimeResourcesPreserveNativeSizeCenterPivotAndRowMajorFrames()
        {
            var manifest = PixelVfxTrialBuilder.ReadManifest();
            foreach (var clip in manifest.clips)
            {
                var importer = AssetImporter.GetAtPath(PixelVfxTrialBuilder.SheetPath(clip)) as TextureImporter;
                Assert.That(importer, Is.Not.Null, clip.name);
                Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point), clip.name);
                Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed), clip.name);
                Assert.That(importer.mipmapEnabled, Is.False, clip.name);
                Assert.That(importer.wrapMode, Is.EqualTo(TextureWrapMode.Clamp), clip.name);
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                Assert.That(settings.spriteMeshType, Is.EqualTo(SpriteMeshType.FullRect), clip.name);
                var frames = Resources.LoadAll<Sprite>(clip.resource);
                Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
                Assert.That(frames.Length, Is.EqualTo(clip.count), clip.name + ": runtime frame count");
                for (int i = 0; i < frames.Length; i++)
                {
                    var sprite = frames[i];
                    Assert.That(sprite.name, Is.EqualTo(clip.name + "_" + i.ToString("D3")));
                    Assert.That(sprite.pixelsPerUnit, Is.EqualTo(48));
                    Assert.That(sprite.pivot, Is.EqualTo(new Vector2(clip.width / 2, clip.height / 2)), sprite.name);
                    int rows = Mathf.CeilToInt((float)clip.count / clip.columns);
                    Assert.That(sprite.rect, Is.EqualTo(new Rect(i % clip.columns * clip.width,
                        (rows - i / clip.columns - 1) * clip.height, clip.width, clip.height)), sprite.name);
                    Assert.That((Vector2)sprite.bounds.size, Is.EqualTo(new Vector2(clip.width / 48f, clip.height / 48f)), sprite.name);
                }
            }
        }
    }
}
