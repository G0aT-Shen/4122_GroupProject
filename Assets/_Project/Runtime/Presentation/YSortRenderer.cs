using UnityEngine;
using UnityEngine.Rendering;

namespace Whisper.Presentation
{
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class YSortRenderer : MonoBehaviour
    {
        [SerializeField] private int baseOrder = 1000;
        [SerializeField, Min(1f)] private float ordersPerWorldUnit = 100f;
        [SerializeField] private float footOffsetY;

        private SpriteRenderer _renderer;
        private SortingGroup _sortingGroup;

        public float FootY => transform.position.y + footOffsetY;

        public void SetFootOffsetY(float offset)
        {
            footOffsetY = offset;
            RefreshSortingOrder();
        }

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _sortingGroup = GetComponent<SortingGroup>();
            RefreshSortingOrder();
        }

        private void LateUpdate()
        {
            RefreshSortingOrder();
        }

        public void RefreshSortingOrder()
        {
            if (_renderer == null)
            {
                _renderer = GetComponent<SpriteRenderer>();
            }

            var order = CalculateSortingOrder(FootY, baseOrder, ordersPerWorldUnit);
            if (_sortingGroup != null)
            {
                _sortingGroup.sortingOrder = order;
                return;
            }

            _renderer.sortingOrder = order;
        }

        public static int CalculateSortingOrder(float footY, int baseSortingOrder, float orderScale)
        {
            return baseSortingOrder - Mathf.RoundToInt(footY * Mathf.Max(1f, orderScale));
        }
    }
}
