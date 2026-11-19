using System;
using UnityEngine;

namespace Whisper.Presentation
{
    public static class WebbedJuvenileFrames
    {
        public const int FrameCount = 28;
        public const float FramesPerSecond = 24;
        public const int ActiveStartFrame = 14;
        public const int ActiveEndFrame = 17;
        public const float Duration = FrameCount / FramesPerSecond;
        private static Sprite[] _attack;
        private static Sprite _east, _north, _south;
        public static bool Ready
        {
            get
            {
                if (_attack == null)
                {
                    _attack = Resources.LoadAll<Sprite>("WebbedJuvenilePilot/attack_e");
                    Array.Sort(_attack, (a, b) => string.CompareOrdinal(a.name, b.name));
                    _east = Resources.Load<Sprite>("WebbedJuvenilePilot/idle_e");
                    _north = Resources.Load<Sprite>("WebbedJuvenilePilot/idle_n");
                    _south = Resources.Load<Sprite>("WebbedJuvenilePilot/idle_s");
                }
                return _attack.Length == FrameCount && _east != null && _north != null && _south != null;
            }
        }
        public static Sprite Attack(int frame) => Ready ? _attack[Mathf.Clamp(frame, 0, FrameCount - 1)] : null;
        public static Sprite Attack(Vector2 facing, int frame) => Mathf.Abs(facing.y) > Mathf.Abs(facing.x) && WebbedJuvenileMotion.Ready
            ? WebbedJuvenileMotion.Attack(facing,frame) : Attack(frame);
        public static Sprite Idle(Vector2 facing) => !Ready ? null :
            Mathf.Abs(facing.x) >= Mathf.Abs(facing.y) ? _east : facing.y > 0 ? _north : _south;
    }
}
