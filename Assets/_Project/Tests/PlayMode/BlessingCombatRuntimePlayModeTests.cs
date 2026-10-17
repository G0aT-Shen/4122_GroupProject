using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Whisper.Blessings;
using Whisper.Combat;
using Whisper.Core;
using Whisper.Enemy;
using Whisper.Player;

namespace Whisper.Tests.PlayMode
{
    public sealed class BlessingCombatRuntimePlayModeTests
    {
        private GameObject _player, _room;
        private Health _health;
        private SanState _san;
        private PlayerController _controller;
        private BlessingCombatRuntime _runtime;
        private BlessingService _service;
        private InputActionAsset _actions;
        private CombatProfile _profile;
        private readonly List<GameObject> _targets = new();
        private static void Set(object owner, string name, object value) => owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(owner, value);

        [UnitySetUp] public IEnumerator Setup()
        {
            Time.timeScale = 1;
            _actions = ScriptableObject.CreateInstance<InputActionAsset>();
            var gameplay = _actions.AddActionMap("Gameplay");
            gameplay.AddAction("Move", InputActionType.Value).expectedControlType = "Vector2";
            gameplay.AddAction("Attack", InputActionType.Button);
            _actions.AddActionMap("UI").AddAction("Restart", InputActionType.Button);
            _profile = ScriptableObject.CreateInstance<CombatProfile>();
            _player = new GameObject("Blessing runtime test"); _player.SetActive(false);
            _player.transform.position = new Vector3(100, 100);
            _player.AddComponent<Rigidbody2D>().gravityScale = 0;
            _player.AddComponent<CircleCollider2D>().radius = .2f;
            _health = _player.AddComponent<Health>(); _san = _player.AddComponent<SanState>();
            var input = _player.AddComponent<PrototypeInput>(); Set(input, "actions", _actions);
            _controller = _player.AddComponent<PlayerController>();
            var attack = _player.AddComponent<PlayerAttack>(); Set(attack, "profile", _profile);
            _runtime = _player.AddComponent<BlessingCombatRuntime>();
            _player.SetActive(true);
            _health.Initialize(100); _san.Initialize(100, 100);
            _service = new BlessingService(BlessingCatalog.LoadDefault(), _san); _runtime.Bind(_service, 123);
            _room = new GameObject("Reveal test room"); _runtime.BeginRoom("a", _room.transform);
            yield return null;
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            Object.Destroy(_player); Object.Destroy(_room);
            foreach (var target in _targets) if (target != null) Object.Destroy(target);
            _targets.Clear(); Object.Destroy(_actions); Object.Destroy(_profile);
            Time.timeScale = 1; yield return null;
        }
        private void Acquire(string id)
        {
            for (var seed = 0; seed < 10000; seed++)
            {
                var offer = _service.OpenOffer(id + seed, seed);
                if (offer.Candidates.Any(card => card.Id == id))
                { _san.Initialize(100, 100); Assert.That(_service.TryConfirm(offer.RewardId, id), Is.True); return; }
                _service.CancelPending();
            }
            Assert.Fail("Card not found: " + id);
        }
        private Health Target(int maximum = 100)
        {
            var go = new GameObject("Blessing target"); _targets.Add(go);
            go.transform.position = _player.transform.position + Vector3.right;
            var health = go.AddComponent<Health>(); health.Initialize(maximum);
            _runtime.RegisterEnemy(health); return health;
        }
        [UnityTest] public IEnumerator SacrificeChargesOnlySuccessfulUsesAndRevisitsKeepRoomStacks()
        {
            Acquire("maw_sacrifice"); _san.Initialize(100, 100);
            for (var i = 0; i < 3; i++) Assert.That(_runtime.TryActivate("maw_sacrifice"), Is.True);
            Assert.That(_san.Current, Is.EqualTo(70)); Assert.That(_runtime.SacrificeStacks, Is.EqualTo(3));
            Assert.That(_runtime.TryActivate("maw_sacrifice"), Is.False); Assert.That(_san.Current, Is.EqualTo(70));
            _runtime.BeginRoom("b", _room.transform); _san.Initialize(100, 9);
            Assert.That(_runtime.TryActivate("maw_sacrifice"), Is.False); Assert.That(_runtime.SacrificeStacks, Is.Zero);
            _runtime.BeginRoom("a", _room.transform); Assert.That(_runtime.SacrificeStacks, Is.EqualTo(3));
            _runtime.Bind(new BlessingService(BlessingCatalog.LoadDefault(), _san), 1);
            _runtime.BeginRoom("a", _room.transform); Assert.That(_runtime.SacrificeStacks, Is.Zero);
            yield return null;
        }
        [UnityTest] public IEnumerator RevealTouchesOnlyMarkedObjectsAndRecoversOncePerNode()
        {
            Acquire("sun_break_mist");
            var fog = new GameObject("Explicit fog"); fog.transform.SetParent(_room.transform);
            fog.AddComponent<BlessingRevealable>();
            var hidden = new GameObject("Explicit hidden enemy"); hidden.transform.SetParent(_room.transform);
            var marker = hidden.AddComponent<BlessingRevealable>(); Set(marker, "kind", BlessingRevealable.RevealKind.HiddenEnemy);
            hidden.SetActive(false);
            var unrelated = new GameObject("Unmarked art"); unrelated.transform.SetParent(_room.transform);
            _san.Initialize(100, 80);
            Assert.That(_runtime.TryActivate("sun_break_mist"), Is.True);
            Assert.That(fog.activeSelf, Is.False); Assert.That(hidden.activeSelf, Is.True); Assert.That(unrelated.activeSelf, Is.True);
            Assert.That(_san.Current, Is.EqualTo(86)); Assert.That(_runtime.TryActivate("sun_break_mist"), Is.False);
            _runtime.BeginRoom("b", _room.transform); _runtime.BeginRoom("a", _room.transform);
            Assert.That(_runtime.RoomRevealed, Is.True); Assert.That(_san.Current, Is.EqualTo(86));
            yield return null;
        }
        [UnityTest] public IEnumerator ShieldAbsorbsActualDamageAndDoesNotRefreshDuringCooldown()
        {
            Acquire("sun_ember_shield");
            _health.ApplyDamage(5); Assert.That(_health.Current, Is.EqualTo(95)); Assert.That(_runtime.Shield, Is.EqualTo(10));
            yield return new WaitForSeconds(.5f);
            _health.ApplyDamage(7); Assert.That(_health.Current, Is.EqualTo(95)); Assert.That(_runtime.Shield, Is.EqualTo(3));
            yield return null;
        }
        [UnityTest] public IEnumerator LethalProtectionIsOncePerNodeAndDoesNotRefreshOnRevisit()
        {
            Acquire("night_slumber");
            Assert.That(_health.TryApplyDamage(1000), Is.False); Assert.That(_health.IsDead, Is.False);
            _runtime.BeginRoom("b", _room.transform); _runtime.BeginRoom("a", _room.transform);
            yield return new WaitForSeconds(2.1f);
            Assert.That(_health.TryApplyDamage(1000), Is.True); Assert.That(_health.IsDead, Is.True);
        }
        [UnityTest] public IEnumerator SanDamageBonusesUseDynamicMaximumRatioAndStrictLowBoundary()
        {
            Acquire("sun_warmth"); Acquire("maw_echo"); var target = Target();
            _san.Initialize(80, 60); Assert.That(_runtime.ResolveHit(target, 10, false).Damage, Is.EqualTo(11).Within(.001));
            _san.Initialize(80, 59); Assert.That(_runtime.ResolveHit(target, 10, false).Damage, Is.EqualTo(10));
            _san.Initialize(80, 24); Assert.That(_runtime.ResolveHit(target, 10, false).Damage, Is.EqualTo(10));
            _san.Initialize(80, 23); Assert.That(_runtime.ResolveHit(target, 10, false).Damage, Is.EqualTo(18).Within(.001));
            _san.Initialize(100, 30); Assert.That(_runtime.ResolveHit(target, 10, false).Damage, Is.EqualTo(10));
            _san.Initialize(100, 29); Assert.That(_runtime.ResolveHit(target, 10, false).Damage, Is.EqualTo(18).Within(.001));
            yield return null;
        }
        [UnityTest] public IEnumerator LifestealUsesCreditedDamageAndFiveKillsRecoverExactlyOnce()
        {
            Acquire("maw_feast"); Acquire("maw_tide"); _san.Initialize(100, 50); _health.ApplyDamage(50);
            for (var i = 0; i < 5; i++) Target(10).TryApplyDamage(100, _health, DamageKind.Direct);
            Assert.That(_health.ExactCurrent, Is.EqualTo(52.5f).Within(.001)); Assert.That(_san.Current, Is.EqualTo(53));
            Target(10).TryApplyDamage(100, _health, DamageKind.Direct); Assert.That(_san.Current, Is.EqualTo(53));
            yield return null;
        }
        [UnityTest] public IEnumerator DashPreparesOneCriticalAndBuffIsConsumedByNextAttack()
        {
            Acquire("night_shadow"); var target = Target();
            Assert.That(_controller.TryDash(Vector2.right), Is.True);
            Assert.That(_runtime.NextCriticalReady, Is.True);
            _runtime.BeginAttack(); Assert.That(_runtime.ResolveHit(target, 10, false).Damage, Is.EqualTo(20));
            Assert.That(_runtime.NextCriticalReady, Is.False);
            _runtime.BeginAttack(); Assert.That(_runtime.ResolveHit(target, 10, false).Damage, Is.EqualTo(10));
            yield return null;
        }
        [UnityTest] public IEnumerator BurnRefreshDoesNotPostponeNextTickAndStopsAfterSourceDies()
        {
            Acquire("sun_brand"); var target = Target();
            _runtime.BeginAttack(); var hit = _runtime.ResolveHit(target, 2, false);
            _runtime.ConfirmHit(target, target.transform.position, hit);
            yield return new WaitForSeconds(.6f);
            _runtime.ConfirmHit(target, target.transform.position, hit);
            yield return new WaitForSeconds(.55f);
            Assert.That(target.Current, Is.EqualTo(97), "A refresh must not postpone the first 3-damage tick.");
            _health.ApplyDamage(1000); yield return new WaitForSeconds(1.1f);
            Assert.That(target.Current, Is.EqualTo(97));
        }
        [UnityTest] public IEnumerator LowHealthActivatesReverseCandleAndShellOnlyOnceInRoom()
        {
            Acquire("sun_reverse_candle"); Acquire("maw_shell");
            _health.ApplyDamage(71);
            Assert.That(_runtime.MawShield, Is.EqualTo(15));
            var target = Target(); var hit = _runtime.ResolveHit(target, 10, false);
            Assert.That(hit.Damage, Is.EqualTo(15)); Assert.That(hit.BurnId, Is.EqualTo("sun_reverse_candle"));
            yield return new WaitForSeconds(.5f);
            _health.ApplyDamage(15); Assert.That(_runtime.MawShield, Is.Zero);
            _health.Heal(1); Assert.That(_runtime.MawShield, Is.Zero, "Changing health must not grant a second room shell.");
            yield return null;
        }
        [UnityTest] public IEnumerator BurningKillSplashesEightDamageToAnotherRegisteredEnemy()
        {
            Acquire("sun_brand"); Acquire("sun_embers");
            var victim = Target(3); var neighbor = Target(100);
            _runtime.BeginAttack(); _runtime.ConfirmHit(victim, victim.transform.position, _runtime.ResolveHit(victim, 2, false));
            victim.TryApplyDamage(3, _health, DamageKind.Direct);
            Assert.That(neighbor.Current, Is.EqualTo(92));
            yield return null;
        }
        [UnityTest] public IEnumerator HunterAddsBackAttackBonusToDashCritical()
        {
            Acquire("night_shadow"); Acquire("night_hunter");
            var target = Target(); target.gameObject.AddComponent<Rigidbody2D>().gravityScale = 0;
            target.gameObject.AddComponent<EnemyChaser>();
            target.transform.position = _player.transform.position + Vector3.down;
            Assert.That(_controller.TryDash(Vector2.right), Is.True); _runtime.BeginAttack();
            var hit = _runtime.ResolveHit(target, 10, false);
            Assert.That(hit.BackCritical, Is.True); Assert.That(hit.Damage, Is.EqualTo(25));
            yield return null;
        }
        [UnityTest] public IEnumerator DashDefenseReducesRealDamageAfterInvulnerabilityEnds()
        {
            Acquire("night_shroud"); Assert.That(_controller.TryDash(Vector2.right), Is.True);
            yield return new WaitForSeconds(.3f);
            Assert.That(_runtime.DashDefenseActive, Is.True);
            _health.ApplyDamage(10); Assert.That(_health.ExactCurrent, Is.EqualTo(94).Within(.001));
            yield return new WaitForSeconds(1.3f);
            Assert.That(_runtime.DashDefenseActive, Is.False);
        }
        [UnityTest] public IEnumerator CurtainHasSeededCriticalsWithoutMakingEveryHitCritical()
        {
            Acquire("night_curtain"); var target = Target(); var criticals = 0;
            for (var i = 0; i < 1000; i++)
            { _runtime.BeginAttack(); if (_runtime.ResolveHit(target, 10, false).Critical) criticals++; }
            Assert.That(criticals, Is.InRange(50, 120), "Fixed-seed sample should reflect the 8% critical chance.");
            yield return null;
        }
        [UnityTest] public IEnumerator VeilHidesOutOfCombatAndAttackRevealsPlayer()
        {
            Acquire("night_veil");
            yield return new WaitForSeconds(3.1f);
            Assert.That(_runtime.IsHidden, Is.True); Assert.That(_runtime.MovementMultiplier, Is.EqualTo(1.1f));
            _runtime.BeginAttack(); Assert.That(_runtime.IsHidden, Is.False);
        }
        [UnityTest] public IEnumerator ThreeConsecutiveHitsPrepareOnlyTheNextHungerBonus()
        {
            Acquire("maw_hunger"); var target = Target();
            for (var i = 0; i < 3; i++)
            {
                _runtime.BeginAttack(); var hit = _runtime.ResolveHit(target, 10, false);
                Assert.That(hit.Damage, Is.EqualTo(10)); _runtime.ConfirmHit(target, target.transform.position, hit);
            }
            _runtime.BeginAttack(); Assert.That(_runtime.ResolveHit(target, 10, false).Damage, Is.EqualTo(13.5f).Within(.001));
            _runtime.BeginAttack(); Assert.That(_runtime.ResolveHit(target, 10, false).Damage, Is.EqualTo(10));
            yield return null;
        }
    }
}
