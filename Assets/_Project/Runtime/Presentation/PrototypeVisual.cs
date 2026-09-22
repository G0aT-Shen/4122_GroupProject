using UnityEngine;

namespace Whisper.Presentation
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PrototypeVisual : MonoBehaviour
    {
        [SerializeField] private Color color = Color.white;
        [SerializeField] private int sortingOrder;

        private static Sprite _squareSprite;

        private void Awake()
        {
            var renderer = GetComponent<SpriteRenderer>();
            renderer.sprite = GetSquareSprite();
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
    }
}
