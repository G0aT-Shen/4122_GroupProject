using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Whisper.Tests.EditMode
{
    public sealed class EntranceSampleAssetTests
    {
        private const string PreviewRoot = "Assets/_Project/Art/Levels/DrownedPortL01_25D/preview/entrance_ppu48_sample/";

        [TestCase("ground", 192, 192)]
        [TestCase("architecture", 192, 192)]
        [TestCase("props", 192, 192)]
        [TestCase("foreground", 192, 192)]
        [TestCase("composite", 192, 192)]
        [TestCase("palette", 528, 24)]
        public void ImportedSamplePreservesNativePixelsAndPpu48(string name, int width, int height)
        {
            var path = PreviewRoot + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Assert.That(importer, Is.Not.Null, path);
            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite), path);
            Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Single), path);
            Assert.That(importer.spritePixelsPerUnit, Is.EqualTo(48), path);
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point), path);
            Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed), path);
            Assert.That(importer.mipmapEnabled, Is.False, path);
            Assert.That(importer.wrapMode, Is.EqualTo(TextureWrapMode.Clamp), path);
            Assert.That(importer.npotScale, Is.EqualTo(TextureImporterNPOTScale.None), path);
            Assert.That(importer.maxTextureSize, Is.GreaterThanOrEqualTo(4096), path);

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Assert.That(sprite, Is.Not.Null, path);
            Assert.That(sprite.texture.width, Is.EqualTo(width), path);
            Assert.That(sprite.texture.height, Is.EqualTo(height), path);
            Assert.That(sprite.rect, Is.EqualTo(new Rect(0, 0, width, height)), path);
            Assert.That(sprite.pixelsPerUnit, Is.EqualTo(48), path);
            Assert.That((Vector2)sprite.bounds.size, Is.EqualTo(new Vector2(width / 48f, height / 48f)), path);
        }
    }
}
