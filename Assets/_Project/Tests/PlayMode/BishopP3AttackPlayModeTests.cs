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
    public sealed class BishopP3AttackPlayModeTests
    {
        private GameObject _root, _owner, _player;
        private DrownedPortBoss _boss;
        private BishopP3Attack _attack;
        private Health _health, _target;
        private SanState _san;
        private PlayerController _controller;
        private RoomNavigation2D _navigation;
        private CombatProfile _profile;
        private static readonly Vector2 Origin = new(310, 250);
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
            _root = new GameObject("P3 combat test"); _navigation = _root.AddComponent<RoomNavigation2D>();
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
            Set(_owner.GetComponent<BishopP2Attack>(), "automaticAttacks", false);
            _attack = _owner.GetComponent<BishopP3Attack>(); Assert.That(_attack, Is.Not.Null);
            Set(_attack, "automaticAttacks", false); _health.ApplyDamage(60); Ready();
            yield return null;
        }
        [UnityTearDown]
        public IEnumerator Teardown()
        { Time.timeScale = 1; Object.Destroy(_root); Object.Destroy(_profile); yield return null; }

        private void MobileBoss() => _owner.GetComponent<Rigidbody2D>().constraints = RigidbodyConstraints2D.FreezeRotation;
        private IEnumerator HeartWindow()
        {
            MobileBoss(); Aim(Vector2.right, 4);
            Assert.That(_attack.TryAttack(BishopP3AttackKind.Pounce), Is.True);
            Position(Origin + new Vector2(-5, 5));
            float deadline = Time.time + 7;
            while (!_attack.HeartOpen && Time.time < deadline) yield return null;
            Assert.That(_attack.HeartOpen, Is.True);
        }
        private void Wall(Vector2 center, Vector2 size, bool trigger = false)
        {
            var wall = new GameObject("Actual wall"); wall.transform.SetParent(_root.transform); wall.transform.position = center;
            var collider = wall.AddComponent<BoxCollider2D>(); collider.size = size; collider.isTrigger = trigger; Physics2D.SyncTransforms();
        }
        private IEnumerator PlayerStrike(Vector2 side, float reach = 1.05f, float radius = .85f)
        {
            Position((Vector2)_owner.transform.position + side * 1.6f); _controller.Face(-side);
            var attack = _player.GetComponent<PlayerAttack>(); Set(attack, "enemyLayers", (LayerMask)~0); Set(attack, "_aimFallback", -side);
            var move = _profile.combo[0]; move.damage = 10; move.reach = reach; move.radius = radius;
            move.hitStop = move.lungeDistance = move.knockback = move.stagger = 0;
            Assert.That(attack.TryAttack(Time.time), Is.True);
            yield return new WaitForSeconds(.25f);
        }
        [UnityTest]
        public IEnumerator AllTwelveClipsKeepFootPivotAndWestMirrorsEast()
        {
            Assert.That(BishopP3AttackFrames.Ready, Is.True);
            foreach (var kind in new[] { BishopP3AttackKind.Sweep, BishopP3AttackKind.ClawRend, BishopP3AttackKind.Pounce, BishopP3AttackKind.Gaze })
            {
                foreach (var direction in new[] { "n", "s", "e" }) foreach (var frame in BishopP3AttackFrames.Get(kind, direction).Frames)
                {
                    Assert.That(frame.rect.size, Is.EqualTo(new Vector2(512, 512)));
                    Assert.That(frame.pivot, Is.EqualTo(new Vector2(256, 148))); Assert.That(frame.pixelsPerUnit, Is.EqualTo(96));
                    Assert.That(frame.texture.filterMode, Is.EqualTo(FilterMode.Point));
                }
                Assert.That(BishopP3AttackFrames.Get(kind, "w"), Is.SameAs(BishopP3AttackFrames.Get(kind, "e")));
            }
            Aim(Vector2.left); Assert.That(_attack.TryAttack(BishopP3AttackKind.Sweep), Is.True); yield return null;
            Assert.That(_owner.GetComponent<SpriteRenderer>().flipX, Is.True);
            Assert.That(_owner.GetComponent<BishopMovement>().CurrentMotion, Is.EqualTo("sweep_w"));
        }
        [UnityTest]
        public IEnumerator HeavySweepHasWindupOneHitAndFiveSan()
        {
            Assert.That(_attack.TryAttack(BishopP3AttackKind.Sweep), Is.True);
            yield return new WaitForSeconds(.7f); Assert.That(_target.Current, Is.EqualTo(100));
            yield return Finish(); Assert.That(_target.Current, Is.EqualTo(97)); Assert.That(_san.Current, Is.EqualTo(95));
            Assert.That(_attack.SuccessfulHits, Is.EqualTo(1));
        }
        [UnityTest]
        public IEnumerator ClawHasTwoDistinctHitsAndNoAdditionalSanLoss()
        {
            Aim(Vector2.down, 1.8f); Assert.That(_attack.TryAttack(BishopP3AttackKind.ClawRend), Is.True);
            yield return new WaitForSeconds(.76f); Assert.That(_target.Current, Is.EqualTo(98));
            yield return new WaitForSeconds(.18f); Assert.That(_target.Current, Is.EqualTo(98));
            yield return Finish(); Assert.That(_target.Current, Is.EqualTo(96)); Assert.That(_san.Current, Is.EqualTo(100));
        }
        [UnityTest]
        public IEnumerator CommittedClawCannotRetargetBehindAndKeepsBodyStillUnderImpact()
        {
            Aim(Vector2.down, 1.8f); Assert.That(_attack.TryAttack(BishopP3AttackKind.ClawRend), Is.True);
            yield return new WaitForSeconds(.76f); Aim(Vector2.up); _owner.GetComponent<EnemyChaser>().ReceiveImpact(Vector2.right, 12, 1);
            yield return Finish(); Assert.That(_attack.Facing, Is.EqualTo("s")); Assert.That(_target.Current, Is.EqualTo(98));
            Assert.That((Vector2)_owner.transform.position, Is.EqualTo(Origin));
        }
        [UnityTest]
        public IEnumerator WallAddedDuringWindupBlocksTheHeavySweep()
        {
            Assert.That(_attack.TryAttack(BishopP3AttackKind.Sweep), Is.True);
            Wall(Origin + Vector2.down, new Vector2(3, .05f)); yield return Finish();
            Assert.That(_target.Current, Is.EqualTo(100)); Assert.That(_san.Current, Is.EqualTo(100));
        }
        [UnityTest]
        public IEnumerator DashProtectionPreventsHeavyDamageAndSan()
        {
            _target.GrantDashInvulnerability(3); Assert.That(_attack.TryAttack(BishopP3AttackKind.Sweep), Is.True);
            yield return Finish(); Assert.That(_target.Current, Is.EqualTo(100)); Assert.That(_san.Current, Is.EqualTo(100));
        }
        [UnityTest]
        public IEnumerator PounceLocksLandingCapsTravelAndOnlyHurtsOnLanding()
        {
            MobileBoss(); Aim(Vector2.right, 4); Assert.That(_attack.TryAttack(BishopP3AttackKind.Pounce), Is.True);
            var marked = _attack.LockedLanding; Assert.That(Vector2.Distance(Origin, marked), Is.EqualTo(2.6f).Within(.02f));
            Position(marked); yield return new WaitForSeconds(1.25f); Assert.That(_target.Current, Is.EqualTo(100));
            yield return new WaitForSeconds(.4f); Assert.That(_target.Current, Is.EqualTo(97));
            Assert.That(Vector2.Distance(_owner.transform.position, marked), Is.LessThan(.1f));
            Assert.That(_san.Current, Is.EqualTo(100));
            yield return Finish(); Assert.That(_target.Current, Is.EqualTo(97));
        }
        [UnityTest]
        public IEnumerator WalkingAwayFromTheLockedLandingAvoidsPounce()
        {
            MobileBoss(); Aim(Vector2.right, 4); Assert.That(_attack.TryAttack(BishopP3AttackKind.Pounce), Is.True);
            var marked = _attack.LockedLanding; Position(marked + Vector2.up * 3); yield return Finish();
            Assert.That(_attack.LockedLanding, Is.EqualTo(marked)); Assert.That(_target.Current, Is.EqualTo(100));
        }
        [UnityTest]
        public IEnumerator PounceDoesNotHurtOutsideTheAuthoredFlatWarning()
        {
            MobileBoss(); Aim(Vector2.right, 4);
            Assert.That(_attack.TryAttack(BishopP3AttackKind.Pounce), Is.True);
            Assert.That(_attack.LandingHalfHeight, Is.InRange(.3f, .6f));
            Position(_attack.LockedLanding + Vector2.up * 1.1f);
            yield return new WaitForSeconds(1.8f);
            Assert.That(_target.Current, Is.EqualTo(100));
        }
        [UnityTest]
        public IEnumerator PounceCannotCrossAThinWallInsertedAfterCommit()
        {
            MobileBoss(); Aim(Vector2.right, 4); Assert.That(_attack.TryAttack(BishopP3AttackKind.Pounce), Is.True);
            Wall(Origin + Vector2.right * 1.3f, new Vector2(.04f, 8));
            yield return new WaitForSeconds(1.8f);
            Assert.That(_owner.transform.position.x, Is.LessThan(Origin.x + .5f));
            Assert.That(_target.Current, Is.EqualTo(100));
        }
        [UnityTest]
        public IEnumerator NoBodyClearanceUsesStationarySlamAndStillGivesHeartWindow()
        {
            MobileBoss(); Aim(Vector2.right, 4);
            Wall(Origin + new Vector2(.9f, .65f), new Vector2(.3f, .3f));
            Wall(Origin + new Vector2(.9f, -.65f), new Vector2(.3f, .3f));
            Assert.That(_attack.TryAttack(BishopP3AttackKind.Pounce), Is.True); Assert.That(_attack.UsedStationaryPounce, Is.True);
            Assert.That(_attack.LockedLanding, Is.EqualTo(Origin));
            yield return new WaitForSeconds(3.3f); Assert.That(_attack.HeartOpen, Is.True);
        }
        [UnityTest]
        public IEnumerator HeartWindowLastsTwoSecondsWithNoPursuitOrOtherAttack()
        {
            yield return HeartWindow(); var position = (Vector2)_owner.transform.position;
            yield return new WaitForSeconds(1.75f);
            Assert.That(_attack.HeartOpen, Is.True); Assert.That((Vector2)_owner.transform.position, Is.EqualTo(position));
            yield return new WaitForSeconds(.35f); Assert.That(_attack.HeartOpen, Is.False);
        }
        [UnityTest]
        public IEnumerator ActualFrontMeleeReceivesHeartMultiplierExactlyOnce()
        {
            yield return HeartWindow(); float before = _health.ExactCurrent; yield return PlayerStrike(Vector2.right);
            Assert.That(before - _health.ExactCurrent, Is.EqualTo(15).Within(.001f)); Assert.That(_attack.HeartHits, Is.EqualTo(1));
        }
        [UnityTest]
        public IEnumerator ActualBackMeleeHitsBodyWithoutHeartBonus()
        {
            yield return HeartWindow(); float before = _health.ExactCurrent; yield return PlayerStrike(Vector2.left);
            Assert.That(before - _health.ExactCurrent, Is.EqualTo(10).Within(.001f)); Assert.That(_attack.HeartHits, Is.Zero);
        }
        [UnityTest]
        public IEnumerator ClosedHeartDoesNotAmplifyActualMelee()
        {
            float before = _health.ExactCurrent; yield return PlayerStrike(Vector2.down);
            Assert.That(before - _health.ExactCurrent, Is.EqualTo(10).Within(.001f)); Assert.That(_attack.HeartHits, Is.Zero);
        }
        [UnityTest]
        public IEnumerator FullExposedGazeCostsAtMostThirtyOverItsFixedThreeSeconds()
        {
            Aim(Vector2.down, 4); _controller.enabled = false; _controller.Face(Vector2.up);
            Assert.That(_attack.TryAttack(BishopP3AttackKind.Gaze), Is.True);
            Position(Origin + new Vector2(-2.08f, -2.8f)); _controller.Face(Vector2.down);
            yield return Finish();
            Assert.That(_san.Current, Is.EqualTo(70)); Assert.That(_target.Current, Is.EqualTo(100));
            Assert.That(_attack.GazeLossThisAttack, Is.EqualTo(30)); Ready(); Assert.That(_attack.TryAttack(BishopP3AttackKind.Gaze), Is.False);
        }
        [UnityTest]
        public IEnumerator SteppingOutOfTheBeamStopsSanLossWithoutEndingTheAttack()
        {
            Aim(Vector2.down, 4); _controller.enabled = false; _controller.Face(Vector2.up);
            Assert.That(_attack.TryAttack(BishopP3AttackKind.Gaze), Is.True);
            Position(Origin + new Vector2(-2.08f, -2.8f));
            yield return new WaitForSeconds(1.7f);
            int before = _san.Current;
            Assert.That(before, Is.LessThan(100));
            Position(Origin + new Vector2(0, -2.8f));
            yield return new WaitForSeconds(.75f);
            Assert.That(_attack.IsGazing, Is.True);
            Assert.That(_san.Current, Is.EqualTo(before));
            yield return Finish();
        }
        [UnityTest]
        public IEnumerator ActualWallBlocksGazeWhileTriggerDecorationDoesNot()
        {
            Aim(Vector2.down, 4); _controller.enabled = false; _controller.Face(Vector2.up);
            Assert.That(_attack.TryAttack(BishopP3AttackKind.Gaze), Is.True);
            Position(Origin + new Vector2(-2.08f, -2.8f));
            Wall(Origin + Vector2.down * 2, new Vector2(4, .05f), true); Assert.That(_attack.IsPlayerExposed(), Is.True);
            var wall = _root.transform.Find("Actual wall").GetComponent<BoxCollider2D>(); wall.isTrigger = false; Physics2D.SyncTransforms();
            Assert.That(_attack.IsPlayerExposed(), Is.False); yield return Finish(); Assert.That(_san.Current, Is.EqualTo(100));
        }
        [UnityTest]
        public IEnumerator PauseFreezesPounceAndSanRecoveryCancelsItWithTwoSecondGrace()
        {
            MobileBoss(); Aim(Vector2.right, 4); Assert.That(_attack.TryAttack(BishopP3AttackKind.Pounce), Is.True);
            yield return new WaitForSeconds(1.1f); Time.timeScale = 0; var pos = _owner.transform.position; float elapsed = _attack.Elapsed;
            yield return new WaitForSecondsRealtime(.2f); Assert.That(_attack.Elapsed, Is.EqualTo(elapsed)); Assert.That(_owner.transform.position, Is.EqualTo(pos));
            _boss.ResumeAfterSanCollapse(); Time.timeScale = 1;
            Assert.That(_attack.IsAttacking, Is.False); Assert.That(_attack.HasEffect, Is.False); Assert.That(_attack.HeartOpen, Is.False);
            Assert.That(Physics2D.GetIgnoreCollision(_owner.GetComponent<Collider2D>(), _player.GetComponent<Collider2D>()), Is.False);
            Assert.That(_attack.TryAttack(BishopP3AttackKind.Sweep), Is.False); yield return new WaitForSeconds(1.5f);
            Assert.That(_attack.TryAttack(BishopP3AttackKind.Sweep), Is.False);
        }
        [UnityTest]
        public IEnumerator DeathDuringFlightClearsEffectsCollisionOverrideAndHeart()
        {
            MobileBoss(); Aim(Vector2.right, 4); Assert.That(_attack.TryAttack(BishopP3AttackKind.Pounce), Is.True);
            yield return new WaitForSeconds(1.1f); _health.ApplyDamage(_health.Current);
            Assert.That(_attack.IsAttacking, Is.False); Assert.That(_attack.HasEffect, Is.False); Assert.That(_attack.HeartOpen, Is.False);
            Assert.That(Physics2D.GetIgnoreCollision(_owner.GetComponent<Collider2D>(), _player.GetComponent<Collider2D>()), Is.False);
            var pos = _owner.transform.position; yield return new WaitForSeconds(.3f); Assert.That(_owner.transform.position, Is.EqualTo(pos));
        }
        [UnityTest]
        public IEnumerator BossDisableDuringHeartWindowClearsVulnerability()
        {
            yield return HeartWindow(); _boss.enabled = false;
            Assert.That(_attack.HeartOpen, Is.False); Assert.That(_attack.HasEffect, Is.False); Assert.That(_attack.IsAttacking, Is.False);
            yield return null;
        }
        [UnityTest]
        public IEnumerator TwoOrdinaryMeleeActionsGuaranteeTheNextHeartOpportunity()
        {
            Aim(Vector2.down, 1.8f); Set(_attack, "automaticAttacks", true); Ready();
            var observed = new System.Collections.Generic.List<BishopP3AttackKind>(); int last = 0; float deadline = Time.time + 14;
            while (!_attack.HeartOpen && Time.time < deadline)
            {
                if (_attack.AttackCount > last) { observed.Add(_attack.CurrentAttack); last = _attack.AttackCount; }
                yield return null;
            }
            Assert.That(_attack.HeartOpen, Is.True);
            Assert.That(observed, Is.EqualTo(new[] { BishopP3AttackKind.Sweep, BishopP3AttackKind.ClawRend, BishopP3AttackKind.Pounce }));
        }
    }
}
#endif
