using System;
using NUnit.Framework;
using UnityEngine;
using Whisper.Presentation;

namespace Whisper.Tests.EditMode
{
    public sealed class CA01EightDirectionLibraryTests
    {
        [TestCase(1f, 0f, "e")]
        [TestCase(1f, 1f, "ne")]
        [TestCase(0f, 1f, "n")]
        [TestCase(-1f, 1f, "nw")]
        [TestCase(-1f, 0f, "w")]
        [TestCase(-1f, -1f, "sw")]
        [TestCase(0f, -1f, "s")]
        [TestCase(1f, -1f, "se")]
        [TestCase(0f, 0f, "e")]
        public void ChoosesEightIndependentDirections(float x, float y, string expected)
        {
            Assert.That(CA01EightDirectionLibrary.GetDirection(new Vector2(x, y)), Is.EqualTo(expected));
        }

        [TestCase(22f, "e")]
        [TestCase(23f, "ne")]
        [TestCase(-22f, "e")]
        [TestCase(-23f, "se")]
        [TestCase(337f, "se")]
        [TestCase(338f, "e")]
        public void QuantizationUsesEightSectorsAndWraps(float degrees, string expected)
        {
            var radians = degrees * Mathf.Deg2Rad;
            Assert.That(CA01EightDirectionLibrary.GetDirection(new Vector2(Mathf.Cos(radians), Mathf.Sin(radians))),
                Is.EqualTo(expected));
        }

        [Test]
        public void NonFiniteFacingIsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CA01EightDirectionLibrary.GetDirection(new Vector2(float.NaN, 0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => CA01EightDirectionLibrary.GetDirection(new Vector2(0, float.PositiveInfinity)));
        }

        [Test]
        public void CompleteManifestPassesAndRoundTrips()
        {
            var manifest = CreateManifest();
            Assert.DoesNotThrow(() => CA01EightDirectionLibrary.ValidateManifest(manifest));
            var roundTrip = JsonUtility.FromJson<CA01EightDirectionLibrary.Manifest>(JsonUtility.ToJson(manifest));
            Assert.DoesNotThrow(() => CA01EightDirectionLibrary.ValidateManifest(roundTrip));
        }

        [Test]
        public void IncompleteDuplicateAndUnknownClipsAreRejected()
        {
            Assert.Throws<InvalidOperationException>(() => CA01EightDirectionLibrary.ValidateManifest(null));
            Rejected(m => Array.Resize(ref m.clips, 23));
            Rejected(m => m.clips[1].name = m.clips[0].name);
            Rejected(m => m.clips[0].name = "attack_f");
            Rejected(m => m.clips[0] = null);
        }

        [Test]
        public void PathsCannotEscapeAliasOrSubstituteLegacySprites()
        {
            Rejected(m => m.clips[0].resource = "CA01EightDirection/../CA01VideoTrial/attack_s");
            Rejected(m => m.clips[0].resource = "CA01EightDirection/attack_e.png");
            Rejected(m => m.clips[0].resource = "CA01EightDirection/attack_w");
            Rejected(m => m.clips[0].resource = "CA01VideoTrial/attack_s");
            Rejected(m => m.clips[0].resource = null);
        }

        [Test]
        public void InvalidGeometryFrameMarkersAndFiniteValuesAreRejected()
        {
            Rejected(m => m.version = 2);
            Rejected(m => m.frameWidth = 128);
            Rejected(m => m.pixelsPerUnit = float.NaN);
            Rejected(m => m.clips[0].width = 128);
            Rejected(m => m.clips[0].pivotX = float.NaN);
            Rejected(m => m.clips[0].pivotY = .5f);
            Rejected(m => m.clips[0].fps = float.PositiveInfinity);
            Rejected(m => m.clips[0].fps = 0);
            Rejected(m => m.clips[0].columns = 0);
            Rejected(m => m.clips[0].columns = 17);
            Rejected(m => m.clips[0].count = int.MaxValue);
            Rejected(m => m.clips[0].contactFrame = 0);
            Rejected(m => m.clips[0].followThroughFrame = 1);
            Rejected(m => m.clips[0].followThroughFrame = 3);
        }

        [Test]
        public void WeaponTipsMustBeCompleteFiniteAndInsideEachFrame()
        {
            Rejected(m => m.clips[0].tipX = null);
            Rejected(m => m.clips[0].tipY = new float[3]);
            Rejected(m => m.clips[0].tipX[0] = float.NaN);
            Rejected(m => m.clips[0].tipY[0] = float.NegativeInfinity);
            Rejected(m => m.clips[0].tipX[0] = -1);
            Rejected(m => m.clips[0].tipX[0] = 256);
            Rejected(m => m.clips[0].tipY[0] = 160);
        }

        [Test]
        public void OneActionsDirectionsCannotMixDifferentTimingRevisions()
        {
            Rejected(m => m.clips[0].fps = 25);
            Rejected(m =>
            {
                m.clips[0].count = 5;
                m.clips[0].tipX = new float[5];
                m.clips[0].tipY = new float[5];
            });
            var manifest = CreateManifest();
            foreach (var clip in manifest.clips)
            {
                clip.count = 8; clip.contactFrame = 3; clip.followThroughFrame = 5;
                clip.tipX = new float[8]; clip.tipY = new float[8];
            }
            Assert.DoesNotThrow(() => CA01EightDirectionLibrary.ValidateManifest(manifest));
            manifest.clips[0].contactFrame = 4;
            Assert.Throws<InvalidOperationException>(() => CA01EightDirectionLibrary.ValidateManifest(manifest));
        }

        [Test]
        public void RetimingLandsOnAuthoredContactAndFollowThrough()
        {
            var spec = new CA01EightDirectionLibrary.ClipSpec { count = 12, contactFrame = 6, followThroughFrame = 8 };
            Assert.That(Sample(spec, -.1f), Is.EqualTo(0));
            Assert.That(Sample(spec, 0f), Is.EqualTo(0));
            Assert.That(Sample(spec, .0625f), Is.EqualTo(3));
            Assert.That(Sample(spec, .125f), Is.EqualTo(6));
            Assert.That(Sample(spec, .1875f), Is.EqualTo(7));
            Assert.That(Sample(spec, .25f), Is.EqualTo(8));
            Assert.That(Sample(spec, .375f), Is.EqualTo(9));
            Assert.That(Sample(spec, .5f), Is.EqualTo(11));
            Assert.That(Sample(spec, 100f), Is.EqualTo(11));
        }

        [Test]
        public void RetimingRemainsMonotonicWithoutReplayingAtTheEnd()
        {
            var spec = new CA01EightDirectionLibrary.ClipSpec { count = 19, contactFrame = 7, followThroughFrame = 12 };
            int previous = -1;
            for (int i = 0; i <= 200; i++)
            {
                int frame = Sample(spec, i / 200f);
                Assert.That(frame, Is.InRange(previous, spec.count - 1));
                previous = frame;
            }
            Assert.That(previous, Is.EqualTo(spec.count - 1));
        }

        [Test]
        public void InvalidCombatPhaseInputsAreRejected()
        {
            var spec = new CA01EightDirectionLibrary.ClipSpec { count = 12, contactFrame = 6, followThroughFrame = 8 };
            Assert.Throws<ArgumentOutOfRangeException>(() => CA01EightDirectionLibrary.SampleFrame(spec, float.NaN, .1f, .1f, .1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => CA01EightDirectionLibrary.SampleFrame(spec, .1f, 0, .1f, .1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => CA01EightDirectionLibrary.SampleFrame(spec, .1f, .1f, .1f, float.PositiveInfinity));
        }

        private static int Sample(CA01EightDirectionLibrary.ClipSpec spec, float time) =>
            CA01EightDirectionLibrary.SampleFrame(spec, time, .125f, .125f, .25f);

        [Test]
        public void RealSpriteSheetAcceptsFootPivotBinaryAlphaAndTransparentPadding()
        {
            using var sheet = new SpriteSheet(5);
            Assert.DoesNotThrow(sheet.Validate);
        }

        [Test]
        public void RealSpriteSheetRejectsPartialAlphaAndOpaquePadding()
        {
            using var sheet = new SpriteSheet(5);
            sheet.Texture.SetPixel(128, sheet.Texture.height - 80, new Color32(255, 255, 255, 128));
            sheet.Texture.Apply();
            Assert.Throws<InvalidOperationException>(sheet.Validate);
            sheet.Texture.SetPixel(128, sheet.Texture.height - 80, Color.white);
            sheet.Texture.SetPixel(256 + 128, 80, Color.white);
            sheet.Texture.Apply();
            Assert.Throws<InvalidOperationException>(sheet.Validate, "An unused atlas cell must not contain pixels.");
        }

        [Test]
        public void RealSpriteSheetRejectsEmptyAndOpaqueBackgroundFrames()
        {
            using var sheet = new SpriteSheet();
            int y = sheet.Texture.height - 80;
            sheet.Texture.SetPixel(128, y, Color.clear);
            sheet.Texture.Apply();
            Assert.Throws<InvalidOperationException>(sheet.Validate);
            var background = new Color32[256 * 160];
            for (int i = 0; i < background.Length; i++) background[i] = new Color32(0, 0, 0, 255);
            sheet.Texture.SetPixels32(0, 0, 256, 160, background);
            sheet.Texture.Apply();
            Assert.Throws<InvalidOperationException>(sheet.Validate);
        }

        [Test]
        public void RealSpriteSheetRejectsFilteringWrappingAndMipmaps()
        {
            using var sheet = new SpriteSheet();
            sheet.Texture.filterMode = FilterMode.Bilinear;
            Assert.Throws<InvalidOperationException>(sheet.Validate);
            sheet.Texture.filterMode = FilterMode.Point;
            sheet.Texture.wrapMode = TextureWrapMode.Repeat;
            Assert.Throws<InvalidOperationException>(sheet.Validate);
            using var mipmapped = new SpriteSheet(4, true);
            Assert.Throws<InvalidOperationException>(mipmapped.Validate);
        }

        [Test]
        public void RealSpriteSheetRejectsMissingMisnamedOrMisregisteredFrames()
        {
            using var sheet = new SpriteSheet();
            var shortArray = new[] { sheet.Frames[0], sheet.Frames[1], sheet.Frames[2] };
            Assert.Throws<InvalidOperationException>(() =>
                CA01EightDirectionLibrary.ValidateSprites(sheet.Manifest, sheet.Spec, shortArray));
            sheet.Frames[0].name = "wrong_direction_000";
            Assert.Throws<InvalidOperationException>(sheet.Validate);
            UnityEngine.Object.DestroyImmediate(sheet.Frames[0]);
            sheet.Frames[0] = Sprite.Create(sheet.Texture, new Rect(0, 0, 256, 160),
                new Vector2(.5f, .5f), 48, 0, SpriteMeshType.FullRect);
            sheet.Frames[0].name = sheet.Spec.name + "_000";
            Assert.Throws<InvalidOperationException>(sheet.Validate, "Centered pivots must not replace the authored foot pivot.");
        }

        // These disposable single-pixel sheets exercise Unity texture import contracts only.
        // They are test data, never character artwork or a production Resources library.
        private sealed class SpriteSheet : IDisposable
        {
            public readonly CA01EightDirectionLibrary.Manifest Manifest = CreateManifest();
            public CA01EightDirectionLibrary.ClipSpec Spec => Manifest.clips[0];
            public readonly Texture2D Texture;
            public readonly Sprite[] Frames;

            public SpriteSheet(int count = 4, bool mipmaps = false)
            {
                Spec.count = count;
                int rows = (count + Spec.columns - 1) / Spec.columns;
                Texture = new Texture2D(256 * Spec.columns, 160 * rows, TextureFormat.RGBA32, mipmaps)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                Texture.SetPixels32(new Color32[Texture.width * Texture.height]);
                Frames = new Sprite[count];
                for (int i = 0; i < count; i++)
                    Texture.SetPixel(i % Spec.columns * 256 + 128,
                        Texture.height - i / Spec.columns * 160 - 80, Color.white);
                Texture.Apply();
                for (int i = 0; i < count; i++)
                {
                    Frames[i] = Sprite.Create(Texture, new Rect(i % Spec.columns * 256,
                        Texture.height - (i / Spec.columns + 1) * 160, 256, 160),
                        new Vector2(.5f, .175f), 48, 0, SpriteMeshType.FullRect);
                    Frames[i].name = Spec.name + "_" + i.ToString("D3");
                }
            }

            public void Validate() => CA01EightDirectionLibrary.ValidateSprites(Manifest, Spec, Frames);
            public void Dispose()
            {
                foreach (var frame in Frames) if (frame != null) UnityEngine.Object.DestroyImmediate(frame);
                UnityEngine.Object.DestroyImmediate(Texture);
            }
        }

        private static void Rejected(Action<CA01EightDirectionLibrary.Manifest> mutate)
        {
            var manifest = CreateManifest();
            mutate(manifest);
            Assert.Throws<InvalidOperationException>(() => CA01EightDirectionLibrary.ValidateManifest(manifest));
        }

        private static CA01EightDirectionLibrary.Manifest CreateManifest()
        {
            var result = new CA01EightDirectionLibrary.Manifest
            { version = 1, frameWidth = 256, frameHeight = 160, pixelsPerUnit = 48, clips = new CA01EightDirectionLibrary.ClipSpec[24] };
            int index = 0;
            foreach (var action in new[] { "attack", "attack2", "attack3" })
                foreach (var direction in new[] { "e", "ne", "n", "nw", "w", "sw", "s", "se" })
                {
                    string name = action + "_" + direction;
                    result.clips[index++] = new CA01EightDirectionLibrary.ClipSpec
                    {
                        name = name, resource = "CA01EightDirection/" + name,
                        width = 256, height = 160, columns = 4, count = 4, fps = 24,
                        pivotX = .5f, pivotY = .175f, contactFrame = 1, followThroughFrame = 2,
                        tipX = new[] { 128f, 140f, 145f, 128f }, tipY = new[] { 80f, 90f, 100f, 80f }
                    };
                }
            return result;
        }
    }
}
