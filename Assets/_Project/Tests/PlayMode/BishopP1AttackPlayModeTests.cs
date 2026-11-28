#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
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
    public sealed class BishopP1AttackPlayModeTests
    {
        private GameObject _root, _owner, _player;
        private DrownedPortBoss _boss;
        private BishopP1Attack _attack;
        private Health _health, _target;
        private SanState _san;
        private EnemyChaser _chaser;
        private Rigidbody2D _body;
        private static readonly Vector2 Origin = new(250, 210);
        private static void Set(object owner, string field, object value) => owner.GetType()
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(owner, value);
        private void Aim(Vector2 direction, float distance = 2.1f)
        { _player.transform.position = Origin + direction * distance; Physics2D.SyncTransforms(); }
        private void Ready() => Set(_attack, "_readyAt", 0f);
        private IEnumerator Finish()
        {
            while (_attack.IsAttacking) yield return null;
        }

        [UnitySetUp]
        public IEnumerator Setup()
        {
            Time.timeScale = 1;
            _root = new GameObject("P1 combat test");
            _player = new GameObject("Target"); _player.transform.SetParent(_root.transform);
            _target = _player.AddComponent<Health>(); _target.Initialize(100);
            _san = _player.AddComponent<SanState>();
            _player.AddComponent<CircleCollider2D>().radius = .2f;
            Aim(Vector2.down);
            _owner = new GameObject("Bishop"); _owner.SetActive(false); _owner.transform.SetParent(_root.transform);
            _owner.transform.position = Origin; _owner.transform.localScale = Vector3.one * 1.72f;
            _owner.AddComponent<SpriteRenderer>(); _owner.AddComponent<YSortRenderer>();
            _body = _owner.AddComponent<Rigidbody2D>(); _body.gravityScale = 0; _body.constraints = RigidbodyConstraints2D.FreezeAll;
            _owner.AddComponent<CircleCollider2D>().radius = .48f;
            _health = _owner.AddComponent<Health>();
            _chaser = _owner.AddComponent<EnemyChaser>();
            Set(_chaser, "target", _player.transform); Set(_chaser, "targetHealth", _target);
            var contact = _owner.AddComponent<ContactDamage>();
            Set(contact, "targetHealth", _target); contact.SetElite(true);
            _owner.SetActive(true); _health.Initialize(90);
            _boss = _owner.AddComponent<DrownedPortBoss>(); _boss.Initialize(_target);
            _attack = _owner.GetComponent<BishopP1Attack>();
            Assert.That(_attack, Is.Not.Null);
            Set(_attack, "automaticAttacks", false); Ready();
            yield return null;
        }
        [UnityTearDown]
        public IEnumerator Teardown()
        {
            Time.timeScale = 1; Object.Destroy(_root); yield return null;
        }

        [UnityTest]
        public IEnumerator AllDirectionsKeepScaleAnchorAndWestMirror()
        {
            Assert.That(BishopAttackFrames.Ready, Is.True);
            foreach (var kind in new[] { BishopAttackKind.Sweep, BishopAttackKind.Thrust, BishopAttackKind.BrineCast })
            {
                foreach (var direction in new[] { "n", "s", "e", "w" })
                {
                    var clip = BishopAttackFrames.Get(kind, direction);
                    Assert.That(clip, Is.Not.Null);
                    foreach (var frame in clip.Frames)
                    {
                        Assert.That(frame.rect.size, Is.EqualTo(new Vector2(512, 512)));
                        Assert.That(frame.pivot, Is.EqualTo(new Vector2(256, 148)));
                        Assert.That(frame.pixelsPerUnit, Is.EqualTo(96));
                        Assert.That(frame.texture.filterMode, Is.EqualTo(FilterMode.Point));
                        Assert.That(frame.texture.mipmapCount, Is.EqualTo(1));
                    }
                }
                Assert.That(BishopAttackFrames.Get(kind, "w"), Is.SameAs(BishopAttackFrames.Get(kind, "e")));
                Aim(Vector2.left); Ready(); Assert.That(_attack.TryAttack(kind), Is.True);
                yield return null;
                Assert.That(_owner.GetComponent<SpriteRenderer>().flipX, Is.True);
                Assert.That(_owner.GetComponent<BishopMovement>().CurrentMotion, Does.EndWith("_w"));
                _attack.Suspend();
            }
        }
        [UnityTest]
        public IEnumerator SweepHasWindupHitsOnceAndPaysFiveSan()
        {
            Assert.That(_attack.TryAttack(BishopAttackKind.Sweep), Is.True);
            yield return new WaitForSeconds(.5f);
            Assert.That(_target.Current, Is.EqualTo(100));
            yield return new WaitForSeconds(.4f);
            Assert.That(_target.Current, Is.EqualTo(98)); Assert.That(_san.Current, Is.EqualTo(95));
            Assert.That(_attack.IsAttacking, Is.True, "Recovery remains part of the owned action.");
            yield return Finish();
            Assert.That(_target.Current, Is.EqualTo(98)); Assert.That(_attack.SuccessfulHits, Is.EqualTo(1));
        }
        [UnityTest]
        public IEnumerator SweepReachesItsFarSideAfterTheBladeCrossesTheFront()
        {
            Assert.That(_attack.TryAttack(BishopAttackKind.Sweep), Is.True);
            Aim((Vector2)(Quaternion.Euler(0, 0, -60) * Vector2.down));
            yield return new WaitForSeconds(.67f);
            Assert.That(_target.Current, Is.EqualTo(100), "The far side must not be hit at the beginning of the arc.");
            yield return new WaitForSeconds(.2f);
            Assert.That(_target.Current, Is.EqualTo(98));
        }
        [UnityTest]
        public IEnumerator LockedFacingAndMotionSurviveTargetMovementAndImpact()
        {
            Assert.That(_attack.TryAttack(BishopAttackKind.Sweep), Is.True);
            Aim(Vector2.up);
            _chaser.ReceiveImpact(Vector2.left, 12, 1);
            yield return new WaitForSeconds(.9f);
            Assert.That(_attack.LockedDirection, Is.EqualTo(Vector2.down));
            Assert.That(_attack.Facing, Is.EqualTo("s"));
            Assert.That(Vector2.Distance(_body.position, Origin), Is.LessThan(.01f));
            Assert.That(_target.Current, Is.EqualTo(100), "The player moved behind the committed sweep.");
        }
        [UnityTest]
        public IEnumerator WallInsertedDuringWindupBlocksTheActiveHit()
        {
            Assert.That(_attack.TryAttack(BishopAttackKind.Sweep), Is.True);
            var wall = new GameObject("Actual wall"); wall.transform.SetParent(_root.transform);
            wall.transform.position = Origin + Vector2.down;
            wall.AddComponent<BoxCollider2D>().size = new Vector2(3, .08f);
            Physics2D.SyncTransforms();
            yield return new WaitForSeconds(1);
            Assert.That(_target.Current, Is.EqualTo(100)); Assert.That(_san.Current, Is.EqualTo(100));
        }
        [UnityTest]
        public IEnumerator ThrustMissesSidestepAndSuccessfulThrustAddsNoSanLoss()
        {
            Aim(Vector2.right); Assert.That(_attack.TryAttack(BishopAttackKind.Thrust), Is.True);
            _player.transform.position += Vector3.up;
            Physics2D.SyncTransforms(); yield return Finish();
            Assert.That(_target.Current, Is.EqualTo(100));
            Aim(Vector2.right); Ready(); Assert.That(_attack.TryAttack(BishopAttackKind.Thrust), Is.True);
            yield return Finish();
            Assert.That(_target.Current, Is.EqualTo(98)); Assert.That(_san.Current, Is.EqualTo(100));
        }
        [UnityTest]
        public IEnumerator DashProtectionPreventsBothHealthAndSanLoss()
        {
            _target.GrantDashInvulnerability(2);
            Assert.That(_attack.TryAttack(BishopAttackKind.Sweep), Is.True);
            yield return Finish();
            Assert.That(_target.Current, Is.EqualTo(100)); Assert.That(_san.Current, Is.EqualTo(100));
        }
        [UnityTest]
        public IEnumerator CastReleasesThreeVisibleProjectilesAndVolleyHitsOnce()
        {
            Aim(Vector2.right, 3);
            Assert.That(_attack.TryAttack(BishopAttackKind.BrineCast), Is.True);
            yield return new WaitForSeconds(.83f);
            Assert.That(_attack.ProjectileCount, Is.EqualTo(3));
            var projectiles = _root.GetComponentsInChildren<BishopBrineProjectile>();
            Assert.That(projectiles.Length, Is.EqualTo(3));
            foreach (var projectile in projectiles)
                Assert.That(projectile.GetComponentInChildren<SpriteRenderer>().transform.localScale, Is.EqualTo(Vector3.one * 2));
            yield return new WaitForSeconds(2);
            Assert.That(_attack.ProjectileCount, Is.Zero);
            Assert.That(_target.Current, Is.EqualTo(98)); Assert.That(_san.Current, Is.EqualTo(100));
        }
        [UnityTest]
        public IEnumerator BrineCannotTunnelThroughThinWall()
        {
            Aim(Vector2.right, 5);
            Assert.That(_attack.TryAttack(BishopAttackKind.BrineCast), Is.True);
            yield return new WaitForSeconds(.83f);
            var wall = new GameObject("Thin pillar"); wall.transform.SetParent(_root.transform);
            wall.transform.position = Origin + Vector2.right * 2;
            wall.AddComponent<BoxCollider2D>().size = new Vector2(.04f, 6);
            Physics2D.SyncTransforms();
            yield return new WaitForSeconds(1.8f);
            Assert.That(_attack.ProjectileCount, Is.Zero); Assert.That(_target.Current, Is.EqualTo(100));
        }
        [UnityTest]
        public IEnumerator PhaseChangeAndBossDisableCancelActionAndLiveProjectiles()
        {
            Aim(Vector2.right, 5); Assert.That(_attack.TryAttack(BishopAttackKind.BrineCast), Is.True);
            yield return new WaitForSeconds(.83f); Assert.That(_attack.ProjectileCount, Is.EqualTo(3));
            _boss.enabled = false;
            Assert.That(_attack.ProjectileCount, Is.Zero); Assert.That(_attack.IsAttacking, Is.False);
            _boss.enabled = true; Ready(); Assert.That(_attack.TryAttack(BishopAttackKind.BrineCast), Is.True);
            yield return new WaitForSeconds(.83f);
            _health.ApplyDamage(31);
            Assert.That(_boss.Phase, Is.EqualTo(2)); Assert.That(_attack.HandlesPhaseOne, Is.False);
            Assert.That(_attack.ProjectileCount, Is.Zero); Assert.That(_attack.IsAttacking, Is.False);
            yield return null;
            Assert.That(_owner.GetComponent<BishopMovement>().DisplayedPhase, Is.EqualTo(2));
        }
        [UnityTest]
        public IEnumerator PauseFreezesActionAndResumeGracePreventsStaleHit()
        {
            Assert.That(_attack.TryAttack(BishopAttackKind.Sweep), Is.True);
            yield return new WaitForSeconds(.25f);
            Time.timeScale = 0;
            var elapsed = _attack.Elapsed; var sprite = _owner.GetComponent<SpriteRenderer>().sprite;
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(_attack.Elapsed, Is.EqualTo(elapsed));
            Assert.That(_owner.GetComponent<SpriteRenderer>().sprite, Is.SameAs(sprite));
            _boss.ResumeAfterSanCollapse(); Time.timeScale = 1;
            Assert.That(_attack.IsAttacking, Is.False);
            Assert.That(_attack.TryAttack(BishopAttackKind.Sweep), Is.False);
            yield return new WaitForSeconds(.8f);
            Assert.That(_target.Current, Is.EqualTo(100));
        }
        [UnityTest]
        public IEnumerator ContactIsSuppressedForAllAuthoredPhases()
        {
            var playerBody = _player.AddComponent<Rigidbody2D>(); playerBody.gravityScale = 0;
            playerBody.constraints = RigidbodyConstraints2D.FreezeAll;
            Aim(Vector2.down, .3f);
            yield return new WaitForSeconds(.2f);
            Assert.That(_target.Current, Is.EqualTo(100)); Assert.That(_san.Current, Is.EqualTo(100));
            _health.ApplyDamage(31);
            yield return new WaitForSeconds(.2f);
            Assert.That(_target.Current, Is.EqualTo(100), "P2 now owns formal attacks instead of invisible contact damage.");
            _health.ApplyDamage(29);
            yield return new WaitForSeconds(.2f);
            Assert.That(_target.Current, Is.EqualTo(100), "P3 also owns formal attacks and has no invisible contact hit.");
        }
        [UnityTest]
        public IEnumerator AutomaticSelectionUsesAllThreeMovesInOrder()
        {
            Set(_attack, "automaticAttacks", true);
            var observed = new List<BishopAttackKind>(); var lastCount = 0;
            var deadline = Time.time + 9;
            while (observed.Count < 3 && Time.time < deadline)
            {
                if (_attack.AttackCount > lastCount)
                { observed.Add(_attack.CurrentAttack); lastCount = _attack.AttackCount; }
                yield return null;
            }
            Assert.That(observed, Is.EqualTo(new[] { BishopAttackKind.Sweep, BishopAttackKind.Thrust, BishopAttackKind.BrineCast }));
        }
    }
}
#endif
