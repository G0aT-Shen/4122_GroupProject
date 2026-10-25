using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Whisper.Narrative;
using Whisper.Presentation;

namespace Whisper.Tests
{
    public sealed class DialogueVoiceCatalogTests
    {
        [Serializable]
        private sealed class Manifest { public int version; public DialogueVoiceCatalog.Entry[] entries; }

        [Test]
        public void LookupRequiresTheCorrectSpeakerAndExactCurrentText()
        {
            var catalog = DialogueVoiceCatalog.FromJson("{\"version\":1,\"entries\":[" +
                "{\"id\":\"player\",\"speaker\":\"奈特·沃德\",\"text\":\"听见，不算答应。\",\"resource\":\"Audio/Dialogue/player\"}," +
                "{\"id\":\"night\",\"speaker\":\"缄夜\",\"text\":\"听见，不算答应。\",\"resource\":\"Audio/Dialogue/night\"}]}");
            Assert.That(catalog.TryGetResource("player", "听见，不算答应。", out var player), Is.True);
            Assert.That(player, Is.EqualTo("Audio/Dialogue/player"));
            Assert.That(catalog.TryGetResource("夜幕", "听见，不算答应。", out var night), Is.True);
            Assert.That(night, Is.EqualTo("Audio/Dialogue/night"));
            Assert.That(catalog.TryGetResource("燧日", "听见，不算答应。", out _), Is.False);
            Assert.That(catalog.TryGetResource("奈特·沃德", "听见，不算答应！", out _), Is.False,
                "Changing the script must not replay an obsolete recording.");
            Assert.That(catalog.TryGetResource("奈特·沃德", null, out _), Is.False);
        }

        [Test]
        public void ConflictingRecordingsCannotSilentlyReplaceTheSamePerformance()
        {
            Assert.Throws<ArgumentException>(() => DialogueVoiceCatalog.FromJson(
                "{\"entries\":[{\"speaker\":\"奈特·沃德\",\"text\":\"同一句。\",\"resource\":\"a\"}," +
                "{\"speaker\":\"奈特·沃德\",\"text\":\"同一句。\",\"resource\":\"b\"}]}"));
        }

        [Test]
        public void EveryShippedDialogueMappingLoadsAnIntactNativeRateRecording()
        {
            var asset = Resources.Load<TextAsset>(DialogueVoiceCatalog.ResourcePath);
            Assert.That(asset, Is.Not.Null, "The generated dialogue manifest must ship with the player.");
            var manifest = JsonUtility.FromJson<Manifest>(asset.text);
            Assert.That(manifest.version, Is.EqualTo(1));
            Assert.That(manifest.entries, Is.Not.Empty);
            var catalog = DialogueVoiceCatalog.FromJson(asset.text);
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in manifest.entries)
            {
                Assert.That(new[] { "奈特·沃德", "缄夜", "潮蚀主教", "骸", "鸦", "燧日", "噬渊" }, Does.Contain(entry.speaker), entry.id);
                Assert.That(entry.mode, Is.EqualTo(entry.speaker == "噬渊" ? "nonverbal" : "speech"), entry.id);
                Assert.That(entry.text, Is.Not.Empty, entry.id);
                Assert.That(keys.Add(entry.speaker + "\n" + entry.text), Is.True, entry.id + " duplicates a speaker/text pair.");
                Assert.That(catalog.TryGetResource(entry.speaker, entry.text, out var resource), Is.True, entry.id);
                Assert.That(resource, Is.EqualTo(entry.resource), entry.id);
                var clip = Resources.Load<AudioClip>(resource);
                Assert.That(clip, Is.Not.Null, entry.id);
                Assert.That(clip.channels, Is.EqualTo(1), entry.id);
                var nativeRate = entry.speaker == "燧日" ? 44100 : entry.speaker == "噬渊" ? 32000 : 24000;
                Assert.That(clip.frequency, Is.EqualTo(nativeRate), entry.id);
                Assert.That(clip.length, Is.GreaterThan(.15f), entry.id);
                var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip)) as AudioImporter;
                Assert.That(importer, Is.Not.Null, entry.id);
                Assert.That(importer.defaultSampleSettings.compressionFormat, Is.EqualTo(AudioCompressionFormat.PCM), entry.id);
                Assert.That(importer.defaultSampleSettings.loadType, Is.EqualTo(AudioClipLoadType.DecompressOnLoad), entry.id);
            }
            Assert.That(catalog.Count, Is.EqualTo(keys.Count));
        }

        [Test]
        public void EverySpokenPlayerAndNightLineAcrossAllNarrativeBranchesHasAnExactRecording()
        {
            var narrative = NarrativeCatalog.LoadDefault();
            var voices = DialogueVoiceCatalog.LoadDefault();
            var required = new HashSet<string>(StringComparer.Ordinal);
            var locations = 0;
            void Require(string speaker, string text, string location)
            {
                if (speaker != DialogueVoiceCatalog.PlayerSpeaker && speaker != "缄夜") return;
                Assert.That(voices.TryGetResource(speaker, text, out _), Is.True, location + " / " + speaker + " / " + text);
                required.Add(speaker + "\n" + text);
                locations++;
            }
            void Conversation(GodConversation conversation)
            {
                foreach (var line in conversation.Lines)
                    Require(line.IsPlayer ? DialogueVoiceCatalog.PlayerSpeaker : NarrativeCatalog.GodName(conversation.God),
                        line.Text, conversation.Id);
            }
            foreach (var line in narrative.Lines) Require(line.Speaker, line.Text, line.Id);
            foreach (var conversation in narrative.GodConversations) Conversation(conversation);
            foreach (var exchange in narrative.BlessingAcquisitionConversations)
                foreach (var variant in exchange.Variants) Conversation(variant);
            Assert.That(required.Count, Is.EqualTo(265), "Current spoken speaker/text inventory must remain explicit.");
            Assert.That(locations, Is.EqualTo(267), "Coverage includes acquisition repeat, father-death and sealed variants.");
            var doctorLines = 0;
            foreach (var conversation in DoctorRecordConversationCatalog.LoadDefault().Conversations)
                foreach (var line in conversation.lines)
                {
                    Assert.That(voices.Resolve(line.speaker, line.text), Is.Not.Null, conversation.id + " / " + line.text);
                    doctorLines++;
                }
            Assert.That(doctorLines, Is.EqualTo(14));
            Assert.That(voices.Count, Is.EqualTo(required.Count + 42 + doctorLines + 159), "Existing dialogue, doctor exchange and both supplied deities.");
        }

        [Test]
        public void EverySunAndMawLineIncludingAcquisitionVariantsHasAnExactRecording()
        {
            var narrative = NarrativeCatalog.LoadDefault();
            var voices = DialogueVoiceCatalog.LoadDefault();
            var sun = new HashSet<string>(StringComparer.Ordinal);
            var maw = new HashSet<string>(StringComparer.Ordinal);
            void Check(GodConversation conversation)
            {
                var speaker = NarrativeCatalog.GodName(conversation.God);
                if (speaker != "燧日" && speaker != "噬渊") return;
                foreach (var line in conversation.Lines)
                {
                    if (line.IsPlayer) continue;
                    Assert.That(voices.Resolve(speaker, line.Text), Is.Not.Null, conversation.Id + " / " + line.Text);
                    (speaker == "燧日" ? sun : maw).Add(line.Text);
                }
            }
            foreach (var conversation in narrative.GodConversations) Check(conversation);
            foreach (var acquisition in narrative.BlessingAcquisitionConversations)
                foreach (var variant in acquisition.Variants) Check(variant);
            Assert.That(sun.Count, Is.EqualTo(80));
            Assert.That(maw.Count, Is.EqualTo(79));
            Assert.That(voices.TryGetResource("遂日", "余火未熄，向光而行。", out var originalSun), Is.True);
            Assert.That(originalSun, Is.EqualTo("Audio/Harbor/whisper_sun"));
            Assert.That(voices.TryGetResource("深渊", "呃啊啊啊啊啊", out var charonMaw), Is.True);
            Assert.That(charonMaw, Is.EqualTo("Audio/Harbor/whisper_maw"));
        }

        [Test]
        public void CurrentMawDefaultMatchesThePreparedLocalCharonSource()
        {
            var clip = Resources.Load<AudioClip>("Audio/Harbor/whisper_maw");
            Assert.That(clip, Is.Not.Null);
            using var sha = System.Security.Cryptography.SHA256.Create();
            var digest = BitConverter.ToString(sha.ComputeHash(System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(clip))))
                .Replace("-", "").ToLowerInvariant();
            Assert.That(digest, Is.EqualTo("6b8a1771f052918f3ccc97fb82e4cbd985223fbc0e603f5156a5cb4e0539e8be"),
                "The default uses the prepared local Hades 1 Charon_0016 recording with constant gain only.");
        }

        [Test]
        public void EveryBishopBranchHasAnExactRecordingForItsOwnSpeaker()
        {
            var narrative = NarrativeCatalog.LoadDefault();
            var voices = DialogueVoiceCatalog.LoadDefault();
            var count = 0;
            foreach (var line in narrative.Lines)
            {
                if (line.Speaker != "潮蚀主教") continue;
                Assert.That(voices.TryGetResource(line.Speaker, line.Text, out var resource), Is.True, line.Id);
                Assert.That(resource, Does.StartWith("Audio/Dialogue/bishop_"), line.Id);
                Assert.That(voices.Resolve(line.Speaker, line.Text), Is.Not.Null, line.Id);
                count++;
            }
            Assert.That(count, Is.EqualTo(32), "Arrival, repeat, father-death and sealed stage branches are all voiced.");
        }
    }
}
