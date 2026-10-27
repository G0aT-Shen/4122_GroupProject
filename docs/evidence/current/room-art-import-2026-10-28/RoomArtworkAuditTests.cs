using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Whisper.Editor;
using Whisper.Levels;
using Object = UnityEngine.Object;

// Runs only in the disposable source/asset-copy validation project, never in the user's project.
namespace Whisper.Tests.EditMode
{
    public sealed class RoomArtworkAuditTests
    {
        private const string Root = RoomExpansion48Builder.ArtRoot;
        [Serializable] private sealed class Pack { public Room[] rooms; }
        [Serializable] private sealed class Room { public string id; public int[] canvasPx; }
        [Serializable] private sealed class Slices { public int[] canvasPx; public Piece[] pieces; }
        [Serializable] private sealed class Piece { public string file; public int[] rect; }

        [Test]
        public void ActiveSourcesAndGameplayPreflightPassForAllElevenRooms()
        {
            var pack = JsonUtility.FromJson<Pack>(File.ReadAllText(Root + "/manifest.json"));
            var checkedPaths = new HashSet<string>();
            foreach (var room in pack.rooms)
            {
                var expected = new Vector2Int(room.canvasPx[0], room.canvasPx[1]);
                foreach (var layer in new[] { "ground", "architecture", "props", "foreground", "composite", "plate_reference" })
                    Check(Root + "/" + room.id + "/" + layer + ".png", expected, checkedPaths);
                var folder = Root + "/GameplaySprites/" + room.id;
                var slices = JsonUtility.FromJson<Slices>(File.ReadAllText(folder + "/slices.json"));
                foreach (var layer in new[] { "architecture", "props", "foreground" })
                    Check(folder + "/" + layer + ".png", new Vector2Int(slices.canvasPx[0], slices.canvasPx[1]), checkedPaths);
                foreach (var piece in slices.pieces)
                    Check(folder + "/" + piece.file,
                        new Vector2Int(piece.rect[2] - piece.rect[0], piece.rect[3] - piece.rect[1]), checkedPaths);
                typeof(RoomExpansionGameplayBuilder).GetMethod("ValidateRoomSources", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new object[] { room.id });
            }
            Assert.That(pack.rooms.Length, Is.EqualTo(11));
            Assert.That(checkedPaths.Count, Is.EqualTo(175));
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void BuildersRejectLateRoomBeforeChangingEarlierRoomOrScene(bool gameplay, bool missing)
        {
            var first = Root + "/" + CampaignRoomCatalog.ExpansionIds[0] + "/ground.png";
            var invalid = gameplay ? Root + "/GameplaySprites/boss_01_drowned_cathedral/props.png" :
                Root + "/boss_01_drowned_cathedral/foreground.png";
            var originalPng = File.ReadAllBytes(invalid);
            var originalInvalidMeta = File.ReadAllBytes(invalid + ".meta");
            var originalFirstMeta = File.ReadAllBytes(first + ".meta");
            try
            {
                var firstImporter = (TextureImporter)AssetImporter.GetAtPath(first);
                firstImporter.spritePixelsPerUnit = 17;
                firstImporter.SaveAndReimport();
                if (missing) AssetDatabase.DeleteAsset(invalid);
                else
                {
                    var texture = new Texture2D(16, 16);
                    try { File.WriteAllBytes(invalid, texture.EncodeToPNG()); }
                    finally { Object.DestroyImmediate(texture); }
                    AssetDatabase.ImportAsset(invalid, ImportAssetOptions.ForceSynchronousImport);
                }
                var snapshots = Directory.GetFiles(Root, "*", SearchOption.AllDirectories)
                    .Where(path => path.EndsWith(".png.meta") || path.EndsWith(".prefab"))
                    .ToDictionary(path => path, File.ReadAllBytes);
                var scene = SceneManager.GetActiveScene();
                Assert.Throws<InvalidOperationException>(() =>
                {
                    if (gameplay) RoomExpansionGameplayBuilder.Build();
                    else RoomExpansion48Builder.Build();
                });
                foreach (var entry in snapshots)
                    Assert.That(File.ReadAllBytes(entry.Key), Is.EqualTo(entry.Value), entry.Key);
                Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(scene));
            }
            finally
            {
                File.WriteAllBytes(invalid, originalPng);
                File.WriteAllBytes(invalid + ".meta", originalInvalidMeta);
                File.WriteAllBytes(first + ".meta", originalFirstMeta);
                AssetDatabase.ImportAsset(invalid, ImportAssetOptions.ForceSynchronousImport);
                AssetDatabase.ImportAsset(first, ImportAssetOptions.ForceSynchronousImport);
            }
        }

        private static void Check(string path, Vector2Int expected, HashSet<string> checkedPaths)
        {
            RoomArtworkImporter.ValidateSource(path, expected);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            Assert.That(sprite, Is.Not.Null, path);
            Assert.That(sprite.pixelsPerUnit, Is.EqualTo(48), path);
            Assert.That(texture.width, Is.EqualTo(expected.x), path);
            Assert.That(texture.height, Is.EqualTo(expected.y), path);
            Assert.That(sprite.bounds.size.x, Is.EqualTo(expected.x / 48f).Within(.0001f), path);
            Assert.That(sprite.bounds.size.y, Is.EqualTo(expected.y / 48f).Within(.0001f), path);
            checkedPaths.Add(path);
        }
    }
}
