using UnityEngine;
using Whisper.Blessings;

namespace Whisper.Presentation
{
    /// <summary>Room-space mist above the environment and behind every screen-space canvas.</summary>
    public sealed class RoomMist : MonoBehaviour
    {
        private Texture2D _texture;
        private Sprite _sprite;

        public static void Create(Transform room, Bounds bounds)
        {
            var layer = new GameObject("Room-wide combat mist");
            layer.transform.SetParent(room, false);
            layer.transform.position = bounds.center;
            layer.transform.localScale = new Vector3(bounds.size.x, bounds.size.y, 1);
            layer.AddComponent<BlessingRevealable>().Configure(BlessingRevealable.RevealKind.FogLayer);
            layer.AddComponent<RoomMist>().Build();
        }

        private void Build()
        {
            const int size = 192;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;
                float drift = Mathf.PerlinNoise(u * 3.8f + 4.1f, v * 7.3f + 1.7f);
                float detail = Mathf.PerlinNoise(u * 9.7f + v * 2f, v * 17f + 18f);
                float density = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.2f, .78f, drift * .78f + detail * .22f));
                var tint = Color.Lerp(new Color(.13f, .22f, .26f), new Color(.36f, .47f, .49f), density);
                tint.a = Mathf.Lerp(.09f, .38f, density);
                pixels[y * size + x] = tint;
            }
            _texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Blue-grey combat mist", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            _texture.SetPixels32(pixels);
            _texture.Apply(false, true);
            _sprite = Sprite.Create(_texture, new Rect(0, 0, size, size), Vector2.one * .5f, size, 0, SpriteMeshType.FullRect);
            var renderer = gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = _sprite;
            renderer.sortingOrder = 3000;
        }

        private void OnDestroy()
        {
            Destroy(_sprite);
            Destroy(_texture);
        }
    }
}
