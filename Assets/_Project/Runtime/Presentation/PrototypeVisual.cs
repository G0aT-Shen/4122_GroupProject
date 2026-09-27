using UnityEngine;

namespace Whisper.Presentation
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PrototypeVisual : MonoBehaviour
    {
        public enum VisualShape
        {
            Square,
            Diamond
        }

        [SerializeField] private Color color = Color.white;
        [SerializeField] private int sortingOrder;
        [SerializeField] private VisualShape shape;

        private static Sprite _squareSprite;
        private static Sprite _diamondSprite;

        private void Awake()
        {
            var renderer = GetComponent<SpriteRenderer>();
            // A room can replace the prototype graphic before activation.
            // Keep that authored sprite instead of restoring the placeholder.
            if (renderer.sprite != null && renderer.sprite != _squareSprite && renderer.sprite != _diamondSprite)
                return;
            renderer.sprite = shape == VisualShape.Diamond ? GetDiamondSprite() : GetSquareSprite();
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
        }

        private static Sprite GetSquareSprite()
        {
            if (_squareSprite != null)
            {
                return _squareSprite;
            }

            var texture = Texture2D.whiteTexture;
            _squareSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                texture.width);
            _squareSprite.name = "PrototypeSquare";
            _squareSprite.hideFlags = HideFlags.HideAndDontSave;
            return _squareSprite;
        }

        private static Sprite GetDiamondSprite()
        {
            if (_diamondSprite != null)
            {
                return _diamondSprite;
            }

            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "PrototypeDiamondTexture",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var normalizedX = Mathf.Abs((x + 0.5f) / size * 2f - 1f);
                    var normalizedY = Mathf.Abs((y + 0.5f) / size * 2f - 1f);
                    pixels[y * size + x] = normalizedX + normalizedY <= 1f
                        ? new Color32(255, 255, 255, 255)
                        : new Color32(255, 255, 255, 0);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            _diamondSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                size);
            _diamondSprite.name = "PrototypeDiamond";
            _diamondSprite.hideFlags = HideFlags.HideAndDontSave;
            return _diamondSprite;
        }
    }
}
