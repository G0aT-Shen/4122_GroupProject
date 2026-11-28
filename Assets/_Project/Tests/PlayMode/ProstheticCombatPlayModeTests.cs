using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Whisper.Combat;
using Whisper.Core;
using Whisper.Player;
using Whisper.Prosthetics;
using Whisper.Presentation;
using Object = UnityEngine.Object;

namespace Whisper.Tests.PlayMode
{
    public sealed class ProstheticCombatPlayModeTests
    {
        private GameObject _player;
        private Health _health;
        private SanState _san;
        private PlayerAttack _attack;
        private PlayerController _controller;
        private PrototypeInput _input;
        private ProstheticCombatRuntime _runtime;
        private CombatProfile _profile;
        private InputActionAsset _actions;
        private Keyboard _keyboard;
        private Gamepad _gamepad;
        private readonly List<GameObject> _targets = new();
        private InputSettings.BackgroundBehavior _oldBackground;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _oldEditorInput;
#endif
        private static readonly Vector2 Origin = new(200, 200);
        private static void Set(object owner, string field, object value) =>
            owner.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(owner, value);

        [UnitySetUp]
        public IEnumerator Setup()
        {
            _oldBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            _oldEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            _actions = ScriptableObject.CreateInstance<InputActionAsset>();
            var gameplay = _actions.AddActionMap("Gameplay");
            gameplay.AddAction("Move", InputActionType.Value).expectedControlType = "Vector2";
            gameplay.AddAction("Attack", InputActionType.Button, "<Keyboard>/j");
            gameplay.AddAction("Dash", InputActionType.Button, "<Keyboard>/space");
            var skill = gameplay.AddAction("Skill", InputActionType.Button, "<Keyboard>/q");
            skill.AddBinding("<Gamepad>/leftShoulder");
            _actions.AddActionMap("UI").AddAction("Restart", InputActionType.Button, "<Keyboard>/r");
            _profile = ScriptableObject.CreateInstance<CombatProfile>();
            _player = new GameObject("Prosthetic Test Player"); _player.SetActive(false);
            _player.transform.position = Origin;
            var body = _player.AddComponent<Rigidbody2D>(); body.gravityScale = 0;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            _player.AddComponent<CircleCollider2D>().radius = .25f;
            _health = _player.AddComponent<Health>(); _san = _player.AddComponent<SanState>();
            _input = _player.AddComponent<PrototypeInput>(); Set(_input, "actions", _actions);
            _controller = _player.AddComponent<PlayerController>();
            _attack = _player.AddComponent<PlayerAttack>(); Set(_attack, "profile", _profile);
            _runtime = _player.AddComponent<ProstheticCombatRuntime>();
            _player.SetActive(true); _health.Initialize(20); _san.Initialize(100, 100);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            if (_gamepad != null) InputSystem.RemoveDevice(_gamepad);
            _keyboard = null; _gamepad = null;
            Object.Destroy(_player);
            foreach (var target in _targets) if (target != null) Object.Destroy(target);
            _targets.Clear(); Object.Destroy(_profile); Object.Destroy(_actions);
            yield return null;
            InputSystem.settings.backgroundBehavior = _oldBackground;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = _oldEditorInput;
#endif
        }

        private Health Target(Vector2 offset)
        {
            var go = new GameObject("Prosthetic target"); _targets.Add(go);
            go.layer = LayerMask.NameToLayer("Enemy"); go.transform.position = Origin + offset;
            go.AddComponent<CircleCollider2D>().radius = .2f;
            var health = go.AddComponent<Health>(); health.Initialize(100); Physics2D.SyncTransforms();
            return health;
        }

        private static IEnumerator Until(Func<bool> predicate, float seconds = 2)
        {
            var deadline = Time.realtimeSinceStartup + seconds;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(predicate(), Is.True, "Combat transition timed out");
        }

        [UnityTest]
        public IEnumerator RendVisualShowsTheCalibratedContactAtTheRealHitWindow()
        {
            var visualObject = new GameObject("Calibrated visual", typeof(Animator), typeof(SpriteRenderer));
            visualObject.transform.SetParent(_player.transform, false);
            var visual = visualObject.AddComponent<CA01VideoMotionTrial>();
            _runtime.Bind(2, 0, 0); _controller.Face(new Vector2(-1, 1));
            int contacts = 0;
            _attack.ActiveWindowOpened += () =>
            {
                Assert.That(ActionPack04Library.TryGet("rend", _attack.AttackDirection, out var clip), Is.True);
                Assert.That(visual.CurrentClip, Is.EqualTo("pack04/rend_" + ActionPack04Library.Direction(_attack.AttackDirection.x, _attack.AttackDirection.y)));
                Assert.That(visual.CurrentFrame, Is.EqualTo(clip.Spec.contactFrame)); contacts++;
            };
            Assert.That(_attack.TryProstheticSkill(), Is.True);
            yield return Until(() => !_attack.IsAttacking);
            Assert.That(contacts, Is.EqualTo(1));
            Assert.That(visualObject.GetComponent<SpriteRenderer>().flipX, Is.False);
            Assert.That(_profile.combo[2].damage, Is.EqualTo(4));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator WhirlFinisherVisualStartsAtItsCalibratedContactWithoutChangingTheCombo()
        {
            var visualObject = new GameObject("Calibrated finisher visual", typeof(Animator), typeof(SpriteRenderer));
            visualObject.transform.SetParent(_player.transform, false);
            var visual = visualObject.AddComponent<CA01VideoMotionTrial>();
            _runtime.Bind(3, 0, 0); int contacts = 0;
            _attack.ActiveWindowOpened += () =>
            {
                if (!_attack.IsWhirlFinisher) return;
                Assert.That(ActionPack04Library.TryGet("whirl", _attack.AttackDirection, out var clip), Is.True);
                Assert.That(visual.CurrentFrame, Is.EqualTo(clip.Spec.contactFrame));
                Assert.That(visual.CurrentClip, Does.StartWith("pack04/whirl_")); contacts++;
            };
            Assert.That(_attack.TryAttack(Time.time), Is.True);
            yield return Until(() => _attack.Phase == "RECOVERY"); _attack.TryAttack(Time.time);
            yield return Until(() => _attack.ComboIndex == 1);
            yield return Until(() => _attack.Phase == "RECOVERY"); _attack.TryAttack(Time.time);
            yield return Until(() => _attack.ComboIndex == 2);
            yield return Until(() => !_attack.IsAttacking);
            Assert.That(contacts, Is.EqualTo(1));
            Assert.That(_profile.combo[2].windup, Is.EqualTo(.16f));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ArmDamageIsFractionalAndDoesNotBuffOrReplaceApprovedQ()
        {
            _runtime.Bind(1, 0, 0); var front = Target(Vector2.right * 1.2f);
            Assert.That(_attack.TryAttack(Time.time), Is.True);
            yield return Until(() => !_attack.IsAttacking);
            Assert.That(front.ExactCurrent, Is.EqualTo(97.7f).Within(.001f));
            Assert.That(_attack.TryProstheticSkill(), Is.False);
            Assert.That(_attack.TrySkill(), Is.True);
            yield return Until(() => !_attack.IsAttacking);
            Assert.That(front.ExactCurrent, Is.EqualTo(91.7f).Within(.001f), "Q keeps its original 6 damage");
            Assert.That(_profile.combo[0].damage, Is.EqualTo(2), "Shared profile must not be mutated");
            _runtime.Unbind(); Assert.That(_runtime.NormalDamageMultiplier, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator RendOnlyHitsForwardAndHasItsOwnSixSecondCooldown()
        {
            _runtime.Bind(2, 0, 0);
            var front = Target(Vector2.right * 1.2f); var back = Target(Vector2.left);
            Assert.That(_attack.TryProstheticSkill(), Is.True);
            Assert.That(_attack.IsProstheticSkill, Is.True);
            Assert.That(_attack.ProstheticCooldownRemaining, Is.InRange(5.95f, 6f));
            Assert.That(_attack.SkillCooldownRemaining, Is.Zero);
            yield return Until(() => !_attack.IsAttacking);
            Assert.That(front.Current, Is.EqualTo(96)); Assert.That(back.Current, Is.EqualTo(100));
            Assert.That(_attack.TryProstheticSkill(), Is.False);
            Assert.That(_attack.BeginSkillCharge(), Is.True, "Rend must not consume Q's cooldown");
            yield return null; Assert.That(_attack.IsCharging, Is.True);
            _attack.CancelAttack(); Assert.That(_attack.SkillCooldownRemaining, Is.Zero);
        }

        [UnityTest]
        public IEnumerator ThirdComboHitsBehindOnlyWithLevelThreeArm()
        {
            _runtime.Bind(3, 0, 0); var back = Target(Vector2.left * 1.2f);
            _attack.TryAttack(Time.time);
            yield return Until(() => _attack.Phase == "RECOVERY");
            Assert.That(back.Current, Is.EqualTo(100)); _attack.TryAttack(Time.time);
            yield return Until(() => _attack.ComboIndex == 1);
            yield return Until(() => _attack.Phase == "RECOVERY");
            Assert.That(back.Current, Is.EqualTo(100)); _attack.TryAttack(Time.time);
            yield return Until(() => _attack.ComboIndex == 2);
            Assert.That(_attack.IsWhirlFinisher, Is.True);
            yield return Until(() => !_attack.IsAttacking);
            Assert.That(back.ExactCurrent, Is.EqualTo(95.4f).Within(.001f));
        }

        private static bool MarkedNear(Sprite sprite, Vector2 localPoint)
        {
            var x = Mathf.RoundToInt(sprite.pivot.x + localPoint.x * sprite.pixelsPerUnit);
            var y = Mathf.RoundToInt(sprite.pivot.y + localPoint.y * sprite.pixelsPerUnit);
            for (var dy = -2; dy <= 2; dy++)
            for (var dx = -2; dx <= 2; dx++)
                if (sprite.texture.GetPixel(x + dx, y + dy).a > .5f) return true;
            return false;
        }

        [UnityTest]
        public IEnumerator WhirlMarksEverySideOnTheFrameItDamagesBehindAndClearsAfterAttack()
        {
            _runtime.Bind(3, 0, 0);
            var back = Target(Vector2.left * 1.2f);
            var effects = _player.GetComponent<ProstheticStrikeEffects>();
            Assert.That(effects.Visible, Is.False, "No idle glow");
            var observed = false;
            _attack.DamageConfirmed += (target, point, amount) =>
            {
                if (target != back) return;
                observed = true;
                Assert.That(effects.Visible, Is.True, "Back damage must already have a visible circular footprint");
                Assert.That(effects.IsWhirl, Is.True);
                var sprite = effects.EffectRenderer.sprite;
                Assert.That(sprite.pixelsPerUnit, Is.GreaterThanOrEqualTo(128));
                Assert.That(sprite.texture.filterMode, Is.EqualTo(FilterMode.Bilinear));
                foreach (var direction in new[] { Vector2.left, Vector2.right, Vector2.up, Vector2.down })
                    Assert.That(MarkedNear(sprite, direction * (effects.OuterRadius - .035f)), Is.True);
            };
            _attack.TryAttack(Time.time);
            yield return Until(() => _attack.Phase == "RECOVERY"); _attack.TryAttack(Time.time);
            yield return Until(() => _attack.ComboIndex == 1 && _attack.Phase == "RECOVERY"); _attack.TryAttack(Time.time);
            yield return Until(() => !_attack.IsAttacking);
            Assert.That(observed, Is.True); Assert.That(effects.Visible, Is.False);
            _runtime.Unbind(); _attack.TryAttack(Time.time);
            yield return Until(() => _attack.Phase == "RECOVERY");
            Assert.That(effects.Visible, Is.False, "A plain strike must not retain the upgrade's circle");
        }

        [UnityTest]
        public IEnumerator RendMarksOnlyItsForwardFanAndCancellationRemovesTheEffect()
        {
            _runtime.Bind(2, 0, 0);
            var front = Target(Vector2.right * 1.2f); var back = Target(Vector2.left * 1.2f);
            var effects = _player.GetComponent<ProstheticStrikeEffects>();
            var observed = false;
            _attack.DamageConfirmed += (target, point, amount) =>
            {
                observed = true;
                Assert.That(effects.Visible, Is.True); Assert.That(effects.IsWhirl, Is.False);
                Assert.That(MarkedNear(effects.EffectRenderer.sprite, Vector2.right * (effects.OuterRadius - .035f)), Is.True);
                Assert.That(MarkedNear(effects.EffectRenderer.sprite, Vector2.left * 1.2f), Is.False);
            };
            Assert.That(_attack.TryProstheticSkill(), Is.True);
            yield return Until(() => observed);
            Assert.That(front.Current, Is.EqualTo(96)); Assert.That(back.Current, Is.EqualTo(100));
            _attack.CancelAttack();
            Assert.That(effects.Visible, Is.False, "Cancel, hurt and switching rooms share this cleanup path");
        }

        [UnityTest]
        public IEnumerator LegsRetainTwoChargesAndDiscountSecondQueuedRecovery()
        {
            _profile.dashDuration = .04f; _profile.dashCooldown = .4f;
            _runtime.Bind(0, 3, 0);
            Assert.That(_controller.MaxDashCharges, Is.EqualTo(2));
            Assert.That(_controller.EffectiveDashCooldown, Is.EqualTo(.34f).Within(.0001f));
            Assert.That(_controller.TryDash(Vector2.right), Is.True);
            yield return Until(() => !_controller.IsDashing);
            Assert.That(_controller.TryDash(Vector2.right), Is.True);
            Assert.That(_controller.DashCharges, Is.Zero);
            yield return Until(() => _controller.DashCharges == 1);
            Assert.That(_controller.DashRechargeRemaining, Is.InRange(.08f, .175f));
            yield return Until(() => _controller.DashCharges == 2, .3f);
            _runtime.Unbind(); _controller.ResetForRun();
            Assert.That(_controller.MaxDashCharges, Is.EqualTo(2), "Unequipping must retain the approved baseline double dash");
            Assert.That(_controller.EffectiveDashCooldown, Is.EqualTo(.4f).Within(.0001f));
        }

        [UnityTest]
        public IEnumerator LevelTwoLegExtendsTheDashProtectionAfterMovementEnds()
        {
            _runtime.Bind(0, 2, 0); Assert.That(_controller.TryDash(Vector2.right), Is.True);
            yield return new WaitForSeconds(.30f);
            Assert.That(_controller.IsDashing, Is.False);
            Assert.That(_health.IsInvulnerable, Is.True);
            yield return new WaitForSeconds(.2f);
            Assert.That(_health.IsInvulnerable, Is.False);
        }

        [UnityTest]
        public IEnumerator HeartLevelsAccumulateWithoutHealthCompoundingAndUseAbsoluteSanThreshold()
        {
            _runtime.Bind(0, 0, 3); _runtime.Bind(0, 0, 3);
            Assert.That(_health.BaseMaximum, Is.EqualTo(20)); Assert.That(_health.Max, Is.EqualTo(24));
            _san.Initialize(80, 25); Assert.That(_attack.AttackSpeedMultiplier, Is.EqualTo(1));
            _san.ChangeBy(-1, SanChangeReason.Environment);
            Assert.That(_attack.AttackSpeedMultiplier, Is.EqualTo(1.15f));
            Assert.That(_attack.TryAttack(Time.time), Is.True);
            yield return null;
            var before = _attack.Elapsed;
            yield return null;
            Assert.That(_attack.Elapsed - before, Is.EqualTo(Time.deltaTime * 1.15f).Within(.002f));
            _attack.CancelAttack(); Assert.That(_attack.BeginSkillCharge(), Is.True);
            Assert.That(_attack.AttackSpeedMultiplier, Is.EqualTo(1), "Preserve the accepted Q charge timing");
            _runtime.Unbind(); Assert.That(_health.Max, Is.EqualTo(20));
            Assert.That(_san.EnvironmentLossMultiplier, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator KeyboardAndGamepadKeepRendSeparateFromQChargeAndUiInput()
        {
            _runtime.Bind(2, 0, 0); _keyboard = InputSystem.AddDevice<Keyboard>(); _gamepad = InputSystem.AddDevice<Gamepad>();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.C)); yield return null;
            Assert.That(_attack.IsProstheticSkill, Is.True); Assert.That(_attack.IsCharging, Is.False);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState()); yield return null;
            _attack.ResetForRun();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Q)); yield return null;
            Assert.That(_attack.IsCharging, Is.True); Assert.That(_attack.IsProstheticSkill, Is.False);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState()); yield return null;
            _attack.ResetForRun();
            InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(GamepadButton.LeftShoulder)); yield return null;
            Assert.That(_attack.IsProstheticSkill, Is.True); Assert.That(_attack.IsCharging, Is.False);
            InputSystem.QueueStateEvent(_gamepad, new GamepadState()); yield return null; _attack.ResetForRun();
            InputSystem.QueueStateEvent(_gamepad, new GamepadState { leftTrigger = 1 }); yield return null;
            Assert.That(_attack.IsCharging, Is.True);
            InputSystem.QueueStateEvent(_gamepad, new GamepadState()); yield return null; _attack.ResetForRun();
            _input.SwitchToUi();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.C)); yield return null;
            Assert.That(_attack.IsAttacking, Is.False);
        }
    }
}
