#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Whisper.Core;
using Whisper.Enemy;
using Whisper.Levels;
using Whisper.Presentation;
using Object = UnityEngine.Object;

namespace Whisper.Tests.PlayMode
{
    public sealed class BishopMovementPlayModeTests
    {
        private GameObject _root, _owner, _player;
        private Rigidbody2D _body;
        private Health _health;
        private EnemyChaser _chaser;
        private BishopMovement _movement;
        private SpriteRenderer _renderer;
        private Sprite _legacy;
        private static readonly Vector2 Origin = new(220, 180);
        private static void Set(object owner, string field, object value) => owner.GetType()
        .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(owner, value);

        [UnitySetUp]
        public IEnumerator Setup()
        {
            Time.timeScale = 1;
            _root = new GameObject("Bishop phase movement test");
            _player = new GameObject("Target"); _player.transform.SetParent(_root.transform);
            _player.transform.position = Origin + Vector2.right * 8;
            var target = _player.AddComponent<Health>(); target.Initialize(100);
            _owner = new GameObject("Bishop"); _owner.SetActive(false); _owner.transform.SetParent(_root.transform);
            _owner.transform.position = Origin; _owner.transform.localScale = new Vector3(1.72f, 1.72f, 2);
            _renderer = _owner.AddComponent<SpriteRenderer>();
            _legacy = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f);
            _renderer.sprite = _legacy;
            _body = _owner.AddComponent<Rigidbody2D>(); _body.gravityScale = 0; _body.freezeRotation = true;
            _owner.AddComponent<CircleCollider2D>().radius = .48f;
            _health = _owner.AddComponent<Health>();
            _chaser = _owner.AddComponent<EnemyChaser>();
            Set(_chaser, "target", _player.transform); Set(_chaser, "targetHealth", target); Set(_chaser, "moveSpeed", 1.5f);
            _owner.SetActive(true); _health.Initialize(90);
            var boss = _owner.AddComponent<DrownedPortBoss>(); boss.Initialize(target);
            _movement = _owner.GetComponent<BishopMovement>();
            Assert.That(_movement, Is.Not.Null);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Teardown()
        {
            Time.timeScale = 1;
            Object.Destroy(_root); Object.Destroy(_legacy);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FramesPreserveImportScaleAndFixedFootAnchor()
        {
            for (var phase = 1; phase <= 3; phase++)
            {
                Assert.That(BishopMovementFrames.IsReady(phase), Is.True);
                foreach (var d in new[] { "n", "s", "e", "w" })
                {
                    var idle = BishopMovementFrames.Idle(phase, d); Assert.That(idle, Is.Not.Null);
                    Assert.That(idle.pivot, Is.EqualTo(new Vector2(128, 20)));
                    int count = BishopMovementFrames.FrameCount(phase, d);
                    var expected = phase == 1 ? (d == "w" || d == "e" ? 32 : 28) : phase == 2 ? 20 :
                    d == "n" ? 42 : d == "s" ? 29 : 39;
                    Assert.That(count, Is.EqualTo(expected));
                    for (var i = 0; i < count; i++)
                    {
                        var sprite = BishopMovementFrames.Walk(phase, d, i);
                        Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(256, 256)));
                        Assert.That(sprite.pivot, Is.EqualTo(idle.pivot));
                        Assert.That(sprite.pixelsPerUnit, Is.EqualTo(96));
                        Assert.That(sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
                        Assert.That(sprite.texture.mipmapCount, Is.EqualTo(1));
                    }
                }
            }
            Assert.That(_owner.transform.localScale, Is.EqualTo(new Vector3(1.72f, 1.72f, 2)));
            Assert.That(_owner.GetComponent<CircleCollider2D>().radius, Is.EqualTo(.48f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator RealChaseSelectsAndAdvancesAllThreePhasesAndDirections()
        {
            for (var phase = 1; phase <= 3; phase++)
            {
                EnterPhase(phase);
                foreach (var direction in new[] { Vector2.up, Vector2.down, Vector2.right })
                {
                    _player.transform.position = _body.position + direction * 8;
                    for (var i = 0; i < 8; i++) yield return new WaitForFixedUpdate();
                    yield return null;
                    var expected = direction == Vector2.up ? "n" : direction == Vector2.down ? "s" : "e";
                    Assert.That(_movement.CurrentMotion, Is.EqualTo("walk_" + expected));
                    Assert.That(_movement.DisplayedPhase, Is.EqualTo(phase));
                    Assert.That(_renderer.sprite, Is.SameAs(BishopMovementFrames.Walk(phase, expected, _movement.DisplayedFrame)));
                    var before = _renderer.sprite;
                    for (var i = 0; i < 8; i++) yield return new WaitForFixedUpdate();
                    yield return null;
                    Assert.That(_renderer.sprite, Is.Not.SameAs(before));
                    Assert.That(_renderer.flipX, Is.False);
                }
            }
        }

        [UnityTest]
        public IEnumerator StopAndPauseDoNotWalkInPlace()
        {
            for (var phase = 1; phase <= 3; phase++)
            {
                EnterPhase(phase);
                _chaser.SetAttackMotionLocked(false);
                for (var i = 0; i < 10; i++) yield return new WaitForFixedUpdate();
                _chaser.SetAttackMotionLocked(true);
                for (var i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
                yield return null;
                Assert.That(_movement.CurrentMotion, Is.EqualTo("idle_e"));
                var still = _renderer.sprite; var position = _body.position;
                yield return new WaitForSeconds(.2f);
                Assert.That(_renderer.sprite, Is.SameAs(still));
                Assert.That(_body.position, Is.EqualTo(position));
                _chaser.SetAttackMotionLocked(false);
                for (var i = 0; i < 8; i++) yield return new WaitForFixedUpdate();
                yield return null;
                Time.timeScale = 0; still = _renderer.sprite; position = _body.position;
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(_renderer.sprite, Is.SameAs(still));
                Assert.That(_body.position, Is.EqualTo(position));
                Time.timeScale = 1;
            }
        }

        [UnityTest]
        public IEnumerator CollisionStopsTheGait()
        {
            EnterPhase(3);
            var wall = new GameObject("Wall"); wall.transform.SetParent(_root.transform);
            wall.transform.position = Origin + Vector2.right * 1.6f;
            wall.AddComponent<BoxCollider2D>().size = new Vector2(.3f, 4);
            Physics2D.SyncTransforms();
            yield return new WaitForSeconds(.8f);
            var position = _body.position;
            yield return new WaitForSeconds(.2f);
            Assert.That(Vector2.Distance(position, _body.position), Is.LessThan(.001f));
            Assert.That(_movement.CurrentMotion, Is.EqualTo("idle_e"));
        }

        [UnityTest]
        public IEnumerator WestMirrorsAndAnimatesTheEastFrames()
        {
            for (var phase = 1; phase <= 3; phase++)
            {
                EnterPhase(phase);
                _chaser.SetAttackMotionLocked(false);
                _player.transform.position = Origin + Vector2.left * 8;
                for (var i = 0; i < 10; i++) yield return new WaitForFixedUpdate();
                yield return null;
                Assert.That(_movement.CurrentMotion, Is.EqualTo("walk_w"));
                Assert.That(_renderer.sprite, Is.SameAs(BishopMovementFrames.Walk(phase, "e", _movement.DisplayedFrame)));
                Assert.That(_renderer.flipX, Is.True);
                var before = _renderer.sprite;
                for (var i = 0; i < 8; i++) yield return new WaitForFixedUpdate();
                yield return null;
                Assert.That(_renderer.sprite, Is.Not.SameAs(before));
                _chaser.SetAttackMotionLocked(true);
                for (var i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
                yield return null;
                Assert.That(_movement.CurrentMotion, Is.EqualTo("idle_w"));
                Assert.That(_renderer.sprite, Is.SameAs(BishopMovementFrames.Idle(phase, "e")));
                Assert.That(_renderer.flipX, Is.True);
            }
        }

        [UnityTest]
        public IEnumerator DamageThresholdsSwitchArtAndKeepTrueFormAfterHealing()
        {
            _chaser.SetAttackMotionLocked(true);
            for (var i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
            yield return null;
            EnterPhase(2);
            yield return null;
            Assert.That(_owner.GetComponent<DrownedPortBoss>().Phase, Is.EqualTo(2));
            Assert.That(_movement.DisplayedPhase, Is.EqualTo(2));
            Assert.That(_renderer.sprite, Is.SameAs(BishopMovementFrames.Idle(2, _movement.Facing)));
            EnterPhase(3);
            yield return null;
            Assert.That(_movement.DisplayedPhase, Is.EqualTo(3));
            Assert.That(_renderer.sprite, Is.SameAs(BishopMovementFrames.Idle(3, _movement.Facing)));
            _health.HealExact(90);
            yield return null;
            Assert.That(_movement.DisplayedPhase, Is.EqualTo(3));
            Assert.That(_renderer.sprite, Is.SameAs(BishopMovementFrames.Idle(3, _movement.Facing)));
        }

        [UnityTest]
        public IEnumerator DisablingRestoresOriginalAppearance()
        {
            EnterPhase(3);
            yield return null;
            Assert.That(_renderer.sprite, Is.Not.SameAs(_legacy));
            _movement.enabled = false;
            Assert.That(_renderer.sprite, Is.SameAs(_legacy));
            Assert.That(_movement.CurrentMotion, Is.EqualTo("legacy"));
        }

        private void EnterPhase(int phase)
        {
            var boss = _owner.GetComponent<DrownedPortBoss>();
            if (phase >= 2 && boss.Phase == 1) _health.TryApplyDamage(31);
            if (phase == 3 && boss.Phase == 2) _health.TryApplyDamage(29);
            Assert.That(boss.Phase, Is.EqualTo(phase));
        }
    }
}
#endif
