using NUnit.Framework;
using Whisper.Combat;

namespace Whisper.Tests.EditMode
{
    public sealed class CombatRoomProgressTests
    {
        [Test]
        public void TwoWavesClearOnceAndRequireRewardBeforeAdvancing()
        {
            var room = new CombatRoomProgress(new[] { 3, 4 });
            Assert.That(room.RoomNumber, Is.EqualTo(1));
            Assert.That(room.WaveNumber, Is.EqualTo(1));
            Assert.That(room.EnemiesRemaining, Is.EqualTo(3));

            Assert.That(room.RecordEnemyDefeat(), Is.EqualTo(EnemyDefeatResult.WaveContinues));
            Assert.That(room.RecordEnemyDefeat(), Is.EqualTo(EnemyDefeatResult.WaveContinues));
            Assert.That(room.RecordEnemyDefeat(), Is.EqualTo(EnemyDefeatResult.NextWave));
            Assert.That(room.WaveNumber, Is.EqualTo(2));
            Assert.That(room.EnemiesRemaining, Is.EqualTo(4));
            Assert.That(room.Advance(), Is.False);

            for (var index = 0; index < 3; index++)
            {
                Assert.That(room.RecordEnemyDefeat(), Is.EqualTo(EnemyDefeatResult.WaveContinues));
            }

            Assert.That(room.RecordEnemyDefeat(), Is.EqualTo(EnemyDefeatResult.RoomCleared));
            Assert.That(room.Phase, Is.EqualTo(CombatRoomPhase.Reward));
            Assert.That(room.ClearedRooms, Is.EqualTo(1));
            Assert.That(room.RecordEnemyDefeat(), Is.EqualTo(EnemyDefeatResult.Ignored));
            Assert.That(room.ClearedRooms, Is.EqualTo(1));
            Assert.That(room.Advance(), Is.False);

            Assert.That(room.ClaimReward(), Is.True);
            Assert.That(room.ClaimReward(), Is.False);
            Assert.That(room.RewardsClaimed, Is.EqualTo(1));
            Assert.That(room.Advance(), Is.True);
            Assert.That(room.RoomNumber, Is.EqualTo(2));
            Assert.That(room.Phase, Is.EqualTo(CombatRoomPhase.Fighting));
            Assert.That(room.WaveNumber, Is.EqualTo(1));
            Assert.That(room.EnemiesRemaining, Is.EqualTo(3));
        }

        [Test]
        public void PlayerDefeatStopsWaveAndRewardProgress()
        {
            var room = new CombatRoomProgress(new[] { 3, 4 });
            Assert.That(room.Defeat(), Is.True);
            Assert.That(room.Defeat(), Is.False);
            Assert.That(room.RecordEnemyDefeat(), Is.EqualTo(EnemyDefeatResult.Ignored));
            Assert.That(room.ClaimReward(), Is.False);
            Assert.That(room.Advance(), Is.False);
            Assert.That(room.ClearedRooms, Is.Zero);
            Assert.That(room.RewardsClaimed, Is.Zero);
        }

        [Test]
        public void BossRouteStartsOnlyFromAdvanceChoiceAndDoesNotCountAsOrdinaryRoom()
        {
            var room = new CombatRoomProgress(new[] { 1 });
            Assert.That(room.EnterBossRoom(), Is.False);

            for (var cleared = 1; cleared <= 3; cleared++)
            {
                Assert.That(room.RecordEnemyDefeat(), Is.EqualTo(EnemyDefeatResult.RoomCleared));
                Assert.That(room.EnterBossRoom(), Is.False);
                Assert.That(room.ClaimReward(), Is.True);
                if (cleared < 3)
                {
                    Assert.That(room.Advance(), Is.True);
                }
            }

            Assert.That(room.ClearedRooms, Is.EqualTo(3));
            Assert.That(room.EnterBossRoom(), Is.True);
            Assert.That(room.Phase, Is.EqualTo(CombatRoomPhase.BossRoom));
            Assert.That(room.ClearedRooms, Is.EqualTo(3));
            Assert.That(room.RoomNumber, Is.EqualTo(3));
            Assert.That(room.Advance(), Is.False);
            Assert.That(room.EnterBossRoom(), Is.False);
        }
    }
}
