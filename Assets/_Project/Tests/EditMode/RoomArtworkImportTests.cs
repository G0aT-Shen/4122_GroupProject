using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Whisper.Editor;
using Object = UnityEngine.Object;

namespace Whisper.Tests.EditMode
{
    public sealed class RoomArtworkImportTests
    {
        private string _directory;
        private GameObject _root;

        [SetUp]
        public void Setup()
        {
            _directory = "Assets/__RoomArtworkImportTest_" + Guid.NewGuid().ToString("N");
            Directory.CreateDirectory(_directory);
        }

        [TearDown]
        public void Cleanup()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            AssetDatabase.DeleteAsset(_directory);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BothBuildersRepairEnabledPlatformOverrides(bool gameplay)
        {
            var path = CreateTexture("ground", 2112, 96);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            foreach (var platform in new[] { "Standalone", "Android", "iPhone", "WebGL" })
            {
                var settings = importer.GetPlatformTextureSettings(platform);
                settings.overridden = true;
                settings.maxTextureSize = 2048;
                settings.format = platform == "Standalone" ? TextureImporterFormat.DXT5 : TextureImporterFormat.Automatic;
                settings.textureCompression = TextureImporterCompression.Compressed;
                importer.SetPlatformTextureSettings(settings);
            }
            importer.SaveAndReimport();
            var guid = AssetDatabase.AssetPathToGUID(path);

            ImportWithBuilder(path, gameplay);

            importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Assert.That(texture.width, Is.EqualTo(2112), "The enabled Standalone override must not reduce the source image.");
            Assert.That(texture.height, Is.EqualTo(96));
            Assert.That(sprite.bounds.size.x, Is.EqualTo(44f).Within(.0001f));
            Assert.That(sprite.pixelsPerUnit, Is.EqualTo(48));
            Assert.That(importer.isReadable, Is.False);
            foreach (var platform in new[] { "Standalone", "Android", "iPhone", "WebGL" })
            {
                var settings = importer.GetPlatformTextureSettings(platform);
                Assert.That(settings.overridden, Is.True);
                Assert.That(settings.maxTextureSize, Is.EqualTo(4096), platform);
                Assert.That(settings.format, Is.EqualTo(TextureImporterFormat.RGBA32), platform);
                Assert.That(settings.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed), platform);
                Assert.That(settings.crunchedCompression, Is.False, platform);
                Assert.That(settings.allowsAlphaSplitting, Is.False, platform);
            }
            var metadata = File.ReadAllText(path + ".meta");
            ImportWithBuilder(path, gameplay);
            Assert.That(AssetDatabase.AssetPathToGUID(path), Is.EqualTo(guid));
            Assert.That(File.ReadAllText(path + ".meta"), Is.EqualTo(metadata));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void InvalidLayerSetsFailBeforeChangingAnyImporter(bool missing)
        {
            var paths = new[] { "ground", "architecture", "props", "foreground" }
                .Select(layer => CreateTexture(layer, 48, 48)).ToArray();
            if (missing) AssetDatabase.DeleteAsset(paths[3]);
            else
            {
                File.Copy(CreateTexture("wrong-size", 16, 16), paths[3], true);
                AssetDatabase.ImportAsset(paths[3], ImportAssetOptions.ForceSynchronousImport);
            }
            var existing = paths.Where(File.Exists).ToArray();
            var before = existing.Select(path => File.ReadAllText(path + ".meta")).ToArray();

            Assert.Throws<InvalidOperationException>(() => RoomArtworkImporter.ValidateSources(paths, new Vector2Int(48, 48)));

            Assert.That(existing.Select(path => File.ReadAllText(path + ".meta")).ToArray(), Is.EqualTo(before));
        }

        [Test]
        public void PreflightUsesSourceDimensionsEvenWhenImportedTextureIsSmaller()
        {
            var path = CreateTexture("boss", 2496, 96);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var target = importer.GetPlatformTextureSettings("Standalone");
            target.overridden = true;
            target.maxTextureSize = 2048;
            importer.SetPlatformTextureSettings(target);
            importer.SaveAndReimport();
            Assert.That(AssetDatabase.LoadAssetAtPath<Texture2D>(path).width, Is.LessThan(2496));
            var before = File.ReadAllText(path + ".meta");

            Assert.DoesNotThrow(() => RoomArtworkImporter.ValidateSource(path, new Vector2Int(2496, 96)));

            Assert.That(File.ReadAllText(path + ".meta"), Is.EqualTo(before));
        }

        [Test]
        public void CroppedObjectsMustMatchTheirAuthoredRectangle()
        {
            var path = CreateTexture("pillar", 24, 48);
            Assert.DoesNotThrow(() => RoomArtworkImporter.ValidateSource(path, new Vector2Int(24, 48)));
            Assert.Throws<InvalidOperationException>(() => RoomArtworkImporter.ValidateSource(path, new Vector2Int(25, 48)));
        }

        [Test]
        public void OversizedSourceFailsBeforeChangingItsImporter()
        {
            var path = CreateTexture("oversized", 4097, 16);
            var before = File.ReadAllText(path + ".meta");
            Assert.Throws<InvalidOperationException>(() => RoomArtworkImporter.Import(path, false));
            Assert.That(File.ReadAllText(path + ".meta"), Is.EqualTo(before));
        }

        [Test]
        public void GameplayOcclusionLayerStaysReadable()
        {
            var path = CreateTexture("foreground", 96, 48);
            ImportWithBuilder(path, true, true);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            Assert.That(texture.isReadable, Is.True);
            Assert.That(texture.GetPixel(48, 24).a, Is.GreaterThan(.9f));
            Assert.That(_root.transform.GetChild(0).GetComponent<Whisper.Presentation.EntranceLayerOccluder>(), Is.Not.Null);
        }

        [Test]
        public void ImportKeepsDisabledOverridesDisabledAndUsesPixelArtSettings()
        {
            var path = CreateTexture("ground", 96, 48);
            RoomArtworkImporter.Import(path, false);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(importer.mipmapEnabled, Is.False);
            Assert.That(importer.wrapModeU, Is.EqualTo(TextureWrapMode.Clamp));
            Assert.That(importer.wrapModeV, Is.EqualTo(TextureWrapMode.Clamp));
            Assert.That(importer.npotScale, Is.EqualTo(TextureImporterNPOTScale.None));
            Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
            foreach (var platform in new[] { "Standalone", "Android", "iPhone", "WebGL" })
                Assert.That(importer.GetPlatformTextureSettings(platform).overridden, Is.False, platform);
        }

        private void ImportWithBuilder(string path, bool gameplay, bool fade = false)
        {
            if (gameplay)
            {
                if (_root == null) _root = new GameObject("Room import test");
                typeof(RoomExpansionGameplayBuilder).GetMethod("AddLayer", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new object[] { _root, "fixture", path, fade ? 10000 : -10000, Vector2.zero, fade });
            }
            else
            {
                typeof(RoomExpansion48Builder).GetMethod("ImportTexture", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new object[] { path });
            }
        }

        private string CreateTexture(string name, int width, int height)
        {
            var path = _directory + "/" + name + ".png";
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                texture.SetPixels32(new Color32[width * height]);
                texture.SetPixel(width / 2, height / 2, Color.white);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(texture); }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return path;
        }
    }
}
