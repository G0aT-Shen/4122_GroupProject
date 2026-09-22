using UnityEngine;

namespace Whisper.Presentation
{
    public sealed class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Range(0f, 1f)] private float smoothing = 0.16f;

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            var current = transform.position;
            var desired = new Vector3(target.position.x, target.position.y, current.z);
            transform.position = Vector3.Lerp(current, desired, 1f - Mathf.Pow(smoothing, Time.deltaTime * 60f));
        }
    }
}
