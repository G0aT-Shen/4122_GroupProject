using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Whisper.Core;
using Whisper.Enemy;

namespace Whisper.Tests.EditMode
{
    public sealed class EnemyChaserTests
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
        public void OnDisableStopsResidualVelocity()
        {
            _owner = new GameObject("EnemyChaserTestOwner");
            var body = _owner.AddComponent<Rigidbody2D>();
            _owner.AddComponent<Health>();
            var chaser = _owner.AddComponent<EnemyChaser>();
            body.linearVelocity = new Vector2(2.25f, 0f);

            typeof(EnemyChaser)
                .GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(chaser, null);

            Assert.That(body.linearVelocity, Is.EqualTo(Vector2.zero));
        }
    }
}
