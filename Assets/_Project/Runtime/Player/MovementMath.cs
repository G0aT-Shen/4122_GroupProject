using UnityEngine;

namespace Whisper.Player
{
    public static class MovementMath
    {
        public static Vector2 Normalize(Vector2 input)
        {
            return Vector2.ClampMagnitude(input, 1f);
        }
    }
}
