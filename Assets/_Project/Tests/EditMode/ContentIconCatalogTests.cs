using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Whisper.Blessings;
using Whisper.Narrative;
using Whisper.Presentation;

namespace Whisper.Tests
{
    public sealed class ContentIconCatalogTests
    {
        [Serializable] private sealed class Manifest { public Entry[] entries; }
        [Serializable] private sealed class Entry { public string id, category, resource, source, sha256; }

        [Test]
        public void AllThirtyNineAuthoredIconsShipAsUnchangedTransparentSingleSprites()
        {
            var asset = Resources.Load<TextAsset>(ContentIconCatalog.ResourceRoot + "manifest");
            Assert.That(asset, Is.Not.Null);
            var manifest = JsonUtility.FromJson<Manifest>(asset.text);
            Assert.That(manifest.entries.Length, Is.EqualTo(39));
            Assert.That(manifest.entries.Count(e => e.category == "clues"), Is.EqualTo(18));
            Assert.That(manifest.entries.Count(e => e.category == "deities"), Is.EqualTo(3));
            Assert.That(manifest.entries.Count(e => e.category == "blessings"), Is.EqualTo(18));
            var paths = new HashSet<string>();
            foreach (var entry in manifest.entries)
            {
                Assert.That(paths.Add(entry.resource), Is.True, entry.id);
                var sprite = Resources.Load<Sprite>(entry.resource);
                Assert.That(sprite, Is.Not.Null, entry.id);
                Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(512, 512)), entry.id);
                var path = AssetDatabase.GetAssetPath(sprite);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Single), entry.id);
                Assert.That(importer.alphaIsTransparency, Is.True, entry.id);
                Assert.That(importer.mipmapEnabled, Is.False, entry.id);
                Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Bilinear), entry.id);
                Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed), entry.id);
                using var hash = SHA256.Create();
                var actual = BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
                Assert.That(actual, Is.EqualTo(entry.sha256), entry.id + " runtime PNG changed during import.");
                Assert.That(File.ReadAllBytes(path), Is.EqualTo(File.ReadAllBytes(entry.source)), entry.id);
            }
        }

        [Test]
        public void EveryBlessingAndAuthoredClueMapsToItsOwnCatalogIdAndGodsRemainDistinct()
        {
            foreach (var blessing in BlessingCatalog.LoadDefault())
            {
                var sprite = ContentIconCatalog.Blessing(blessing.Id);
                Assert.That(sprite, Is.Not.Null, blessing.Id);
                Assert.That(sprite, Is.SameAs(Resources.Load<Sprite>(ContentIconCatalog.ResourceRoot + "blessings/" + blessing.Id)));
            }
            var narrative = NarrativeCatalog.LoadDefault();
            var manifest = JsonUtility.FromJson<Manifest>(Resources.Load<TextAsset>(ContentIconCatalog.ResourceRoot + "manifest").text);
            foreach (var entry in manifest.entries.Where(e => e.category == "clues"))
            {
                Assert.That(narrative.GetArchive(entry.id), Is.Not.Null, entry.id + " has no narrative archive.");
                Assert.That(ContentIconCatalog.Clue(entry.id), Is.SameAs(Resources.Load<Sprite>(entry.resource)), entry.id);
            }
            var gods = new HashSet<Sprite>();
            foreach (BlessingGod god in Enum.GetValues(typeof(BlessingGod)))
            {
                var sprite = ContentIconCatalog.Deity(god);
                Assert.That(sprite, Is.Not.Null, god.ToString());
                Assert.That(gods.Add(sprite), Is.True, "Each god has distinct authored emblem artwork.");
            }
            Assert.That(ContentIconCatalog.Clue(NarrativeCatalog.NateProfile), Is.Null, "Do not substitute a clue for unrelated profile pages.");
        }
    }
}
