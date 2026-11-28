using System;
using System.Linq;
using NUnit.Framework;
using Whisper.Presentation;

namespace Whisper.Tests.EditMode
{
    public sealed class ActionPack04LibraryTests
    {
        [TestCase(1, 0, "e")] [TestCase(1, 1, "ne")] [TestCase(0, 1, "n")]
        [TestCase(-1, 1, "nw")] [TestCase(-1, 0, "w")] [TestCase(-1, -1, "sw")]
        [TestCase(0, -1, "s")] [TestCase(1, -1, "se")] [TestCase(0, 0, "s")]
        public void FacingResolvesToEightIndependentDirections(float x, float y, string direction)
            => Assert.That(ActionPack04Library.Direction(x, y), Is.EqualTo(direction));

        private static ActionPack04Library.Manifest Complete()
        {
            return new ActionPack04Library.Manifest
            {
                version = 1, keyframesApproved = true,
                clips = new[] { "e", "ne", "n", "nw", "w", "sw", "s", "se" }.Select(direction =>
                    new ActionPack04Library.ClipSpec { action = "death", direction = direction,
                        resource = "ActionPack04/death_" + direction, fps = 12, count = 8, approved = true }).ToArray()
            };
        }
        [Test] public void AnApprovedEightDirectionActionPasses() => Assert.DoesNotThrow(() => ActionPack04Library.Validate(Complete()));
        [Test] public void MissingDirectionsAndDuplicateDirectionsFail()
        {
            var manifest = Complete(); manifest.clips = manifest.clips.Take(7).ToArray();
            Assert.Throws<InvalidOperationException>(() => ActionPack04Library.Validate(manifest));
            manifest = Complete(); manifest.clips[7] = manifest.clips[0];
            Assert.Throws<InvalidOperationException>(() => ActionPack04Library.Validate(manifest));
        }
        [Test] public void UnapprovedKeyframesAndClipsFail()
        {
            var manifest = Complete(); manifest.keyframesApproved = false;
            Assert.Throws<InvalidOperationException>(() => ActionPack04Library.Validate(manifest));
            manifest = Complete(); manifest.clips[0].approved = false;
            Assert.Throws<InvalidOperationException>(() => ActionPack04Library.Validate(manifest));
        }
        [Test] public void AttackContactMarkersMustBeInsideTheDeliveredFrames()
        {
            var manifest = Complete();
            foreach (var clip in manifest.clips)
            { clip.action = "rend"; clip.resource = "ActionPack04/rend_" + clip.direction; clip.contactFrame = 6; clip.activeEndFrame = 8; }
            Assert.Throws<InvalidOperationException>(() => ActionPack04Library.Validate(manifest));
        }
        [Test] public void TechnicalIntegrationDoesNotForgeArtApproval()
        {
            var manifest = Complete(); manifest.version = 2; manifest.keyframesApproved = false; manifest.integrationReady = true;
            foreach (var clip in manifest.clips) { clip.approved = false; clip.integrationReady = true; }
            Assert.DoesNotThrow(() => ActionPack04Library.Validate(manifest));
            Assert.That(manifest.keyframesApproved, Is.False);
            foreach (var clip in manifest.clips) Assert.That(clip.approved, Is.False);
        }
        [Test] public void CandidateIntegrationRequiresExplicitDeliveryAndClipReadiness()
        {
            var manifest = Complete(); manifest.version = 2; manifest.keyframesApproved = false;
            Assert.Throws<InvalidOperationException>(() => ActionPack04Library.Validate(manifest));
            manifest.integrationReady = true; manifest.clips[0].approved = false;
            Assert.Throws<InvalidOperationException>(() => ActionPack04Library.Validate(manifest));
        }
        [Test] public void AttackMarkersCannotEscapeTheTrimmedVisualSpan()
        {
            var manifest = Complete();
            foreach (var clip in manifest.clips)
            { clip.action = "rend"; clip.resource = "ActionPack04/rend_" + clip.direction; clip.startFrame = 3; clip.endFrame = 7; clip.contactFrame = 2; clip.activeEndFrame = 6; }
            Assert.Throws<InvalidOperationException>(() => ActionPack04Library.Validate(manifest));
        }
    }
}
