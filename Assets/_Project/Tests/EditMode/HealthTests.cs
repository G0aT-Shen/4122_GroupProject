using NUnit.Framework;
using UnityEngine;
using Whisper.Core;

namespace Whisper.Tests.EditMode
{
    public sealed class HealthTests
    {
        private GameObject _owner;

        [TearDown]
        public void TearDown()
        {
            if (_owner != null)
            {
                Object.DestroyImmediate(_owner);
            }
        }

        [Test]
        public void StartsAtMaximum()
        {
            var health = CreateHealth(10);

            Assert.That(health.Current, Is.EqualTo(10));
            Assert.That(health.Max, Is.EqualTo(10));
            Assert.That(health.IsDead, Is.False);
        }

        [Test]
        public void DamageClampsAtZeroAndDeathFiresOnce()
        {
            var health = CreateHealth(10);
            var deaths = 0;
            health.Died += () => deaths++;

            health.ApplyDamage(25);
            health.ApplyDamage(1);

            Assert.That(health.Current, Is.Zero);
            Assert.That(health.IsDead, Is.True);
            Assert.That(deaths, Is.EqualTo(1));
        }

        [Test]
        public void DamagePublishesCurrentAndMaximumHealth()
        {
            var health = CreateHealth(12);
            var current = -1;
            var maximum = -1;
            health.Changed += (value, max) =>
            {
                current = value;
                maximum = max;
            };

            health.ApplyDamage(3);

            Assert.That(current, Is.EqualTo(9));
            Assert.That(maximum, Is.EqualTo(12));
        }

        [Test]
        public void HealingClampsAtMaximumAndDeadTargetsIgnoreHealing()
        {
            var health = CreateHealth(10);

            health.ApplyDamage(4);
            health.Heal(99);
            Assert.That(health.Current, Is.EqualTo(10));

            health.ApplyDamage(10);
            health.Heal(5);
            Assert.That(health.Current, Is.Zero);
        }

        private Health CreateHealth(int maximum)
        {
            _owner = new GameObject("HealthTestOwner");
            var health = _owner.AddComponent<Health>();
            health.Initialize(maximum);
            return health;
        }
    }
}
