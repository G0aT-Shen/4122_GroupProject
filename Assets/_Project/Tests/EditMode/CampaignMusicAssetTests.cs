using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Whisper.Presentation;

namespace Whisper.Tests
{
    public sealed class CampaignMusicAssetTests
    {
        [TestCase("exploration", 80f)]
        [TestCase("combat", 80f)]
        [TestCase("boss_initial", 120f)]
        [TestCase("boss_transformed", 175.2381f)]
        public void CampaignCueResolvesWithItsFullDurationAndStreamingImport(string name, float seconds)
        {
            var clip = Resources.Load<AudioClip>(CampaignMusic.ResourceRoot + name);
            Assert.That(clip, Is.Not.Null, name + " must resolve in a built player through Resources.");
            Assert.That(clip.length, Is.EqualTo(seconds).Within(.02f), name);
            Assert.That(clip.frequency, Is.EqualTo(48000), name);
            Assert.That(clip.channels, Is.EqualTo(2), name);
            var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip)) as AudioImporter;
            Assert.That(importer, Is.Not.Null, name);
            var settings = importer.defaultSampleSettings;
            Assert.That(settings.loadType, Is.EqualTo(AudioClipLoadType.Streaming), name);
            Assert.That(settings.compressionFormat, Is.EqualTo(AudioCompressionFormat.Vorbis), name);
            Assert.That(settings.quality, Is.EqualTo(1f).Within(.001f), name);
            Assert.That(importer.loadInBackground, Is.True, name);
            Assert.That(importer.forceToMono, Is.False, name);
        }
    }
}
