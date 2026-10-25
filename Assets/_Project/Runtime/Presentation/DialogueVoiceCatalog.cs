using System;
using System.Collections.Generic;
using UnityEngine;

namespace Whisper.Presentation
{
    /// <summary>Recordings are bound to an exact speaker and text, never to a nearby or stale line.</summary>
    public sealed class DialogueVoiceCatalog
    {
        public const string ResourcePath = "Audio/Dialogue/manifest";
        public const string EnglishResourcePath = "Audio/Dialogue/en/manifest";
        public const string PlayerSpeaker = "奈特·沃德";

        [Serializable]
        private sealed class Document { public int version; public Entry[] entries; }

        [Serializable]
        public sealed class Entry
        {
            public string id, speaker, text, source_text, resource, mode;
        }

        private readonly Dictionary<string, Entry> _entries = new(StringComparer.Ordinal);
        private readonly Dictionary<string, AudioClip> _clips = new(StringComparer.Ordinal);
        public int Count => _entries.Count;

        public static DialogueVoiceCatalog LoadDefault()
            => Load(GameLocalization.Language);

        public static DialogueVoiceCatalog Load(GameLanguage language)
        {
            var asset = Resources.Load<TextAsset>(language == GameLanguage.English ? EnglishResourcePath : ResourcePath);
            return FromJson(asset != null ? asset.text : "");
        }

        public static DialogueVoiceCatalog FromJson(string json)
        {
            var catalog = new DialogueVoiceCatalog();
            if (string.IsNullOrWhiteSpace(json)) return catalog;
            var document = JsonUtility.FromJson<Document>(json);
            if (document?.entries == null) return catalog;
            foreach (var entry in document.entries)
            {
                if (entry == null || string.IsNullOrEmpty(entry.speaker) || string.IsNullOrEmpty(entry.text) ||
                    string.IsNullOrEmpty(entry.resource)) continue;
                var key = Key(entry.speaker, string.IsNullOrEmpty(entry.source_text) ? entry.text : entry.source_text);
                if (catalog._entries.TryGetValue(key, out var previous) && previous.resource != entry.resource)
                    throw new ArgumentException("Conflicting dialogue recordings for speaker/text: " + entry.id);
                catalog._entries[key] = entry;
            }
            return catalog;
        }

        public bool TryGetResource(string speaker, string text, out string resource)
        {
            if (_entries.TryGetValue(Key(speaker, text), out var entry))
            { resource = entry.resource; return true; }
            resource = null;
            return false;
        }

        public AudioClip Resolve(string speaker, string text)
        {
            if (!TryGetResource(speaker, text, out var resource)) return null;
            if (!_clips.TryGetValue(resource, out var clip))
            {
                clip = Resources.Load<AudioClip>(resource);
                _clips[resource] = clip;
            }
            return clip;
        }

        private static string Key(string speaker, string text) => CanonicalSpeaker(speaker) + "\n" + (text ?? "");

        private static string CanonicalSpeaker(string speaker) => (speaker ?? "").Trim() switch
        {
            "player" or "奈特" or "纳撒尼尔·埃利亚斯·沃德" => PlayerSpeaker,
            "夜幕" or "缄夜 / 夜幕" => "缄夜",
            "遂日" => "燧日",
            "深渊" => "噬渊",
            "骸 · 鸟嘴医师" or "落魄医师·骸" => "骸",
            "鸦 · 摆渡人" or "摆渡人·鸦" => "鸦",
            var value => value
        };
    }
}
