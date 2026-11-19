using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Whisper.Editor;

namespace Whisper.Tests.EditMode
{
    public sealed class ActionPack04ImporterTests
    {
        [TestCase("../outside")]
        [TestCase("frames/../../outside")]
        public void DeliveryCannotReadFramesOutsideItsOwnDirectory(string relative)
        {
            var root = Path.Combine(Path.GetTempPath(), "WhisperPack04-input");
            Assert.Throws<InvalidOperationException>(() => ActionPack04Importer.ResolveSourceFolder(root,
                new Whisper.Presentation.ActionPack04Library.ClipSpec { sourceFrames = relative }));
        }
        [Test] public void VersionedSourcesWithinTheDeliveryDirectoryAreSupported()
        {
            var root = Path.Combine(Path.GetTempPath(), "WhisperPack04-input");
            var folder = ActionPack04Importer.ResolveSourceFolder(root,
                new Whisper.Presentation.ActionPack04Library.ClipSpec { sourceFrames = "videos/H-rend-ne/v3/frames" });
            Assert.That(folder, Is.EqualTo(Path.GetFullPath(Path.Combine(root, "videos/H-rend-ne/v3/frames"))));
        }
        [TestCase(256, 160, 255, true, true)]
        [TestCase(512, 320, 255, true, false)]
        [TestCase(256, 160, 128, true, false)]
        [TestCase(256, 160, 255, false, false)]
        [TestCase(256, 160, 0, true, false)]
        public void FrameAdmissionRejectsWrongSizeSoftAlphaAndEmptyOrOpaqueFrames(
            int width, int height, int subjectAlpha, bool transparentBackground, bool valid)
        {
            var path = Path.Combine(Path.GetTempPath(), "WhisperPack04-" + Guid.NewGuid().ToString("N") + ".png");
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                var pixels = new Color32[width * height];
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = new Color32(20, 30, 40, transparentBackground ? (byte)0 : (byte)255);
                pixels[pixels.Length / 2] = new Color32(80, 90, 100, (byte)subjectAlpha);
                texture.SetPixels32(pixels); texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                if (valid) Assert.DoesNotThrow(() => ActionPack04Importer.ValidateFrame(path));
                else Assert.Throws<InvalidOperationException>(() => ActionPack04Importer.ValidateFrame(path));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
