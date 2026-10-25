using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Whisper.Presentation;

namespace Whisper.Tests
{
    public sealed class HarborAudioAssetTests
    {
        [Test]
        public void ShippedAudioResolvesAtRuntimeWithStreamingSeaAndLowLatencyShortClips()
        {
            var names = new[] { "sea_loop", "harbor_creak", "distant_bell",
                "hook_pull_01", "hook_pull_02", "hook_pull_03",
                "hook_release_01", "hook_release_02", "hook_release_03",
                "whisper_sun", "whisper_night", "whisper_maw" };
            foreach (var name in names)
            {
                var clip = Resources.Load<AudioClip>(HarborSoundscape.ResourceRoot + name);
                Assert.That(clip, Is.Not.Null, name + " must resolve through the player's Resources path.");
                // Preserve each selected performance's native rate and channel count.
                var approvedVoice = name.StartsWith("whisper_");
                var expectedRate = name == "whisper_sun" ? 44100 : name == "whisper_night" ? 24000 : name == "whisper_maw" ? 32000 : 48000;
                var expectedChannels = name.StartsWith("hook_") || approvedVoice ? 1 : 2;
                Assert.That(clip.frequency, Is.EqualTo(expectedRate), name);
                Assert.That(clip.channels, Is.EqualTo(expectedChannels), name);
                Assert.That(clip.length, Is.GreaterThan(.25f), name);
                var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip)) as AudioImporter;
                Assert.That(importer, Is.Not.Null, name);
                var settings = importer.defaultSampleSettings;
                var sea = name == "sea_loop";
                Assert.That(settings.loadType, Is.EqualTo(sea ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad), name);
                Assert.That(settings.compressionFormat, Is.EqualTo(sea ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM), name);
                Assert.That(importer.loadInBackground, Is.EqualTo(sea), name);
            }
        }
    }
}
