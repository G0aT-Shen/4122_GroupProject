using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Whisper.Editor;
using Object = UnityEngine.Object;

namespace Whisper.Tests.EditMode
{
    public sealed class DrownedPortRoomArtImportTests
    {
        private string _directory;
        private static readonly string[] Layers = { "ground", "architecture", "props", "foreground" };

        [TearDown]
        public void Cleanup()
        {
            if (_directory != null) AssetDatabase.DeleteAsset(_directory);
        }

        [TestCase(640, 448)]
        [TestCase(704, 480)]
        [TestCase(544, 400)]
        [TestCase(832, 544)]
        public void LegacyArtworkKeepsItsWorldSize(int width, int height)
        {
            var canvas = new Vector2Int(width, height);
            Assert.That(DrownedPortRoomArtImporter.ResolvePixelsPerUnit(canvas,
                Enumerable.Repeat(canvas, 4).ToArray()), Is.EqualTo(16));
        }

        [TestCase(640, 448, 1920, 1344)]
        [TestCase(704, 480, 2112, 1440)]
        [TestCase(544, 400, 1632, 1200)]
        [TestCase(832, 544, 2496, 1632)]
        public void TripleCanvasUses48AndPreservesWorldSize(int width, int height, int visualWidth, int visualHeight)
        {
            var ppu = DrownedPortRoomArtImporter.ResolvePixelsPerUnit(new Vector2Int(width, height),
                Enumerable.Repeat(new Vector2Int(visualWidth, visualHeight), 4).ToArray(), true);
            Assert.That(ppu, Is.EqualTo(48));
            Assert.That(visualWidth / (float)ppu, Is.EqualTo(width / 16f));
            Assert.That(visualHeight / (float)ppu, Is.EqualTo(height / 16f));
        }

        [Test]
        public void MixedLegacyAnd48LayersAreRejected()
        {
            Assert.Throws<InvalidOperationException>(() => DrownedPortRoomArtImporter.ResolvePixelsPerUnit(
                new Vector2Int(640, 448), new[] { new Vector2Int(1920, 1344), new Vector2Int(640, 448),
                    new Vector2Int(1920, 1344), new Vector2Int(1920, 1344) }));
        }

        [TestCase(1280, 896)]
        [TestCase(1920, 1343)]
        [TestCase(0, 0)]
        public void UnexpectedSourceDimensionsAreRejected(int width, int height)
        {
            Assert.Throws<InvalidOperationException>(() => DrownedPortRoomArtImporter.ResolvePixelsPerUnit(
                new Vector2Int(640, 448), Enumerable.Repeat(new Vector2Int(width, height), 4).ToArray()));
        }

        [Test]
        public void InvalidLogicalCanvasAndMissingLayersAreRejected()
        {
            Assert.Throws<ArgumentException>(() => DrownedPortRoomArtImporter.ResolvePixelsPerUnit(
                Vector2Int.zero, new Vector2Int[4]));
            Assert.Throws<ArgumentException>(() => DrownedPortRoomArtImporter.ResolvePixelsPerUnit(
                new Vector2Int(640, 448), new Vector2Int[3]));
        }

        [Test]
        public void Strict48ValidationRejectsLegacyInsteadOfClaimingMigrationComplete()
        {
            var canvas = new Vector2Int(640, 448);
            Assert.Throws<InvalidOperationException>(() => DrownedPortRoomArtImporter.ResolvePixelsPerUnit(
                canvas, Enumerable.Repeat(canvas, 4).ToArray(), true));
        }

        [TestCase(64, 32, 1)]
        [TestCase(640, 448, 3)]
        [TestCase(832, 544, 3)]
        public void RealImportPreservesSourceResolutionWorldBoundsAndUnrelatedFiles(int width, int height, int scale)
        {
            CreateLayers(width * scale, height * scale);
            var metadata = _directory + "/fixture_room.json";
            var collision = _directory + "/fixture_collision.csv";
            File.WriteAllText(metadata, "{\"canvasPx\":[" + width + "," + height + "]}");
            File.WriteAllText(collision, "1,0\n0,1\n");
            var ground = (TextureImporter)AssetImporter.GetAtPath(LayerPath("ground"));
            var desktop = ground.GetPlatformTextureSettings("Standalone");
            desktop.overridden = true;
            desktop.maxTextureSize = 2048;
            desktop.format = TextureImporterFormat.DXT5;
            desktop.textureCompression = TextureImporterCompression.Compressed;
            ground.SetPlatformTextureSettings(desktop);
            ground.SaveAndReimport();
            var preview = _directory + "/preview.png";
            File.Copy(LayerPath("ground"), preview);
            AssetDatabase.ImportAsset(preview, ImportAssetOptions.ForceSynchronousImport);
            var previewMeta = File.ReadAllText(preview + ".meta");
            var ids = Layers.Select(layer => AssetDatabase.AssetPathToGUID(LayerPath(layer))).ToArray();

            var ppu = DrownedPortRoomArtImporter.Import(_directory, "fixture", new Vector2Int(width, height));

            Assert.That(ppu, Is.EqualTo(scale == 3 ? 48 : 16));
            foreach (var layer in Layers)
            {
                var path = LayerPath(layer);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Assert.That(importer.spritePixelsPerUnit, Is.EqualTo(ppu));
                Assert.That(importer.maxTextureSize, Is.GreaterThanOrEqualTo(4096));
                Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
                Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
                Assert.That(importer.mipmapEnabled, Is.False);
                Assert.That(importer.wrapModeU, Is.EqualTo(TextureWrapMode.Clamp));
                Assert.That(importer.wrapModeV, Is.EqualTo(TextureWrapMode.Clamp));
                Assert.That(importer.npotScale, Is.EqualTo(TextureImporterNPOTScale.None));
                Assert.That(texture.width, Is.EqualTo(width * scale));
                Assert.That(texture.height, Is.EqualTo(height * scale));
                Assert.That(sprite.bounds.size.x, Is.EqualTo(width / 16f).Within(.0001f));
                Assert.That(sprite.bounds.size.y, Is.EqualTo(height / 16f).Within(.0001f));
                Assert.That(sprite.bounds.center, Is.EqualTo(Vector3.zero));
            }
            desktop = ((TextureImporter)AssetImporter.GetAtPath(LayerPath("ground")))
                .GetPlatformTextureSettings("Standalone");
            Assert.That(desktop.maxTextureSize, Is.GreaterThanOrEqualTo(4096));
            Assert.That(desktop.format, Is.EqualTo(TextureImporterFormat.RGBA32));
            Assert.That(desktop.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
            Assert.That(File.ReadAllText(preview + ".meta"), Is.EqualTo(previewMeta));
            Assert.That(File.ReadAllText(metadata), Is.EqualTo("{\"canvasPx\":[" + width + "," + height + "]}"));
            Assert.That(File.ReadAllText(collision), Is.EqualTo("1,0\n0,1\n"));

            var metas = Layers.Select(layer => File.ReadAllText(LayerPath(layer) + ".meta")).ToArray();
            DrownedPortRoomArtImporter.Import(_directory, "fixture", new Vector2Int(width, height));
            Assert.That(Layers.Select(layer => File.ReadAllText(LayerPath(layer) + ".meta")).ToArray(), Is.EqualTo(metas));
            Assert.That(Layers.Select(layer => AssetDatabase.AssetPathToGUID(LayerPath(layer))).ToArray(), Is.EqualTo(ids));
        }

        [Test]
        public void InvalidRoomFailsBeforeAnyLayerImporterIsChanged()
        {
            CreateLayers(48, 48);
            WriteTexture(LayerPath("foreground"), 16, 16);
            AssetDatabase.ImportAsset(LayerPath("foreground"), ImportAssetOptions.ForceSynchronousImport);
            var before = Layers.Select(layer => File.ReadAllText(LayerPath(layer) + ".meta")).ToArray();
            Assert.Throws<InvalidOperationException>(() => DrownedPortRoomArtImporter.Import(
                _directory, "fixture", new Vector2Int(16, 16)));
            Assert.That(Layers.Select(layer => File.ReadAllText(LayerPath(layer) + ".meta")).ToArray(), Is.EqualTo(before));
        }

        [Test]
        public void MissingLayerIsRejectedBeforeImport()
        {
            CreateLayers(48, 48);
            AssetDatabase.DeleteAsset(LayerPath("props"));
            Assert.Throws<InvalidOperationException>(() => DrownedPortRoomArtImporter.Validate(
                _directory, "fixture", new Vector2Int(16, 16)));
        }

        private string LayerPath(string layer) => _directory + "/fixture_" + layer + ".png";

        private void CreateLayers(int width, int height)
        {
            _directory = "Assets/__DrownedPortImportTest_" + Guid.NewGuid().ToString("N");
            Directory.CreateDirectory(_directory);
            WriteTexture(LayerPath("ground"), width, height);
            foreach (var layer in Layers.Skip(1)) File.Copy(LayerPath("ground"), LayerPath(layer));
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        private static void WriteTexture(string path, int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                texture.SetPixels32(new Color32[width * height]);
                texture.SetPixel(width / 2, height / 2, Color.white);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(texture); }
        }
    }
}
