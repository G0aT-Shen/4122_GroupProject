#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Whisper.Combat;
using Whisper.Core;
using Whisper.Enemy;
using Whisper.Levels;
using Whisper.Player;
using Whisper.Presentation;
using Object = UnityEngine.Object;

namespace Whisper.Tests.PlayMode
{
    public sealed class BishopP2AttackPlayModeTests
    {
        private GameObject _root, _owner, _player;
        private DrownedPortBoss _boss;
        private BishopP2Attack _attack;
        private Health _health, _target;
        private SanState _san;
        private PlayerController _controller;
        private RoomNavigation2D _navigation;
        private CombatProfile _profile;
        private static readonly Vector2 Origin = new(250, 210);
        private static void Set(object owner, string field, object value) => owner.GetType()
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(owner, value);
        private void Aim(Vector2 direction, float distance = 2.1f) => Position(Origin + direction * distance);
        private void Position(Vector2 point)
        { _player.transform.position = point; _player.GetComponent<Rigidbody2D>().position = point; Physics2D.SyncTransforms(); }
        private void Ready() => Set(_attack, "_readyAt", 0f);
        private IEnumerator Finish() { while (_attack.IsAttacking) yield return null; }
        private void Configure(Vector2 min, Vector2 max, Vector2[][] obstacles) => _navigation.Configure(new[] {
            min, new Vector2(max.x, min.y), max, new Vector2(min.x, max.y) }, obstacles);
        private void Pillar(bool trigger = false)
        {
            var wall = new GameObject("Actual cover"); wall.transform.SetParent(_root.transform);
            wall.transform.position = Origin + new Vector2(1, 1);
            var collider = wall.AddComponent<BoxCollider2D>(); collider.size = Vector2.one * 1.2f; collider.isTrigger = trigger;
            if (!trigger) Configure(Origin - Vector2.one * 12, Origin + Vector2.one * 12,
                new[] { new[] { Origin + new Vector2(.4f, .4f), Origin + new Vector2(1.6f, .4f),
                    Origin + new Vector2(1.6f, 1.6f), Origin + new Vector2(.4f, 1.6f) } });
            Physics2D.SyncTransforms();
        }
        [UnitySetUp]
        public IEnumerator Setup()
        {
            Time.timeScale = 1;
            _root = new GameObject("P2 combat test"); _navigation = _root.AddComponent<RoomNavigation2D>();
            Configure(Origin - Vector2.one * 12, Origin + Vector2.one * 12, new Vector2[0][]);
            _player = new GameObject("Target"); _player.SetActive(false); _player.transform.SetParent(_root.transform);
            var playerBody = _player.AddComponent<Rigidbody2D>(); playerBody.gravityScale = 0; playerBody.constraints = RigidbodyConstraints2D.FreezeAll;
            _player.AddComponent<CircleCollider2D>().radius = .48f; // actual formal-room player footprint
            _target = _player.AddComponent<Health>(); _san = _player.AddComponent<SanState>();
            var input = _player.AddComponent<PrototypeInput>();
            Set(input, "actions", UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Project/Input/WhisperActions.inputactions"));
            _controller = _player.AddComponent<PlayerController>();
            _profile = ScriptableObject.CreateInstance<CombatProfile>();
            var playerAttack = _player.AddComponent<PlayerAttack>(); Set(playerAttack, "profile", _profile);
            _player.SetActive(true); _target.Initialize(100); Aim(Vector2.down);
            _owner = new GameObject("Bishop"); _owner.SetActive(false); _owner.transform.SetParent(_root.transform);
            _owner.transform.position = Origin; _owner.transform.localScale = Vector3.one * 1.72f;
            _owner.AddComponent<SpriteRenderer>(); _owner.AddComponent<YSortRenderer>();
            var body = _owner.AddComponent<Rigidbody2D>(); body.gravityScale = 0; body.constraints = RigidbodyConstraints2D.FreezeAll;
            _owner.AddComponent<CircleCollider2D>().radius = .48f;
            _health = _owner.AddComponent<Health>(); var chase = _owner.AddComponent<EnemyChaser>();
            Set(chase, "target", _player.transform); Set(chase, "targetHealth", _target);
            var contact = _owner.AddComponent<ContactDamage>(); Set(contact, "targetHealth", _target); contact.SetElite(true);
            _owner.SetActive(true); _health.Initialize(90);
            _boss = _owner.AddComponent<DrownedPortBoss>(); _boss.Initialize(_target);
            Set(_owner.GetComponent<BishopP1Attack>(), "automaticAttacks", false);
            _attack = _owner.GetComponent<BishopP2Attack>(); Assert.That(_attack, Is.Not.Null);
            Set(_attack, "automaticAttacks", false); _health.ApplyDamage(31); Ready();
            yield return null;
        }
        [UnityTearDown]
        public IEnumerator Teardown()
        { Time.timeScale = 1; Object.Destroy(_root); Object.Destroy(_profile); yield return null; }

        [UnityTest]
        public IEnumerator AuthoredFramesKeepPivotAndWestMirrorsEast()
        {
            Assert.That(BishopP2AttackFrames.Ready, Is.True);
            foreach (var kind in new[] { BishopP2AttackKind.DoubleSweep, BishopP2AttackKind.Tentacle, BishopP2AttackKind.Tide, BishopP2AttackKind.Bell })
            {
                foreach (var direction in new[] { "n", "s", "e" })
                {
                    var clip = BishopP2AttackFrames.Get(kind, direction);
                    foreach (var frame in clip.Frames)
                    {
                        Assert.That(frame.rect.size, Is.EqualTo(new Vector2(512, 512)));
                        Assert.That(frame.pivot, Is.EqualTo(new Vector2(256, 148)));
                        Assert.That(frame.pixelsPerUnit, Is.EqualTo(96));
                        Assert.That(frame.texture.filterMode, Is.EqualTo(FilterMode.Point));
                    }
                }
                Assert.That(BishopP2AttackFrames.Get(kind, "w"), Is.SameAs(BishopP2AttackFrames.Get(kind, "e")));
            }
            Aim(Vector2.left); Assert.That(_attack.TryAttack(BishopP2AttackKind.DoubleSweep), Is.True);
            yield return null;
            Assert.That(_owner.GetComponent<SpriteRenderer>().flipX, Is.True);
            Assert.That(_owner.GetComponent<BishopMovement>().CurrentMotion, Is.EqualTo("sweep_double_w"));
        }
        [UnityTest]
        public IEnumerator DoubleSweepHasTwoDistinctHitsAndAnEmptyGap()
        {
            Assert.That(_attack.TryAttack(BishopP2AttackKind.DoubleSweep), Is.True);
            yield return new WaitForSeconds(.58f); Assert.That(_target.Current, Is.EqualTo(100));
            yield return new WaitForSeconds(.38f);
            Assert.That(_target.Current, Is.EqualTo(98)); Assert.That(_san.Current, Is.EqualTo(95));
            yield return new WaitForSeconds(.25f); Assert.That(_target.Current, Is.EqualTo(98));
            yield return Finish();
            Assert.That(_target.Current, Is.EqualTo(96)); Assert.That(_san.Current, Is.EqualTo(90));
            Assert.That(_attack.SuccessfulHits, Is.EqualTo(2));
        }
        [UnityTest]
        public IEnumerator SecondSwingKeepsItsFacingAndCannotHitBehind()
        {
            Assert.That(_attack.TryAttack(BishopP2AttackKind.DoubleSweep), Is.True);
            yield return new WaitForSeconds(.96f);
            Aim(Vector2.up); _owner.GetComponent<EnemyChaser>().ReceiveImpact(Vector2.right, 12, 1);
            yield return Finish();
            Assert.That(_attack.Facing, Is.EqualTo("s")); Assert.That(_target.Current, Is.EqualTo(98));
            Assert.That((Vector2)_owner.transform.position, Is.EqualTo(Origin));
        }
        [UnityTest]
        public IEnumerator WallAddedAfterCommitBlocksBothSwings()
        {
            Assert.That(_attack.TryAttack(BishopP2AttackKind.DoubleSweep), Is.True);
            var wall = new GameObject("Thin real wall"); wall.transform.SetParent(_root.transform);
            wall.transform.position = Origin + Vector2.down; wall.AddComponent<BoxCollider2D>().size = new Vector2(3, .04f);
            Physics2D.SyncTransforms(); yield return Finish();
            Assert.That(_target.Current, Is.EqualTo(100)); Assert.That(_san.Current, Is.EqualTo(100));
        }
        [UnityTest]
        public IEnumerator DashInvulnerabilityPreventsHealthAndSanForBothSwings()
        {
            _target.GrantDashInvulnerability(3);
            Assert.That(_attack.TryAttack(BishopP2AttackKind.DoubleSweep), Is.True); yield return Finish();
            Assert.That(_target.Current, Is.EqualTo(100)); Assert.That(_san.Current, Is.EqualTo(100));
        }
        [UnityTest]
        public IEnumerator TentacleLocksTheMarkedPointAndCanBeWalkedOutOf()
        {
            Aim(Vector2.right, 4); var marked = (Vector2)_player.transform.position;
            Assert.That(_attack.TryAttack(BishopP2AttackKind.Tentacle), Is.True);
            Position(marked + Vector2.up * 2); yield return Finish();
            Assert.That(_attack.LockedTarget, Is.EqualTo(marked));
            Assert.That(_target.Current, Is.EqualTo(100)); Assert.That(_san.Current, Is.EqualTo(100));
            Assert.That(_attack.ActiveEffects, Is.Zero);
        }
        [UnityTest]
        public IEnumerator TentacleHitsOnlyAfterEmergingAndOnlyOnce()
        {
            Aim(Vector2.right, 4); Assert.That(_attack.TryAttack(BishopP2AttackKind.Tentacle), Is.True);
            yield return new WaitForSeconds(1.0f); Assert.That(_target.Current, Is.EqualTo(100));
            yield return Finish();
            Assert.That(_target.Current, Is.EqualTo(98)); Assert.That(_san.Current, Is.EqualTo(94));
            Assert.That(_attack.SuccessfulHits, Is.EqualTo(1));
        }
        [UnityTest]
        public IEnumerator TideSlowsOnlyInsideItsFootprintAndAddsNoDamage()
        {
            Aim(Vector2.down, 4); Assert.That(_attack.TryAttack(BishopP2AttackKind.Tide), Is.True);
            yield return new WaitForSeconds(1.6f); Assert.That(_attack.HasTide, Is.True);
            Assert.That(_controller.EnvironmentMoveMultiplier, Is.EqualTo(1));
            Position(_attack.TideRect.center); yield return null;
            Assert.That(_controller.EnvironmentMoveMultiplier, Is.EqualTo(.75f));
            Assert.That(_target.Current, Is.EqualTo(100)); Assert.That(_san.Current, Is.EqualTo(100));
            Position(_attack.TideRect.center + Vector2.up * 2); yield return null;
            Assert.That(_controller.EnvironmentMoveMultiplier, Is.EqualTo(1));
            yield return Finish(); Ready(); Assert.That(_attack.TryAttack(BishopP2AttackKind.Tide), Is.False, "One field at a time.");
        }
        [UnityTest]
        public IEnumerator TideExpiresAndRemovesItsModifier()
        {
            Aim(Vector2.down, 4); Assert.That(_attack.TryAttack(BishopP2AttackKind.Tide), Is.True);
            yield return new WaitForSeconds(1.6f); Position(_attack.TideRect.center); yield return null;
            Assert.That(_controller.EnvironmentMoveMultiplier, Is.EqualTo(.75f));
            yield return new WaitForSeconds(4.7f);
            Assert.That(_attack.HasTide, Is.False); Assert.That(_controller.EnvironmentMoveMultiplier, Is.EqualTo(1));
        }
        [UnityTest]
        public IEnumerator NarrowRoomRejectsTideThatWouldRemoveTheDryRoute()
        {
            Configure(Origin + new Vector2(-.6f, -9), Origin + new Vector2(.6f, 9), new Vector2[0][]);
            Aim(Vector2.down, 4); Assert.That(_attack.TryAttack(BishopP2AttackKind.Tide), Is.False); yield return null;
        }
        [UnityTest]
        public IEnumerator BellRequiresReachableActualCover()
        {
            Aim(Vector2.right, 3); Assert.That(_attack.TryAttack(BishopP2AttackKind.Bell), Is.False);
            Pillar(true); Assert.That(_attack.TryAttack(BishopP2AttackKind.Bell), Is.False, "Trigger decoration is not real cover.");
            yield return null;
        }
        [UnityTest]
        public IEnumerator RealPillarBlocksBellSanDamage()
        {
            Pillar(); Aim(Vector2.right, 3); Assert.That(_attack.TryAttack(BishopP2AttackKind.Bell), Is.True);
            Assert.That(_attack.Windup, Is.InRange(1.2f, 2.6f));
            Position(_attack.BellCoverPosition); yield return Finish();
            Assert.That(_san.Current, Is.EqualTo(100)); Assert.That(_target.Current, Is.EqualTo(100));
        }
        [UnityTest]
        public IEnumerator ExposedBellCostsSanOnceWithoutHealthDamage()
        {
            Pillar(); Aim(Vector2.right, 3); Assert.That(_attack.TryAttack(BishopP2AttackKind.Bell), Is.True);
            yield return Finish();
            Assert.That(_san.Current, Is.EqualTo(92)); Assert.That(_target.Current, Is.EqualTo(100));
            Assert.That(_attack.SuccessfulHits, Is.EqualTo(1));
        }
        [UnityTest]
        public IEnumerator PauseFreezesActionAndSanRecoveryClearsItWithGrace()
        {
            Assert.That(_attack.TryAttack(BishopP2AttackKind.Tentacle), Is.True);
            yield return new WaitForSeconds(.4f); Time.timeScale = 0;
            float elapsed = _attack.Elapsed; var sprite = _attack.CurrentSprite;
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(_attack.Elapsed, Is.EqualTo(elapsed)); Assert.That(_attack.CurrentSprite, Is.SameAs(sprite));
            _boss.ResumeAfterSanCollapse(); Time.timeScale = 1;
            Assert.That(_attack.IsAttacking, Is.False); Assert.That(_attack.ActiveEffects, Is.Zero);
            Assert.That(_attack.TryAttack(BishopP2AttackKind.Tentacle), Is.False);
            yield return new WaitForSeconds(1.2f); Assert.That(_target.Current, Is.EqualTo(100));
        }
        [UnityTest]
        public IEnumerator PhaseThreeImmediatelyClearsWaterAndPlayerSlow()
        {
            Aim(Vector2.down, 4); Assert.That(_attack.TryAttack(BishopP2AttackKind.Tide), Is.True);
            yield return new WaitForSeconds(1.6f); Position(_attack.TideRect.center); yield return null;
            Assert.That(_controller.EnvironmentMoveMultiplier, Is.EqualTo(.75f));
            _health.ApplyDamage(29);
            Assert.That(_boss.Phase, Is.EqualTo(3)); Assert.That(_attack.IsAttacking, Is.False);
            Assert.That(_attack.ActiveEffects, Is.Zero); Assert.That(_controller.EnvironmentMoveMultiplier, Is.EqualTo(1));
        }
        [UnityTest]
        public IEnumerator DisablingTheBossCancelsTheMarkedTentacle()
        {
            Assert.That(_attack.TryAttack(BishopP2AttackKind.Tentacle), Is.True);
            _boss.enabled = false;
            Assert.That(_attack.IsAttacking, Is.False); Assert.That(_attack.ActiveEffects, Is.Zero);
            yield return new WaitForSeconds(1.5f); Assert.That(_target.Current, Is.EqualTo(100));
        }
    }
}
#endif
