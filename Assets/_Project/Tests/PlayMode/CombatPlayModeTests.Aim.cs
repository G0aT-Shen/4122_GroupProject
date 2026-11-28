using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Whisper.Combat;
using Whisper.Core;
using Whisper.Player;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    public sealed partial class CombatPlayModeTests
    {
        private AttackAim SolveAim(Health current = null, WeaponAimProfile aim = null)
        {
            Physics2D.SyncTransforms();
            return new AttackAimSolver(null).Resolve(Origin, Vector2.right, _health,
                LayerMask.GetMask("Enemy"), aim ?? _profile.combo[0].aim, _profile.aimAssist, current);
        }

        [UnityTest]
        public IEnumerator AimArcIsDeviationPerSideAndDoesNotReachBehindOrBeyondRange()
        {
            var side = Target(new Vector2(.1f, 1.2f));
            Assert.That(SolveAim().Target, Is.EqualTo(side), "90 means +/-90, not +/-45");
            side.transform.position = Origin + new Vector2(-.1f, 1.2f);
            Assert.That(SolveAim().Target, Is.Null);
            side.transform.position = Origin + Vector2.right * 2.2f;
            Assert.That(SolveAim().Target, Is.Null, "Collider overlap cannot extend the center-based lock range");
            side.transform.position = Origin + Vector2.left;
            Assert.That(SolveAim().Target, Is.Null);
            _profile.combo[0].aim.arc = 360;
            Assert.That(SolveAim().Target, Is.EqualTo(side));
            yield break;
        }

        [UnityTest]
        public IEnumerator AimFavorsNearbyTargetsAndResistsSmallScoreChanges()
        {
            var current = Target(Vector2.right * 1.4f, true);
            var challenger = Target(Vector2.right * 1.25f);
            Assert.That(SolveAim().Target, Is.EqualTo(challenger));
            Assert.That(SolveAim(current).Target, Is.EqualTo(current));
            challenger.transform.position = Origin + Vector2.right * .3f;
            Assert.That(SolveAim(current).Target, Is.EqualTo(challenger));
            yield break;
        }

        [UnityTest]
        public IEnumerator InvalidCurrentTargetCannotBeRetainedByHysteresis()
        {
            var current = Target(Vector2.right);
            var other = Target(new Vector2(1.4f, .1f));
            _profile.aimAssist.hysteresisMargin = 100;
            current.transform.position = Origin + Vector2.left;
            Assert.That(SolveAim(current).Target, Is.EqualTo(other), "Outside arc");
            current.transform.position = Origin + Vector2.right * 10;
            Assert.That(SolveAim(current).Target, Is.EqualTo(other), "Outside range");
            current.transform.position = Origin + Vector2.right;
            current.gameObject.SetActive(false);
            Assert.That(SolveAim(current).Target, Is.EqualTo(other), "Inactive");
            current.gameObject.SetActive(true);
            current.ApplyDamage(100);
            Assert.That(SolveAim(current).Target, Is.EqualTo(other), "Dead");
            yield break;
        }

        [UnityTest]
        public IEnumerator InvulnerableTargetIsDeprioritizedButRemainsAFallback()
        {
            var current = Target(Vector2.right);
            var other = Target(Vector2.right * 1.3f);
            current.GrantInvulnerability(10);
            Assert.That(SolveAim(current).Target, Is.EqualTo(other));
            other.gameObject.SetActive(false);
            Assert.That(SolveAim(current).Target, Is.EqualTo(current));
            yield break;
        }

        [UnityTest]
        public IEnumerator NeutralIgnoredAndIneligibleUnitsNeverEnterAimCandidates()
        {
            var ignored = Target(Vector2.right);
            var flags = ignored.gameObject.AddComponent<AutoLockTarget>();
            flags.IgnoreAutoLock = true;
            Assert.That(SolveAim().Target, Is.Null);
            flags.IgnoreAutoLock = false; flags.HomingEligible = false;
            Assert.That(SolveAim().Target, Is.Null);
            flags.HomingEligible = true; flags.UnitType = "GunBombUnit";
            _profile.combo[0].aim.ignoreUnitTypes = new[] { "GunBombUnit" };
            Assert.That(SolveAim().Target, Is.Null);
            _profile.combo[0].aim.ignoreUnitTypes = new string[0];
            ignored.gameObject.layer = LayerMask.NameToLayer("Default");
            Assert.That(SolveAim().Target, Is.Null, "Non-hostile layers");
            yield break;
        }

        [UnityTest]
        public IEnumerator AimSwitchesOffForGlobalWeaponAndManualOverrides()
        {
            Target(new Vector2(1, .5f));
            _profile.aimAssist.enabled = false;
            Assert.That(SolveAim().Target, Is.Null);
            _profile.aimAssist.enabled = true; _profile.combo[0].aim.autoLock = false;
            Assert.That(SolveAim().Target, Is.Null);
            _profile.combo[0].aim.autoLock = true; _profile.combo[0].aim.manualAiming = true;
            Assert.That(SolveAim().Target, Is.Null);
            Assert.That(SolveAim().Direction, Is.EqualTo(Vector2.right));
            yield break;
        }

        [UnityTest]
        public IEnumerator SoftLockTurnsPoseAndDamageTowardTargetThenFreezesTheSwing()
        {
            var target = Target(new Vector2(.8f, 1));
            Assert.That(_attack.TryAttack(Time.time), Is.True);
            Assert.That(_attack.AimTarget, Is.EqualTo(target));
            Assert.That(Vector2.Angle(_attack.AttackDirection, new Vector2(.8f, 1)), Is.LessThan(.1f));
            Assert.That(Vector2.Angle(_controller.Facing, _attack.AttackDirection), Is.LessThan(.1f));
            var direction = _attack.AttackDirection;
            yield return Until(() => target.Current < 100);
            Assert.That(target.Current, Is.EqualTo(98));
            target.transform.position = Origin + Vector2.left;
            yield return null;
            Assert.That(_attack.AttackDirection, Is.EqualTo(direction), "An active melee swing must not track/rotate");
        }

        [UnityTest]
        public IEnumerator WallBlocksBothAcquisitionAndDamage()
        {
            var target = Target(Vector2.right * 1.4f);
            var wall = new GameObject("Aim Test Wall"); _objects.Add(wall);
            wall.transform.position = Origin + Vector2.right * .7f;
            wall.AddComponent<BoxCollider2D>().size = new Vector2(.15f, 2);
            Physics2D.SyncTransforms();
            _attack.TryAttack(Time.time);
            Assert.That(_attack.AimTarget, Is.Null);
            yield return Until(() => !_attack.IsAttacking);
            Assert.That(target.Current, Is.EqualTo(100));
        }

        [UnityTest]
        public IEnumerator ChargeTracksMovingTargetAndReleaseResolvesTheSameFrame()
        {
            var target = Target(Vector2.right * 1.3f);
            Assert.That(_attack.BeginSkillCharge(), Is.True);
            target.transform.position = Origin + new Vector2(1, 1.3f);
            Physics2D.SyncTransforms();
            yield return null; yield return null;
            Assert.That(Vector2.Angle(_attack.AttackDirection, new Vector2(1, 1.3f)), Is.LessThan(.1f));
            // Move again and release without allowing an Update in between.
            target.transform.position = Origin + new Vector2(.3f, 1.3f);
            Physics2D.SyncTransforms();
            Assert.That(_attack.ReleaseSkillCharge(), Is.True);
            Assert.That(Vector2.Angle(_attack.AttackDirection, new Vector2(.3f, 1.3f)), Is.LessThan(.1f));
            Assert.That(Vector2.Angle(_controller.Facing, _attack.AttackDirection), Is.LessThan(.1f));
            yield return Until(() => !_attack.IsAttacking);
            Assert.That(target.Current, Is.LessThan(100));
        }

        [UnityTest]
        public IEnumerator ChargeCanSwitchAfterDeathAndCancellationClearsItsTarget()
        {
            var current = Target(Vector2.right);
            var other = Target(new Vector2(1.2f, .2f));
            _attack.BeginSkillCharge();
            Assert.That(_attack.AimTarget, Is.EqualTo(current));
            current.ApplyDamage(100);
            Physics2D.SyncTransforms();
            _attack.ReleaseSkillCharge();
            Assert.That(_attack.AimTarget, Is.EqualTo(other));
            _attack.CancelAttack();
            Assert.That(_attack.AimTarget, Is.Null);
            yield break;
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator ChargePoseAndWeaponTrailFollowTheNewFacingWithoutRestartingCharge()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Art/Sprites/chr_hushed_ca01/ca01_character.prefab");
            var rig = Object.Instantiate(prefab, _player.transform, false);
            _videoTrial = rig.GetComponent<CA01VideoMotionTrial>();
            Assert.That(_videoTrial.Available, Is.True, _videoTrial.ResourceIssue);
            var target = Target(Vector2.right * 1.2f);
            _attack.BeginSkillCharge();
            yield return new WaitForSeconds(.34f);
            target.transform.position = Origin + new Vector2(.1f, 1.2f);
            Physics2D.SyncTransforms();
            yield return new WaitForSeconds(.16f); yield return null;
            Assert.That(_attack.IsCharging, Is.True);
            Assert.That(_videoTrial.CurrentClip, Is.EqualTo("charge_b"));
            Assert.That(_videoTrial.CurrentFrame, Is.EqualTo(11), "Reaiming keeps the settled charge pose");
            _attack.ReleaseSkillCharge();
            Assert.That(_videoTrial.CurrentClip, Is.EqualTo("charge_release_b"));
            yield return Until(() => _attack.Phase == "STRIKE"); yield return null;
            Assert.That(rig.GetComponent<SpriteRenderer>().sprite.name, Does.StartWith("charge_release_b_"));
        }
#endif

        [UnityTest]
        public IEnumerator MouseDefaultUsesFacingAndCursorOverrideAlsoWorksForQ()
        {
            var cameraObject = new GameObject("Aim Test Camera"); _objects.Add(cameraObject);
            var camera = cameraObject.AddComponent<Camera>(); camera.orthographic = true;
            camera.transform.position = new Vector3(Origin.x, Origin.y, -10);
            Set(_input, "_camera", camera);
            var runtime = (InputActionAsset)typeof(PrototypeInput).GetField("_runtimeActions",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(_input);
            var map = runtime.FindActionMap("Gameplay"); runtime.Disable();
            map.AddAction("AimPointer", InputActionType.Value, "<Mouse>/position").expectedControlType = "Vector2";
            Set(_input, "_aimPointer", map.FindAction("AimPointer")); map.Enable();
            var mouse = InputSystem.AddDevice<Mouse>();
            runtime.devices = new InputDevice[] { mouse };
            try
            {
                var screen = camera.WorldToScreenPoint(Origin + Vector2.up * 3);
                InputSystem.Update();
                InputSystem.QueueStateEvent(mouse, new MouseState { position = screen });
                InputSystem.Update();
                Assert.That(Vector2.Angle(_input.CursorDirection(Origin, Vector2.right), Vector2.up), Is.LessThan(.1f),
                    $"Synthetic pointer: expected={screen}; device={mouse.position.ReadValue()}; action={map.FindAction("AimPointer").ReadValue<Vector2>()}");
                var target = Target(new Vector2(1, .3f));
                _attack.TryAttack(Time.time);
                Assert.That(_attack.AimTarget, Is.EqualTo(target), "Default mouse position must not replace facing");
                _attack.CancelAttack(); _controller.Face(Vector2.right);
                _profile.combo[0].aim.useMouseDirection = true;
                _profile.skill.aim.useMouseDirection = true;
                _attack.TryAttack(Time.time);
                Assert.That(_attack.AimTarget, Is.Null, "An enemy outside the cursor cone cannot keep the lock");
                Assert.That(Vector2.Angle(_attack.AttackDirection, Vector2.up), Is.LessThan(.1f));
                _attack.CancelAttack();
                var nearCursor = Target(new Vector2(.45f, 1.2f));
                Assert.That(_attack.BeginSkillCharge(), Is.True);
                Assert.That(_attack.AimTarget, Is.EqualTo(nearCursor), "The cursor can miss the enemy and still soft-lock it");
                InputSystem.QueueStateEvent(mouse, new MouseState { position = camera.WorldToScreenPoint(Origin + Vector2.left * 3) });
                InputSystem.Update();
                Assert.That(_attack.ReleaseSkillCharge(), Is.True);
                Assert.That(_attack.AimTarget, Is.Null, "Release uses the latest cursor position");
                Assert.That(Vector2.Angle(_attack.AttackDirection, Vector2.left), Is.LessThan(.1f));
                _attack.ResetForRun(); _controller.ResetForRun();
                InputSystem.QueueStateEvent(mouse, new MouseState { position = screen });
                InputSystem.Update();
                _profile.aimAssist.attackAtCursor = true;
                Assert.That(_attack.BeginSkillCharge(), Is.True);
                Assert.That(_attack.AimTarget, Is.Null);
                _attack.ReleaseSkillCharge();
                Assert.That(Vector2.Angle(_attack.AttackDirection, Vector2.up), Is.LessThan(.1f));
                _attack.CancelAttack(); _controller.ResetForRun();
                Assert.That(_controller.TryDash(Vector2.right), Is.True);
                Assert.That(Vector2.Angle(_controller.Facing, Vector2.right), Is.LessThan(.1f), "Attack-at-cursor does not redirect dash");
                _controller.ResetForRun(); _profile.aimAssist.dashAtCursor = true;
                Assert.That(_controller.TryDash(Vector2.right), Is.True);
                Assert.That(Vector2.Angle(_controller.Facing, Vector2.up), Is.LessThan(.1f));
            }
            finally { InputSystem.RemoveDevice(mouse); }
            yield break;
        }

        [UnityTest]
        public IEnumerator GamepadMovementAimsWithoutAStaleMouseAttackTakingOver()
        {
            var runtime = (InputActionAsset)typeof(PrototypeInput).GetField("_runtimeActions",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(_input);
            var map = runtime.FindActionMap("Gameplay"); runtime.Disable();
            map.FindAction("Move").AddBinding("<Gamepad>/leftStick");
            map.FindAction("Attack").AddBinding("<Gamepad>/rightShoulder"); map.Enable();
            var gamepad = InputSystem.AddDevice<Gamepad>();
            try
            {
                InputSystem.QueueStateEvent(gamepad, new GamepadState { leftStick = Vector2.up });
                InputSystem.Update();
                _profile.aimAssist.attackAtCursor = true;
                Assert.That(_input.UsesGamepad, Is.True);
                var target = Target(new Vector2(.25f, 1));
                _attack.TryAttack(Time.time);
                Assert.That(_attack.AimTarget, Is.EqualTo(target));
                Assert.That(Vector2.Angle(_attack.AttackDirection, new Vector2(.25f, 1)), Is.LessThan(.1f));
            }
            finally { InputSystem.RemoveDevice(gamepad); }
            yield break;
        }

        [UnityTest]
        public IEnumerator ChargeRetainsTheLastExplicitDirectionWhenMovementStops()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _attack.BeginSkillCharge();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.W));
            yield return null; yield return null;
            Assert.That(Vector2.Angle(_attack.AttackDirection, Vector2.up), Is.LessThan(.1f));
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null; yield return null;
            _attack.ReleaseSkillCharge();
            Assert.That(Vector2.Angle(_attack.AttackDirection, Vector2.up), Is.LessThan(.1f));
        }

        [UnityTest]
        public IEnumerator NonSnappingFireFinishesTurningWithoutRetargetingTheStrike()
        {
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Art/Sprites/chr_hushed_ca01/ca01_character.prefab");
            var rig = Object.Instantiate(prefab, _player.transform, false);
            _videoTrial = rig.GetComponent<CA01VideoMotionTrial>();
#endif
            Target(new Vector2(.3f, 1.2f));
            _profile.combo[0].aim.snapOnFire = false;
            _profile.combo[0].aim.turnSpeed = 90;
            _attack.TryAttack(Time.time);
            var lockedDirection = _attack.AttackDirection;
#if UNITY_EDITOR
            Assert.That(_videoTrial.CurrentClip, Is.EqualTo("attack_s"), "Pose starts from the smooth facing");
#endif
            _profile.combo[0].aim.turnSpeed = 720;
            yield return new WaitForSeconds(.16f);
            Assert.That(Vector2.Angle(_controller.Facing, lockedDirection), Is.LessThan(.1f));
            Assert.That(_attack.AttackDirection, Is.EqualTo(lockedDirection));
#if UNITY_EDITOR
            Assert.That(_videoTrial.CurrentClip, Is.EqualTo("attack_b"));
#endif
        }
    }
}
