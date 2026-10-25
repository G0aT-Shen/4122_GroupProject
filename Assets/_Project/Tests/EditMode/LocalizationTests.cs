using System;
using NUnit.Framework;
using UnityEngine;
using Whisper.Presentation;

namespace Whisper.Tests
{
    public sealed class LocalizationTests
    {
        private bool _hadLanguage;
        private int _language;
        private const string Key = PresentationSettings.Prefix + "Language";
        [SetUp] public void Setup()
        {
            _hadLanguage = PlayerPrefs.HasKey(Key);
            _language = PlayerPrefs.GetInt(Key);
            PresentationSettings.SetLanguage(GameLanguage.English);
        }
        [TearDown] public void Teardown()
        {
            PresentationSettings.SetLanguage((GameLanguage)_language);
            if (!_hadLanguage) PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
        [Test] public void LanguagePersistsAndDoesNotChangeAudioPreferences()
        {
            var volume = PresentationSettings.VoiceVolume;
            Assert.That(PlayerPrefs.GetInt(Key), Is.EqualTo(1));
            PresentationSettings.SetLanguage(GameLanguage.SimplifiedChinese);
            Assert.That(GameLocalization.Translate("设置"), Is.EqualTo("设置"));
            PresentationSettings.SetLanguage(GameLanguage.English);
            Assert.That(GameLocalization.Translate("设置"), Is.EqualTo("Settings"));
            Assert.That(PresentationSettings.VoiceVolume, Is.EqualTo(volume));
        }
        [Test] public void DynamicCountsNestedNamesAndMultipleLinesTranslateWithoutChangingNumbers()
        {
            var count = GameLocalization.Translate("已收录 12 · 未读 3");
            Assert.That(GameLocalization.ContainsChinese(count), Is.False, count);
            Assert.That(count, Does.Contain("12"));
            Assert.That(count, Does.Contain("3"));
            var mixed = GameLocalization.Translate("设置\n燧日：余火未熄，向光而行。");
            Assert.That(GameLocalization.ContainsChinese(mixed), Is.False, mixed);
            Assert.That(mixed, Does.Contain("\n"));
        }
        [Test] public void EnglishVoiceStillRequiresExactSourceTextAndSpeaker()
        {
            var catalog = DialogueVoiceCatalog.FromJson("{\"entries\":[{\"speaker\":\"奈特·沃德\",\"source_text\":\"原句。\",\"text\":\"Original line.\",\"resource\":\"Audio/Dialogue/en/test\"}]}");
            Assert.That(catalog.TryGetResource("player", "原句。", out var path), Is.True);
            Assert.That(path, Is.EqualTo("Audio/Dialogue/en/test"));
            Assert.That(catalog.TryGetResource("player", "改句。", out _), Is.False);
            Assert.That(catalog.TryGetResource("缄夜", "原句。", out _), Is.False);
        }
        [Serializable] private sealed class Document { public Entry[] entries; }
        [Serializable] private sealed class Entry { public string source, text; }
        [Test] public void ShippedEnglishEntriesAreTranslatedAndPlaceholdersRemainPaired()
        {
            Assert.That(GameLocalization.EntryCount, Is.GreaterThan(800));
            foreach (var resource in new[] { "Localization/en_ui", "Localization/en_narrative", "Localization/en_extra" })
            {
                var asset = Resources.Load<TextAsset>(resource);
                Assert.That(asset, Is.Not.Null, resource);
                foreach (var entry in JsonUtility.FromJson<Document>(asset.text).entries)
                {
                    Assert.That(entry.text, Is.Not.Empty, entry.source);
                    Assert.That(GameLocalization.ContainsChinese(entry.text), Is.False, entry.source);
                    var sourceSlots = System.Text.RegularExpressions.Regex.Matches(entry.source, @"\{(\d+)[^{}]*\}");
                    foreach (System.Text.RegularExpressions.Match slot in sourceSlots)
                        Assert.That(entry.text, Does.Match(@"\{" + slot.Groups[1].Value + @"(?:[^{}]*)\}"), entry.source);
                }
            }
        }
    }
}
