#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Whisper.Combat;
using Whisper.Core;
using Whisper.Player;
using Whisper.Presentation;
using Object = UnityEngine.Object;

namespace Whisper.Tests.PlayMode
{
    public sealed class M2CharacterDiagonalsPlayModeTests
    {
        private static readonly Vector2[] Diagonals = { new(1,1), new(-1,1), new(-1,-1), new(1,-1) };
        private GameObject _player;
        private CombatProfile _profile;
        private InputActionAsset _actions;
        private PlayerController _controller;
        private PlayerAttack _attack;
        private Health _health;
        private CA01VideoMotionTrial _motion;
        private CA01WeaponTrail _trail;
        private SpriteRenderer _hero;
        private Keyboard _keyboard;
        private InputSettings.BackgroundBehavior _background;
        private InputSettings.EditorInputBehaviorInPlayMode _editorInput;
        private static void Set(object owner, string name, object value) =>
            owner.GetType().GetField(name, BindingFlags.Instance|BindingFlags.NonPublic).SetValue(owner,value);

        [UnitySetUp] public IEnumerator Setup()
        {
            _background = InputSystem.settings.backgroundBehavior;
            _editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _actions = ScriptableObject.CreateInstance<InputActionAsset>();
            var map = _actions.AddActionMap("Gameplay");
            var move = map.AddAction("Move", InputActionType.Value); move.expectedControlType = "Vector2";
            move.AddCompositeBinding("2DVector").With("Up","<Keyboard>/w").With("Down","<Keyboard>/s")
                .With("Left","<Keyboard>/a").With("Right","<Keyboard>/d");
            map.AddAction("Attack",InputActionType.Button,"<Keyboard>/j");
            map.AddAction("Skill",InputActionType.Button,"<Keyboard>/q");
            map.AddAction("Dash",InputActionType.Button,"<Keyboard>/space");
            _actions.AddActionMap("UI").AddAction("Restart",InputActionType.Button,"<Keyboard>/r");
            _profile = ScriptableObject.CreateInstance<CombatProfile>(); _profile.skillCooldown = 0;
            _profile.aimAssist.enabled = false;
            _player = new GameObject("M2 diagonal combat integration test"); _player.SetActive(false);
            _player.transform.position = new Vector3(150,150,0);
            var body = _player.AddComponent<Rigidbody2D>(); body.gravityScale = 0; body.constraints = RigidbodyConstraints2D.FreezeRotation;
            _player.AddComponent<CircleCollider2D>().radius = .25f;
            _health = _player.AddComponent<Health>();
            var input = _player.AddComponent<PrototypeInput>(); Set(input,"actions",_actions);
            _controller = _player.AddComponent<PlayerController>();
            _attack = _player.AddComponent<PlayerAttack>(); Set(_attack,"profile",_profile);
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Sprites/chr_hushed_ca01/ca01_character.prefab");
            var rig = Object.Instantiate(prefab,_player.transform,false);
            _hero = rig.GetComponent<SpriteRenderer>();
            _player.AddComponent<CombatEffects>();
            if (Object.FindFirstObjectByType<AudioListener>() == null) _player.AddComponent<AudioListener>();
            _player.SetActive(true); _health.Initialize(30);
            _motion = rig.GetComponent<CA01VideoMotionTrial>();
            _trail = rig.GetComponent<CA01WeaponTrail>();
            yield return null;
        }
        [UnityTearDown] public IEnumerator Teardown()
        {
            Time.timeScale = 1;
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            if (_player != null) Object.Destroy(_player);
            if (_profile != null) Object.Destroy(_profile);
            if (_actions != null) Object.Destroy(_actions);
            yield return null;
            InputSystem.settings.backgroundBehavior = _background;
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
        }
        private static IEnumerator Until(Func<bool> predicate, float timeout = 3)
        {
            var end = Time.realtimeSinceStartup + timeout;
            while (!predicate() && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(predicate(),Is.True,"Timed out waiting for actual combat state");
        }
        private static string Direction(Vector2 facing) => ActionPack04Library.Direction(facing.x,facing.y);

        [UnityTest] public IEnumerator OnlyMissingDiagonalResourcesAreInstalledWithValidSprites()
        {
            var text = Resources.Load<TextAsset>(M2CharacterDiagonals.ResourceRoot+"/manifest");
            var manifest = JsonUtility.FromJson<M2CharacterDiagonals.Manifest>(text.text);
            Assert.DoesNotThrow(()=>M2CharacterDiagonals.Validate(manifest));
            Assert.That(manifest.clips.Length,Is.EqualTo(12));
            foreach (var facing in Diagonals)
                foreach (var action in new[]{"charge","charge_release","hit"})
                {
                    Assert.That(M2CharacterDiagonals.TryGet(action,facing,out var clip),Is.True);
                    foreach (var frame in clip.Frames)
                    {
                        Assert.That(frame.rect.size,Is.EqualTo(new Vector2(256,160)));
                        Assert.That(frame.pivot,Is.EqualTo(new Vector2(128,28)));
                        Assert.That(frame.pixelsPerUnit,Is.EqualTo(48));
                        Assert.That(frame.texture.filterMode,Is.EqualTo(FilterMode.Point));
                        Assert.That(frame.texture.mipmapCount,Is.EqualTo(1));
                    }
                    yield return null;
                }
            foreach (var facing in new[]{Vector2.up,Vector2.down,Vector2.left,Vector2.right})
                foreach (var action in new[]{"charge","charge_release","hit","idle","run","dash"})
                    Assert.That(M2CharacterDiagonals.TryGet(action,facing,out _),Is.False,"Existing directions must not be overridden");
            var spec = manifest.clips[0]; var original = spec.direction; spec.direction = "e";
            Assert.Throws<InvalidOperationException>(()=>M2CharacterDiagonals.Validate(manifest)); spec.direction = original;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator CardinalPosesRetainExactLegacySpritesAndSideMirroring()
        {
            foreach (var facing in new[]{Vector2.down,Vector2.up,Vector2.right,Vector2.left})
                foreach (var action in new[]{"charge","charge_release","hit"})
                {
                    _motion.SetCinematicPose(action,facing,0);
                    yield return new WaitForEndOfFrame();
                    var direction = facing == Vector2.up ? "b" : facing == Vector2.down ? "f" : "s";
                    var key = action+"_"+direction;
                    var frames = Resources.LoadAll<Sprite>("CA01VideoTrial/"+key);
                    Array.Sort(frames,(a,b)=>string.CompareOrdinal(a.name,b.name));
                    Assert.That(_motion.CurrentClip,Is.EqualTo(key));
                    Assert.That(_hero.sprite,Is.SameAs(frames[0]));
                    Assert.That(_hero.flipX,Is.EqualTo(facing == Vector2.left));
                }
            _motion.ClearCinematicPose(); LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator AllFourReleasesUseRealContactFramesAndHoldThroughImpactPause()
        {
            int strikes = 0;
            _attack.ActiveWindowOpened += ()=>{ strikes++; _attack.PauseForImpact(.15f); };
            for (int i = 0; i < Diagonals.Length; i++)
            {
                var facing = Diagonals[i]; var direction = Direction(facing);
                _controller.Face(facing);
                Assert.That(_attack.BeginSkillCharge(),Is.True);
                Assert.That(_motion.CurrentClip,Is.EqualTo("m2/charge_"+direction));
                if (i % 2 == 0) { yield return new WaitForSeconds(.08f); Assert.That(_attack.ReleaseSkillCharge(),Is.True); }
                else yield return Until(()=>!_attack.IsCharging);
                Assert.That(_attack.ReleasedCharge,i%2 == 0 ? Is.LessThan(1) : Is.EqualTo(1));
                yield return Until(()=>_attack.Phase == "STRIKE");
                yield return new WaitForEndOfFrame();
                M2CharacterDiagonals.TryGet("charge_release",facing,out var clip);
                Assert.That(_motion.CurrentClip,Is.EqualTo("m2/charge_release_"+direction));
                Assert.That(_hero.sprite,Is.SameAs(clip.Frames[clip.Spec.contactFrame]));
                Assert.That(_hero.flipX,Is.False);
                Assert.That(_trail.SourceFamily,Is.EqualTo("m2-diagonal"));
                Assert.That(_trail.SourceFrame,Is.EqualTo(clip.Spec.contactFrame));
                Assert.That(_trail.SourceSprite,Is.SameAs(_hero.sprite));
                Assert.That(_trail.TrailRenderer.sprite,Is.SameAs(clip.Trails[clip.Spec.contactFrame]));
                var tip = new Vector3((clip.Spec.tipX[6]+.5f-128)/48,(160-clip.Spec.tipY[6]-.5f-28)/48,0);
                Assert.That(Vector3.Distance(_trail.TipWorldPosition,_hero.transform.TransformPoint(tip)),Is.LessThan(.001f));
                var held = _hero.sprite;
                yield return new WaitForSeconds(.05f); yield return new WaitForEndOfFrame();
                Assert.That(_hero.sprite,Is.SameAs(held));
                Assert.That(strikes,Is.EqualTo(i+1));
                _attack.CancelAttack(); yield return new WaitForEndOfFrame();
                Assert.That(_trail.TrailRenderer.enabled,Is.False);
                yield return Until(()=>!_controller.IsImpactPaused);
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator ReaimAcrossLegacyAndDiagonalDirectionsKeepsChargeProgress()
        {
            InputSystem.QueueStateEvent(_keyboard,new KeyboardState(Key.W,Key.D));
            yield return null; yield return null;
            Assert.That(_attack.BeginSkillCharge(),Is.True);
            yield return new WaitForSeconds(.08f);
            foreach (var keys in new[]{new[]{Key.W},new[]{Key.W,Key.A},new[]{Key.S,Key.A}})
            {
                float progress = _attack.ChargeProgress;
                InputSystem.QueueStateEvent(_keyboard,new KeyboardState(keys));
                yield return new WaitForSeconds(keys[0] == Key.W ? .10f : .15f); yield return new WaitForEndOfFrame();
                Assert.That(_attack.IsCharging,Is.True);
                Assert.That(_attack.ChargeProgress,Is.GreaterThan(progress));
                Assert.That(_motion.CurrentFrame,Is.GreaterThan(0),"Changing direction must not restart the pose");
                var expected = keys.Length == 1 ? "charge_b" : keys[0] == Key.W ? "m2/charge_nw" : "m2/charge_sw";
                Assert.That(_motion.CurrentClip,Is.EqualTo(expected));
            }
            InputSystem.QueueStateEvent(_keyboard,new KeyboardState(Key.S,Key.D));
            yield return null; yield return null;
            Assert.That(_attack.ReleaseSkillCharge(),Is.True);
            Assert.That(_motion.CurrentClip,Is.EqualTo("m2/charge_release_se"));
            Assert.That(Vector2.Angle(_attack.AttackDirection,new Vector2(1,-1)),Is.LessThan(.1f));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator DamageInterruptsChargeIntoDiagonalHitThenReturnsToMovement()
        {
            _controller.Face(new Vector2(-1,-1));
            Assert.That(_attack.BeginSkillCharge(),Is.True);
            yield return new WaitForSeconds(.05f);
            Assert.That(_health.TryApplyDamage(1),Is.True);
            yield return new WaitForEndOfFrame();
            Assert.That(_attack.IsAttacking,Is.False);
            Assert.That(_motion.CurrentClip,Is.EqualTo("m2/hit_sw"));
            Assert.That(_hero.flipX,Is.False);
            Assert.That(_trail.TrailRenderer.enabled,Is.False);
            yield return new WaitForSeconds(_profile.hurtStun+.06f); yield return new WaitForEndOfFrame();
            Assert.That(_motion.CurrentClip,Does.Not.StartWith("m2/hit_"));
            LogAssert.NoUnexpectedReceived();
        }
    }
}
#endif
