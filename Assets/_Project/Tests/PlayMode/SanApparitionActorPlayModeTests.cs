using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Whisper.Core;
using Whisper.Enemy;
using Whisper.Levels;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    public sealed class SanApparitionActorPlayModeTests
    {
        private GameObject _root;
        private SanApparitionActor _actor;
        private RoomNavigation2D _navigation;

        [SetUp]
        public void Setup()
        {
            _root = new GameObject("Isolated harmless apparition test");
            _navigation = _root.AddComponent<RoomNavigation2D>();
            var body = new GameObject("Apparition feet");
            body.transform.SetParent(_root.transform, false);
            _actor = body.AddComponent<SanApparitionActor>();
        }

        [UnityTearDown]
        public IEnumerator Teardown()
        {
            Object.Destroy(_root);
            yield return null;
        }

        private static Vector2[] Rectangle(float left, float bottom, float right, float top) => new[]
        {
            new Vector2(left, bottom), new Vector2(right, bottom),
            new Vector2(right, top), new Vector2(left, top)
        };

        private void Configure(params Vector2[][] obstacles)
        {
            _navigation.Configure(Rectangle(-7, -5, 7, 5), obstacles);
            _actor.Initialize(_navigation, null, _actor.transform, 0);
        }

        [UnityTest]
        public IEnumerator NearbyTargetAcrossWallRequiresARouteThenAttackKeepsItsCommittedDirection()
        {
            Configure(Rectangle(-.1f, -1.7f, .1f, 1.7f));
            var target = new Vector2(.85f, 0f);
            _actor.Begin(new Vector2(-.85f, 0f), target);
            Assert.That(Vector2.Distance(_actor.transform.position, target), Is.LessThan(SanApparitionActor.AttackRange));
            Assert.That(_navigation.HasLineOfSight(_actor.transform.position, target, 0f), Is.False);
            var furthestY = 0f;
            for (var tick = 0; tick < 400 && _actor.State == SanApparitionState.Approach; tick++)
            {
                var previous = (Vector2)_actor.transform.position;
                _actor.Tick(.025f, target);
                var current = (Vector2)_actor.transform.position;
                Assert.That(_navigation.IsWalkable(current, SanApparitionActor.BodyRadius), Is.True);
                Assert.That(_navigation.HasLineOfSight(previous, current, SanApparitionActor.BodyRadius), Is.True,
                    "Every visible foot segment must clear the wall, including while rounding its corner.");
                furthestY = Mathf.Max(furthestY, Mathf.Abs(current.y));
            }
            Assert.That(furthestY, Is.GreaterThan(2.2f), "A target already inside attack range across a wall still requires walking around it.");
            Assert.That(_actor.State, Is.EqualTo(SanApparitionState.Windup));
            Assert.That(_actor.AttackCount, Is.Zero);
            Assert.That(_navigation.HasLineOfSight(_actor.transform.position, target, 0f), Is.True);

            var lockedFacing = _actor.Facing;
            var windupPosition = (Vector2)_actor.transform.position;
            target = windupPosition - lockedFacing * 3f;
            for (var tick = 0; tick < 60 && _actor.State != SanApparitionState.Recover; tick++)
            {
                _actor.Tick(.025f, target);
                Assert.That(Vector2.Distance(_actor.Facing, lockedFacing), Is.LessThan(.0001f),
                    "Dodging behind a winding-up apparition must not turn its committed swing into homing.");
            }
            Assert.That(_actor.State, Is.EqualTo(SanApparitionState.Recover));
            Assert.That(_actor.AttackCount, Is.EqualTo(1));
            Assert.That(Vector2.Distance(windupPosition, _actor.transform.position), Is.GreaterThan(.2f),
                "An attack must include an actual visible forward reach, rather than only a timer.");
            Assert.That(_actor.GetComponent<Health>(), Is.Null);
            Assert.That(_actor.GetComponent<EnemyChaser>(), Is.Null);
            Assert.That(_actor.GetComponent<Collider2D>(), Is.Null);
            Assert.That(_actor.GetComponent<Rigidbody2D>(), Is.Null);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ResetAndDisableCancelOldWindupAndAReusedActorNeedsItsOwnWindup()
        {
            Configure();
            _actor.Begin(new Vector2(-1.7f, 0f), Vector2.zero);
            _actor.Tick(.05f, Vector2.zero);
            _actor.Tick(.4f, Vector2.zero);
            Assert.That(_actor.State, Is.EqualTo(SanApparitionState.Windup));
            Assert.That(_actor.ActionProgress, Is.GreaterThan(.5f));
            _actor.ResetActor();
            var hiddenPosition = _actor.transform.position;
            _actor.Tick(2f, Vector2.one * 5f);
            Assert.That(_actor.State, Is.EqualTo(SanApparitionState.Hidden));
            Assert.That(_actor.AttackCount, Is.Zero);
            Assert.That(_actor.ActionProgress, Is.Zero);
            Assert.That(_actor.MoveSpeed01, Is.Zero);
            Assert.That(_actor.ElapsedSeconds, Is.Zero);
            Assert.That(_actor.transform.position, Is.EqualTo(hiddenPosition));

            _actor.Begin(new Vector2(1.7f, 0f), Vector2.zero);
            _actor.Tick(.05f, Vector2.zero);
            _actor.Tick(.3f, Vector2.zero);
            Assert.That(_actor.State, Is.EqualTo(SanApparitionState.Windup));
            Assert.That(_actor.AttackCount, Is.Zero, "The preceding appearance's windup cannot carry into a new appearance.");
            _actor.Tick(.4f, Vector2.zero);
            Assert.That(_actor.State, Is.EqualTo(SanApparitionState.Strike));
            Assert.That(_actor.AttackCount, Is.EqualTo(1));
            _actor.enabled = false;
            Assert.That(_actor.State, Is.EqualTo(SanApparitionState.Hidden));
            Assert.That(_actor.AttackCount, Is.Zero);
            _actor.enabled = true;
            _actor.Tick(2f, Vector2.zero);
            Assert.That(_actor.State, Is.EqualTo(SanApparitionState.Hidden), "Re-enabling cannot resume a hidden old strike.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator LongFrameStrikeStopsItsWholeFootBeforeTheWallAndDisconnectedTargetNeverGetsAttacked()
        {
            Configure(Rectangle(0f, -6f, .1f, 6f));
            var nearSideTarget = new Vector2(-.15f, 0f);
            _actor.Begin(new Vector2(-.75f, 0f), nearSideTarget);
            _actor.Tick(.05f, nearSideTarget);
            _actor.Tick(.5f, nearSideTarget);
            Assert.That(_actor.State, Is.EqualTo(SanApparitionState.Windup));
            var start = (Vector2)_actor.transform.position;
            // The player has dodged away while the locked swing still points at a thin wall.
            // One long frame covers the end of windup, every strike step and recovery.
            _actor.Tick(1.4f, new Vector2(3f, 0f));
            var end = (Vector2)_actor.transform.position;
            Assert.That(_actor.AttackCount, Is.EqualTo(1));
            Assert.That(end.x, Is.LessThanOrEqualTo(-SanApparitionActor.BodyRadius + .0001f));
            Assert.That(end.x - start.x, Is.GreaterThan(.08f), "The safe part of a forward reach should still move visibly.");
            Assert.That(_navigation.IsWalkable(end, SanApparitionActor.BodyRadius), Is.True);
            Assert.That(_navigation.HasLineOfSight(start, end, SanApparitionActor.BodyRadius), Is.True);
            _actor.Begin(new Vector2(-1.2f, 0f), new Vector2(1.2f, 0f));
            _actor.Tick(2.5f, new Vector2(1.2f, 0f));
            Assert.That(_actor.State, Is.EqualTo(SanApparitionState.Approach));
            Assert.That(_actor.AttackCount, Is.Zero, "An unreachable target across a closed wall never triggers an attack through it.");
            Assert.That(_actor.transform.position.x, Is.EqualTo(-1.2f).Within(.0001f));
            yield return null;
        }
    }
}
