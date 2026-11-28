using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Whisper.Core;
using Whisper.Enemy;
using Whisper.Levels;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    public sealed class WebbedJuvenilePilotPlayModeTests
    {
        private GameObject _root, _owner, _player;
        private Health _target, _health;
        private WebbedJuvenileAttack _attack;
        private static readonly Vector2 Origin = new(100, 100);
        private static void Set(object owner, string name, object value) => owner.GetType()
            .GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(owner, value);

        [UnitySetUp]
        public IEnumerator Setup()
        {
            Time.timeScale = 1;
            _root = new GameObject("Juvenile pilot test");
            _player = new GameObject("Pilot target"); _player.transform.SetParent(_root.transform);
            _player.transform.position = Origin + Vector2.right * 5;
            _player.AddComponent<CircleCollider2D>().radius = .3f;
            _target = _player.AddComponent<Health>(); _target.Initialize(100);
            _owner = new GameObject("Pilot attacker"); _owner.SetActive(false);
            _owner.transform.SetParent(_root.transform); _owner.transform.position = Origin;
            _owner.AddComponent<SpriteRenderer>();
            var body = _owner.AddComponent<Rigidbody2D>(); body.gravityScale = 0; body.freezeRotation = true;
            _owner.AddComponent<CircleCollider2D>().radius = .3f;
            _health = _owner.AddComponent<Health>();
            var chase = _owner.AddComponent<EnemyChaser>();
            Set(chase, "target", _player.transform); Set(chase, "targetHealth", _target);
            var contact = _owner.AddComponent<ContactDamage>(); Set(contact, "targetHealth", _target);
            _owner.SetActive(true); _health.Initialize(24);
            _attack = WebbedJuvenileAttack.TryAttach(_owner, _target);
            Assert.That(_attack, Is.Not.Null, "Imported frames must load as Sprite assets.");
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Teardown() { Object.Destroy(_root); yield return null; }

        private void PlaceTarget(Vector2 delta)
        {
            _player.transform.position = (Vector2)_owner.transform.position + delta;
            Physics2D.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator RealFramesDelayDamageAndHitOnlyOnce()
        {
            PlaceTarget(Vector2.right * 1.25f);
            Assert.That(_attack.TryAttack(), Is.True);
            Assert.That(_owner.GetComponent<ContactDamage>().enabled, Is.False);
            Assert.That(_owner.GetComponent<SpriteRenderer>().sprite.pixelsPerUnit, Is.EqualTo(48));
            var sprite = _owner.GetComponent<SpriteRenderer>().sprite;
            Assert.That(sprite.pivot.x, Is.EqualTo(80).Within(.01f));
            Assert.That(sprite.pivot.y, Is.EqualTo(38).Within(.01f));
            yield return new WaitForSeconds(.45f);
            Assert.That(_target.Current, Is.EqualTo(100), "Windup must not damage by touch.");
            yield return new WaitForSeconds(.35f);
            Assert.That(_target.Current, Is.EqualTo(99));
            yield return new WaitForSeconds(.4f);
            Assert.That(_target.Current, Is.EqualTo(99));
            Assert.That(_attack.SuccessfulHits, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator CrossingBehindDoesNotTurnTheAttackOrTakeDamage()
        {
            PlaceTarget(Vector2.right * 1.25f); Assert.That(_attack.TryAttack(), Is.True);
            yield return new WaitForSeconds(.2f);
            PlaceTarget(Vector2.left * 1.25f);
            yield return new WaitForSeconds(.6f);
            Assert.That(_attack.LockedDirection, Is.EqualTo(Vector2.right));
            Assert.That(_owner.GetComponent<SpriteRenderer>().flipX, Is.False);
            Assert.That(_target.Current, Is.EqualTo(100));
        }

        [UnityTest]
        public IEnumerator DashInvulnerabilityAvoidsTheActiveWindow()
        {
            PlaceTarget(Vector2.left * 1.25f); Assert.That(_attack.TryAttack(), Is.True);
            Assert.That(_owner.GetComponent<SpriteRenderer>().flipX, Is.True);
            _target.GrantDashInvulnerability(.9f);
            yield return new WaitForSeconds(1.2f);
            Assert.That(_target.Current, Is.EqualTo(100));
        }

        [UnityTest]
        public IEnumerator TakingDamageCancelsAndReleasesTheMovementLock()
        {
            PlaceTarget(Vector2.right * 1.25f); Assert.That(_attack.TryAttack(), Is.True);
            _health.ApplyDamage(1);
            _owner.GetComponent<EnemyChaser>().ReceiveImpact(Vector2.left, 2, 1);
            Assert.That(_attack.IsAttacking, Is.False);
            yield return new WaitForSeconds(.75f);
            Assert.That(_target.Current, Is.EqualTo(100));
            Assert.That(_owner.transform.position.x, Is.LessThan(Origin.x));
        }

        [UnityTest]
        public IEnumerator FrameHitchAcrossTheWindowStillEvaluatesOneHit()
        {
            PlaceTarget(Vector2.right * 1.25f); Assert.That(_attack.TryAttack(), Is.True);
            var advance = typeof(WebbedJuvenileAttack).GetMethod("AdvanceAttack", BindingFlags.NonPublic | BindingFlags.Instance);
            advance.Invoke(_attack, new object[] { .82f });
            Assert.That(_target.Current, Is.EqualTo(99));
            advance.Invoke(_attack, new object[] { .1f });
            Assert.That(_target.Current, Is.EqualTo(99));
            yield return null;
        }

        [UnityTest]
        public IEnumerator WallBetweenClawAndTargetPreventsAttack()
        {
            PlaceTarget(Vector2.right * 1.25f);
            var wall = new GameObject("Pilot blocking wall"); wall.transform.SetParent(_root.transform);
            wall.transform.position = (Vector2)_owner.transform.position + Vector2.right * .65f;
            wall.AddComponent<BoxCollider2D>().size = new Vector2(.12f, 2);
            Physics2D.SyncTransforms();
            Assert.That(_attack.TryAttack(), Is.False);
            Assert.That(_owner.GetComponent<EnemyChaser>().TrySetAttackApproach(Vector2.left * 1.25f), Is.False,
                "Legacy rooms without navigation must also reject a staging point behind a wall.");
            Assert.That(_owner.GetComponent<EnemyChaser>().TrySetAttackApproach(Vector2.right * 1.25f), Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PlayerNearWallCanBeAttackedDirectlyFromAbove()
        {
            // The navigation reference is cached in Awake, so use a new actor under the authored room.
            Object.Destroy(_owner); yield return null;
            var nav = _root.AddComponent<RoomNavigation2D>();
            nav.Configure(new[] { Origin+new Vector2(-3,-3), Origin+new Vector2(3,-3),
                Origin+new Vector2(3,3), Origin+new Vector2(-3,3) }, null);
            _player.transform.position = Origin + new Vector2(2.5f, 0);
            _owner = new GameObject("Wall-side pilot"); _owner.SetActive(false); _owner.transform.SetParent(_root.transform);
            _owner.transform.position = Origin + new Vector2(2.5f, 1.4f);
            _owner.AddComponent<SpriteRenderer>();
            _owner.AddComponent<Rigidbody2D>().gravityScale = 0;
            _owner.AddComponent<CircleCollider2D>().radius = .3f;
            _owner.AddComponent<Health>();
            var chase = _owner.AddComponent<EnemyChaser>();
            Set(chase, "target", _player.transform); Set(chase, "targetHealth", _target);
            _owner.SetActive(true); WebbedJuvenileAttack.TryAttach(_owner, _target);
            yield return new WaitForSeconds(.5f);
            var attack = _owner.GetComponent<WebbedJuvenileAttack>();
            Assert.That(attack.IsAttacking,Is.True,"North/south attacks no longer require a side staging point.");
            Assert.That(attack.LockedDirection,Is.EqualTo(Vector2.down));
        }
    }
}
