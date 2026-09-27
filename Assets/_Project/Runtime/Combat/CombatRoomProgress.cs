using System;

namespace Whisper.Combat
{
    public enum CombatRoomPhase
    {
        Fighting,
        Reward,
        AdvanceChoice,
        BossRoom,
        Defeat
    }

    public enum EnemyDefeatResult
    {
        Ignored,
        WaveContinues,
        NextWave,
        RoomCleared
    }

    public sealed class CombatRoomProgress
    {
        private readonly int[] _waveSizes;

        public CombatRoomPhase Phase { get; private set; }
        public int RoomNumber { get; private set; }
        public int WaveNumber { get; private set; }
        public int WaveCount => _waveSizes.Length;
        public int EnemiesRemaining { get; private set; }
        public int ClearedRooms { get; private set; }
        public int RewardsClaimed { get; private set; }

        public CombatRoomProgress(int[] waveSizes)
        {
            if (waveSizes == null || waveSizes.Length == 0)
            {
                throw new ArgumentException("A combat room needs at least one wave.", nameof(waveSizes));
            }

            _waveSizes = (int[])waveSizes.Clone();
            foreach (var size in _waveSizes)
            {
                if (size <= 0)
                {
                    throw new ArgumentException("Wave sizes must be positive.", nameof(waveSizes));
                }
            }

            BeginNextRoom();
        }

        public EnemyDefeatResult RecordEnemyDefeat()
        {
            if (Phase != CombatRoomPhase.Fighting || EnemiesRemaining == 0)
            {
                return EnemyDefeatResult.Ignored;
            }

            EnemiesRemaining--;
            if (EnemiesRemaining > 0)
            {
                return EnemyDefeatResult.WaveContinues;
            }

            if (WaveNumber < WaveCount)
            {
                WaveNumber++;
                EnemiesRemaining = _waveSizes[WaveNumber - 1];
                return EnemyDefeatResult.NextWave;
            }

            Phase = CombatRoomPhase.Reward;
            ClearedRooms++;
            return EnemyDefeatResult.RoomCleared;
        }

        public bool ClaimReward()
        {
            if (Phase != CombatRoomPhase.Reward)
            {
                return false;
            }

            RewardsClaimed++;
            Phase = CombatRoomPhase.AdvanceChoice;
            return true;
        }

        public bool Advance()
        {
            if (Phase != CombatRoomPhase.AdvanceChoice)
            {
                return false;
            }

            BeginNextRoom();
            return true;
        }

        public bool EnterBossRoom()
        {
            if (Phase != CombatRoomPhase.AdvanceChoice)
            {
                return false;
            }

            Phase = CombatRoomPhase.BossRoom;
            WaveNumber = 0;
            EnemiesRemaining = 0;
            return true;
        }

        public bool Defeat()
        {
            if (Phase == CombatRoomPhase.Defeat)
            {
                return false;
            }

            Phase = CombatRoomPhase.Defeat;
            return true;
        }

        private void BeginNextRoom()
        {
            RoomNumber++;
            WaveNumber = 1;
            EnemiesRemaining = _waveSizes[0];
            Phase = CombatRoomPhase.Fighting;
        }
    }
}
