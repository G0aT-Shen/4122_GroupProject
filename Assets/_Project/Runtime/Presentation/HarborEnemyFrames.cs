using System;
using System.Collections.Generic;
using UnityEngine;

namespace Whisper.Presentation
{
    internal sealed class HarborEnemyFrames
    {
        [Serializable]
        private sealed class Sheet
        {
            public int columns, cell, fps, ppu, footX, footY;
            public Clip[] clips;
        }

        [Serializable]
        internal sealed class Clip
        {
            public string name;
            public int first, count, hit;
        }

        private const string ResourceRoot = "HarborEnemies/";
        private static readonly Dictionary<string, HarborEnemyFrames> Sheets = new();
        private static readonly Dictionary<string, ResourceRequest> PendingTextures = new();
        private readonly Dictionary<string, Clip> _clips = new();
        private readonly Sprite[] _sprites;
        public int Fps { get; }

        private HarborEnemyFrames(string key, Texture2D texture, Sheet data)
        {
            Fps = data.fps;
            var capacity = data.columns * (texture.height / data.cell);
            _sprites = new Sprite[capacity];
            var pivot = new Vector2((float)data.footX / data.cell, 1f - (float)data.footY / data.cell);
            foreach (var clip in data.clips)
            {
                _clips.Add(clip.name, clip);
                for (int i = 0; i < clip.count; i++)
                {
                    int index = clip.first + i;
                    var rect = new Rect(index % data.columns * data.cell,
                        texture.height - (index / data.columns + 1) * data.cell, data.cell, data.cell);
                    var sprite = Sprite.Create(texture, rect, pivot, data.ppu, 0, SpriteMeshType.FullRect);
                    sprite.name = key + "_" + clip.name + "_" + i;
                    _sprites[index] = sprite;
                }
            }
        }

        public static void PreloadTexture(string key)
        {
            if (Sheets.ContainsKey(key) || PendingTextures.ContainsKey(key)) return;
            PendingTextures.Add(key, Resources.LoadAsync<Texture2D>(ResourceRoot + key));
        }

        public static HarborEnemyFrames Load(string key)
        {
            if (Sheets.TryGetValue(key, out var loaded)) return loaded;
            Texture2D texture = null;
            if (PendingTextures.Remove(key, out var request) && request.isDone)
                texture = request.asset as Texture2D;
            if (texture == null) texture = Resources.Load<Texture2D>(ResourceRoot + key);
            var manifest = Resources.Load<TextAsset>(ResourceRoot + key + "-clips");
            var data = manifest != null ? JsonUtility.FromJson<Sheet>(manifest.text) : null;
            if (texture == null || data == null || data.clips == null || data.cell <= 0 || data.columns <= 0 ||
                data.fps <= 0 || data.ppu <= 0 || texture.width != data.columns * data.cell ||
                texture.height % data.cell != 0)
                throw new InvalidOperationException("Missing or invalid Harbor enemy sprite sheet: " + key);
            var capacity = data.columns * (texture.height / data.cell);
            foreach (var clip in data.clips)
                if (clip.first < 0 || clip.count <= 0 || clip.first + clip.count > capacity || clip.hit >= clip.count)
                    throw new InvalidOperationException("Invalid frame range: " + key + "/" + clip.name);
            loaded = new HarborEnemyFrames(key, texture, data);
            Sheets.Add(key, loaded);
            return loaded;
        }

        public Clip Get(string name) => _clips[name];
        public Sprite Frame(Clip clip, int frame) => _sprites[clip.first + Mathf.Clamp(frame, 0, clip.count - 1)];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            foreach (var sheet in Sheets.Values)
                foreach (var sprite in sheet._sprites)
                    if (sprite != null) UnityEngine.Object.Destroy(sprite);
            Sheets.Clear();
            PendingTextures.Clear();
        }
    }
}
