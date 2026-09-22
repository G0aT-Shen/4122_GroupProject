using UnityEngine;
using Whisper.Player;

namespace Whisper.Presentation
{
    public sealed class FacingIndicator : MonoBehaviour
    {
        [SerializeField] private PlayerController controller;
        [SerializeField, Min(0f)] private float distance = 0.58f;

        private void LateUpdate()
        {
            if (controller == null)
            {
                return;
            }

            var facing = controller.Facing.sqrMagnitude > 0.0001f
                ? controller.Facing.normalized
                : Vector2.right;
            transform.localPosition = facing * distance;
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg);
        }
    }
}
