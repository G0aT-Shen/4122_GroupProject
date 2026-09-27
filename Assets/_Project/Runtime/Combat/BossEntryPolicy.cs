using System;
using Whisper.Core;

namespace Whisper.Combat
{
    public readonly struct BossEntryDecision
    {
        public int ClearedRooms { get; }
        public int? SanAtOpen { get; }
        public bool CanEnter { get; }

        internal BossEntryDecision(int clearedRooms, int? sanAtOpen, bool canEnter)
        {
            ClearedRooms = clearedRooms;
            SanAtOpen = sanAtOpen;
            CanEnter = canEnter;
        }
    }

    public static class BossEntryPolicy
    {
        public const int MinimumClearedRooms = 3;

        public static BossEntryDecision Capture(int clearedRooms, Func<int> readCurrentSan)
        {
            if (clearedRooms < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(clearedRooms));
            }

            if (clearedRooms < MinimumClearedRooms)
            {
                return new BossEntryDecision(clearedRooms, null, false);
            }

            if (readCurrentSan == null)
            {
                throw new ArgumentNullException(nameof(readCurrentSan));
            }

            var san = readCurrentSan();
            return new BossEntryDecision(clearedRooms, san, BossSanGate.CanEnter(san));
        }
    }
}
