using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    public sealed class ActionPack04ResourcesPlayModeTests
    {
        [UnityTest] public IEnumerator C12DedicatedActorsHaveMatchingFootPivots()
        {
            foreach (var actor in new[] { "hero", "doctor" })
            {
                var frames = Resources.LoadAll<Sprite>("ActionPack04/C12/" + actor);
                System.Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
                Assert.That(frames.Length, Is.EqualTo(actor == "hero" ? 8 : 121));
                foreach (var frame in frames)
                {
                    Assert.That(frame.texture.filterMode, Is.EqualTo(FilterMode.Point));
                    Assert.That(frame.texture.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
                    Assert.That(frame.texture.mipmapCount, Is.EqualTo(1));
                    Assert.That(frame.pixelsPerUnit, Is.EqualTo(48));
                    Assert.That(frame.pivot.x, Is.EqualTo(actor == "hero" ? 128 : 80).Within(.001));
                    Assert.That(frame.pivot.y, Is.EqualTo(actor == "hero" ? 28 : 20).Within(.001));
                }
                yield return null;
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator InstalledClipsHaveIndependentDirectionsAndUsableSpriteImportSettings()
        {
            var text = Resources.Load<TextAsset>("ActionPack04/manifest");
            Assert.That(text, Is.Not.Null);
            var manifest = JsonUtility.FromJson<ActionPack04Library.Manifest>(text.text);
            Assert.DoesNotThrow(() => ActionPack04Library.Validate(manifest));
            Assert.That(manifest.clips.Length, Is.EqualTo(32));
            foreach (var spec in manifest.clips)
            {
                var facing = spec.direction switch
                {
                    "e" => new Vector2(1, 0), "ne" => new Vector2(1, 1), "n" => new Vector2(0, 1),
                    "nw" => new Vector2(-1, 1), "w" => new Vector2(-1, 0), "sw" => new Vector2(-1, -1),
                    "s" => new Vector2(0, -1), _ => new Vector2(1, -1)
                };
                Assert.That(ActionPack04Library.TryGet(spec.action, facing, out var clip), Is.True, spec.resource);
                Assert.That(clip.Spec.direction, Is.EqualTo(spec.direction));
                Assert.That(clip.Frames.Length, Is.EqualTo(spec.count));
                var frame = clip.Frames[spec.contactFrame >= 0 ? spec.contactFrame : 0];
                Assert.That(frame.name, Is.EqualTo($"frame_{(spec.contactFrame >= 0 ? spec.contactFrame : 0):D4}"));
                Assert.That(frame.texture.filterMode, Is.EqualTo(FilterMode.Point));
                Assert.That(frame.texture.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
                Assert.That(frame.texture.mipmapCount, Is.EqualTo(1));
                Assert.That(frame.pixelsPerUnit, Is.EqualTo(48));
                Assert.That(frame.pivot, Is.EqualTo(new Vector2(128, 28)));
                yield return null;
            }
            LogAssert.NoUnexpectedReceived();
        }
    }
}
