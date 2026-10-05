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
using Object = UnityEngine.Object;

namespace Whisper.Tests.PlayMode
{
    // Covers the real tide-hook rig together with input, timing, charge and collision behavior.
    public sealed class CombatPlayModeTests
    {
        private GameObject _player;
        private PlayerAttack _attack;
        private PlayerController _controller;
        private PrototypeInput _input;
        private Health _health;
        private CombatProfile _profile;
        private InputActionAsset _actions;
        private Keyboard _keyboard;
        private readonly List<GameObject> _objects=new();
        private static readonly Vector2 Origin=new(100,100);
        private static void Set(object owner,string field,object value) => owner.GetType().GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(owner,value);

        [UnitySetUp]
        public IEnumerator Setup()
        {
            _actions=ScriptableObject.CreateInstance<InputActionAsset>();
            var gameplay=_actions.AddActionMap("Gameplay");
            var move=gameplay.AddAction("Move",InputActionType.Value);
            move.expectedControlType="Vector2";
            move.AddCompositeBinding("2DVector").With("Up","<Keyboard>/w").With("Down","<Keyboard>/s").With("Left","<Keyboard>/a").With("Right","<Keyboard>/d");
            gameplay.AddAction("Attack",InputActionType.Button,"<Keyboard>/j");
            gameplay.AddAction("Dash",InputActionType.Button,"<Keyboard>/space");
            gameplay.AddAction("Skill",InputActionType.Button,"<Keyboard>/q");
            _actions.AddActionMap("UI").AddAction("Restart",InputActionType.Button,"<Keyboard>/r");
            _profile=ScriptableObject.CreateInstance<CombatProfile>();
            _player=new GameObject("Combat Test Player");_objects.Add(_player);_player.SetActive(false);_player.transform.position=Origin;
            var body=_player.AddComponent<Rigidbody2D>();body.gravityScale=0;body.constraints=RigidbodyConstraints2D.FreezeRotation;body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            _player.AddComponent<CircleCollider2D>().radius=.25f;
            _health=_player.AddComponent<Health>();
            _input=_player.AddComponent<PrototypeInput>();Set(_input,"actions",_actions);
            _controller=_player.AddComponent<PlayerController>();
            _attack=_player.AddComponent<PlayerAttack>();Set(_attack,"profile",_profile);Set(_attack,"enemyLayers",(LayerMask)(1<<LayerMask.NameToLayer("Enemy")));
            _player.SetActive(true);_health.Initialize(30);
            yield return null;
        }
        [UnityTearDown]
        public IEnumerator Teardown()
        {
            if(_keyboard!=null){InputSystem.RemoveDevice(_keyboard);_keyboard=null;}
            foreach(var go in _objects)if(go!=null)Object.Destroy(go);_objects.Clear();
            Object.Destroy(_profile);Object.Destroy(_actions);yield return null;
        }
        private Health Target(Vector2 offset,bool extraCollider=false)
        {
            var go=new GameObject("Test Target");_objects.Add(go);go.layer=LayerMask.NameToLayer("Enemy");go.transform.position=Origin+offset;
            go.AddComponent<CircleCollider2D>().radius=.2f;
            if(extraCollider)go.AddComponent<BoxCollider2D>().size=Vector2.one*.3f;
            var health=go.AddComponent<Health>();health.Initialize(100);Physics2D.SyncTransforms();return health;
        }
        private IEnumerator Until(Func<bool> predicate,float timeout=2)
        {
            float limit=Time.realtimeSinceStartup+timeout;
            while(!predicate() && Time.realtimeSinceStartup<limit)yield return null;
            Assert.That(predicate(),Is.True,"Timed out waiting for combat transition");
        }
        [UnityTest]
        public IEnumerator AttackWaitsForImpactAndDeduplicatesMultipleColliders()
        {
            var target=Target(new Vector2(1.2f,0),true);
            Assert.That(_attack.TryAttack(Time.time),Is.True);
            yield return new WaitForSeconds(.08f);Assert.That(target.Current,Is.EqualTo(100),"Damage during windup");
            yield return Until(()=>!_attack.IsAttacking);
            Assert.That(target.Current,Is.EqualTo(98),"Each swing may damage one target only once");
        }
        [UnityTest]
        public IEnumerator BufferedComboRunsThreeDistinctStrikesAndResets()
        {
            var target=Target(new Vector2(1.2f,0));var steps=new List<int>();_attack.Attacked+=()=>steps.Add(_attack.ComboIndex);
            Assert.That(_attack.TryAttack(Time.time),Is.True);
            yield return Until(()=>_attack.Phase=="RECOVERY");Assert.That(_attack.TryAttack(Time.time),Is.True);
            yield return Until(()=>steps.Count==2);
            yield return Until(()=>_attack.Phase=="RECOVERY");Assert.That(_attack.TryAttack(Time.time),Is.True);
            yield return Until(()=>steps.Count==3);Assert.That(_attack.TryAttack(Time.time),Is.False,"No queued fourth swing");
            yield return Until(()=>!_attack.IsAttacking);
            CollectionAssert.AreEqual(new[]{0,1,2},steps);Assert.That(target.Current,Is.EqualTo(92));
            yield return new WaitForSeconds(.25f);_attack.TryAttack(Time.time);Assert.That(_attack.ComboIndex,Is.Zero);
        }
        [UnityTest]
        public IEnumerator PressDuringWindupCarriesIntoNextComboStep()
        {
            Assert.That(_attack.TryAttack(Time.time), Is.True);
            yield return new WaitForSeconds(.07f);
            Assert.That(_attack.Phase, Is.EqualTo("WINDUP"));
            Assert.That(_attack.TryAttack(Time.time), Is.True);
            yield return Until(() => _attack.IsAttacking && _attack.ComboIndex == 1);
        }
        [UnityTest]
        public IEnumerator DashMovesStopsAtWallAndHasBoundedInvulnerability()
        {
            var wall=new GameObject("Test Wall");_objects.Add(wall);wall.transform.position=Origin+Vector2.right*1.8f;
            wall.AddComponent<BoxCollider2D>().size=new Vector2(.2f,4);Physics2D.SyncTransforms();
            Assert.That(_controller.TryDash(Vector2.right),Is.True);
            Assert.That(_health.TryApplyDamage(1),Is.False);
            Assert.That(_controller.TryDash(Vector2.right),Is.False);
            yield return new WaitForSeconds(.27f);
            float distance=_player.transform.position.x-Origin.x;
            Assert.That(distance,Is.GreaterThan(.6f).And.LessThan(1.5f));
            Assert.That(_controller.IsDashing,Is.False);Assert.That(_health.IsInvulnerable,Is.False);
            Assert.That(_health.TryApplyDamage(1),Is.True);Assert.That(_controller.TryDash(Vector2.right),Is.False);
        }
        [UnityTest]
        public IEnumerator MeleeAndSkillCannotDamageThroughWalls()
        {
            var target=Target(new Vector2(1.2f,0));
            var wall=new GameObject("Blocking Wall");_objects.Add(wall);wall.transform.position=Origin+Vector2.right*.6f;
            wall.AddComponent<BoxCollider2D>().size=new Vector2(.15f,4);Physics2D.SyncTransforms();
            _attack.TryAttack(Time.time);yield return Until(()=>!_attack.IsAttacking);
            Assert.That(target.Current,Is.EqualTo(100));
            Assert.That(_attack.TrySkill(),Is.True);yield return Until(()=>!_attack.IsAttacking);
            Assert.That(target.Current,Is.EqualTo(100));
        }
        [UnityTest]
        public IEnumerator SkillHasIndependentCooldownAndCannotOverlapDash()
        {
            var target=Target(new Vector2(1.3f,0),true);
            Assert.That(_attack.TrySkill(),Is.True);Assert.That(_controller.TryDash(Vector2.right),Is.False);
            yield return Until(()=>!_attack.IsAttacking);
            Assert.That(target.Current,Is.EqualTo(94));Assert.That(_attack.TrySkill(),Is.False);
            Assert.That(_attack.TryAttack(Time.time),Is.True,"Skill cooldown does not block normal attacks");
        }

        [UnityTest]
        public IEnumerator ChargeDoesNoEarlyDamageAndFullChargeAutoReleases()
        {
            var target=Target(new Vector2(3f,0),true);
            Assert.That(_attack.BeginSkillCharge(),Is.True);
            Assert.That(_attack.Phase,Is.EqualTo("CHARGE"));
            yield return new WaitForSeconds(.25f);
            Assert.That(target.Current,Is.EqualTo(100));
            Assert.That(_attack.SkillCooldownRemaining,Is.Zero,"Holding cannot consume cooldown");
            Assert.That(_attack.TryAttack(Time.time),Is.False);
            yield return Until(()=>!_attack.IsCharging);
            Assert.That(_attack.ReleasedCharge,Is.EqualTo(1).Within(.001f));
            Assert.That(_attack.CurrentMove.damage,Is.EqualTo(9));
            Assert.That(_controller.TryDash(Vector2.right),Is.False,"Released windup cannot be canceled");
            yield return Until(()=>!_attack.IsAttacking);
            Assert.That(target.Current,Is.EqualTo(91),"Full charge extends range and still hits once");
        }

        [UnityTest]
        public IEnumerator PartialChargeReleaseScalesDamageAndLocksDirection()
        {
            var target=Target(new Vector2(1.3f,0));
            Assert.That(_attack.BeginSkillCharge(),Is.True);
            yield return new WaitForSeconds(.3f);
            var progress=_attack.ChargeProgress;
            _controller.Face(Vector2.left);
            Assert.That(_attack.ReleaseSkillCharge(),Is.True);
            Assert.That(_attack.AttackDirection.x,Is.GreaterThan(.9f));
            var damage=Mathf.RoundToInt(Mathf.Lerp(6,9,progress));
            Assert.That(_attack.CurrentMove.damage,Is.EqualTo(damage));
            Assert.That(_attack.SkillCooldownRemaining,Is.GreaterThan(2.8f));
            yield return Until(()=>!_attack.IsAttacking);
            Assert.That(target.Current,Is.EqualTo(100-damage));
        }

        [UnityTest]
        public IEnumerator ChargeDashAndUiCancellationNeverReleaseOrSpendCooldown()
        {
            var target=Target(new Vector2(1.3f,0));
            Assert.That(_attack.BeginSkillCharge(),Is.True);
            yield return new WaitForSeconds(.1f);
            Assert.That(_controller.TryDash(Vector2.up),Is.True);
            Assert.That(_attack.ReleaseSkillCharge(),Is.False);
            Assert.That(_attack.SkillCooldownRemaining,Is.Zero);
            yield return Until(()=>!_controller.IsDashing);
            Assert.That(_attack.BeginSkillCharge(),Is.True);
            _input.SwitchToUi();yield return null;
            Assert.That(_attack.IsCharging,Is.False);
            Assert.That(_attack.ReleaseSkillCharge(),Is.False);
            Assert.That(_attack.SkillCooldownRemaining,Is.Zero);
            yield return new WaitForSeconds(.8f);
            Assert.That(target.Current,Is.EqualTo(100));
        }

        [UnityTest]
        public IEnumerator ArcDoesNotHitBehindAndReturnHookPullsEnemy()
        {
            _profile.combo[0].radius=2.1f;
            var behind=Target(new Vector2(-.8f,0));
            _attack.TryAttack(Time.time);yield return Until(()=>!_attack.IsAttacking);
            Assert.That(behind.Current,Is.EqualTo(100),"Broad overlap must be filtered by facing arc");
            var target=Target(new Vector2(1.3f,0),true);
            var body=target.gameObject.AddComponent<Rigidbody2D>();body.gravityScale=0;
            var chaser=target.gameObject.AddComponent<Whisper.Enemy.EnemyChaser>();
            Set(chaser,"target",_player.transform);Set(chaser,"targetHealth",_health);Set(chaser,"moveSpeed",0f);
            Assert.That(_attack.TryAttack(Time.time),Is.True);
            Assert.That(_attack.ComboIndex,Is.EqualTo(1));
            yield return Until(()=>target.Current<100);
            yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();
            Assert.That(target.Current,Is.EqualTo(98));
            Assert.That(body.linearVelocity.x,Is.LessThan(0),"Return hook must pull toward the player");
        }

        [UnityTest]
        public IEnumerator KeyboardQPressAndReleaseActuallyDrivesCharge()
        {
            var previousBackground=InputSystem.settings.backgroundBehavior;
#if UNITY_EDITOR
            var previousEditorInput=InputSystem.settings.editorInputBehaviorInPlayMode;
#endif
            try
            {
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
                _keyboard=InputSystem.AddDevice<Keyboard>();
                InputSystem.QueueStateEvent(_keyboard,new KeyboardState(Key.Q));
                yield return Until(()=>_attack.IsCharging);
                yield return new WaitForSeconds(.1f);
                InputSystem.QueueStateEvent(_keyboard,new KeyboardState());
                yield return Until(()=>!_attack.IsCharging);
                Assert.That(_attack.IsSkill,Is.True);
                Assert.That(_attack.ReleasedCharge,Is.GreaterThan(0).And.LessThan(1));
                yield return Until(()=>!_attack.IsAttacking);
            }
            finally
            {
                InputSystem.settings.backgroundBehavior=previousBackground;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode=previousEditorInput;
#endif
            }
        }
        [UnityTest]
        public IEnumerator HurtUiAndDeathCancelBufferedActions()
        {
            var target=Target(new Vector2(1.2f,0));
            _attack.TryAttack(Time.time);_health.ApplyDamage(1);
            yield return new WaitForSeconds(.3f);Assert.That(target.Current,Is.EqualTo(100));
            Assert.That(_attack.IsAttacking,Is.False);
            _attack.TryAttack(Time.time);_input.SwitchToUi();yield return null;
            Assert.That(_attack.IsAttacking,Is.False);Assert.That(_controller.TryDash(Vector2.right),Is.False);
            _input.SwitchToGameplay();_health.Initialize(10);_health.ApplyDamage(100);
            Assert.That(_attack.TryAttack(Time.time),Is.False);Assert.That(_attack.TrySkill(),Is.False);Assert.That(_controller.TryDash(Vector2.right),Is.False);
        }
        [UnityTest]
        public IEnumerator KeyboardSpaceActuallyStartsDashAndUiDisablesIt()
        {
            var previousBackground = InputSystem.settings.backgroundBehavior;
#if UNITY_EDITOR
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
#endif
            try
            {
                // Synthetic keyboard input must also reach gameplay in a headless test run.
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
                var starts=0;
                _controller.DashStarted+=()=>starts++;
                _keyboard=InputSystem.AddDevice<Keyboard>();
                InputSystem.QueueStateEvent(_keyboard,new KeyboardState(Key.Space,Key.D));yield return null;yield return new WaitForFixedUpdate();
                Assert.That(starts,Is.EqualTo(1));Assert.That(_controller.Facing.x,Is.GreaterThan(.9f));
                InputSystem.QueueStateEvent(_keyboard,new KeyboardState());yield return new WaitForSeconds(.85f);
                _input.SwitchToUi();InputSystem.QueueStateEvent(_keyboard,new KeyboardState(Key.Space));yield return null;
                Assert.That(_controller.IsDashing,Is.False);Assert.That(starts,Is.EqualTo(1));
            }
            finally
            {
                InputSystem.settings.backgroundBehavior = previousBackground;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
#endif
            }
        }
        [UnityTest]
        public IEnumerator EffectsCanDisableAfterTheirPoolWasDestroyed()
        {
            var effects=_player.AddComponent<Whisper.Presentation.CombatEffects>();
            var pool=(GameObject)typeof(Whisper.Presentation.CombatEffects)
                .GetField("_root",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(effects);
            // Reproduce scene teardown ordering without depending on root traversal order.
            Object.DestroyImmediate(pool);
            _player.SetActive(false);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }
#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator RealCA01RigHoldsRaisedChargePoseAndReleasesWithoutRewind()
        {
            var prefab=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Sprites/chr_hushed_ca01/ca01_character.prefab");
            var rig=Object.Instantiate(prefab,_player.transform,false);
            var animator=rig.GetComponent<Animator>();var renderer=rig.GetComponent<SpriteRenderer>();
            Assert.That(_attack.BeginSkillCharge(),Is.True);
            yield return new WaitForSeconds(.15f);
            Assert.That(renderer.sprite.name,Is.EqualTo("attack3_s_004"));
            Assert.That(renderer.color.a,Is.EqualTo(1));
            Assert.That(animator.speed,Is.Zero);
            Assert.That(_attack.ReleaseSkillCharge(),Is.True);
            animator.Update(0);
            Assert.That(renderer.sprite.name,Is.EqualTo("attack3_s_004"),"Release must continue the held pose, not rewind it");
            yield return Until(()=>!_attack.IsAttacking);
            yield return null;
            Assert.That(renderer.sprite.name,Is.EqualTo("idle_s_000"));
            Assert.That(animator.speed,Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator RealCA01RigShowsStrikePoseAtDamageWindow()
        {
            var prefab=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Sprites/chr_hushed_ca01/ca01_character.prefab");
            Assert.That(prefab,Is.Not.Null);
            var rig=Object.Instantiate(prefab,_player.transform,false);
            var animator=rig.GetComponent<Animator>();
            var renderer=rig.GetComponent<SpriteRenderer>();
            _attack.ActiveWindowOpened+=()=>_attack.PauseForImpact(.2f);
            Assert.That(_attack.TrySkill(),Is.True);
            yield return Until(()=>_attack.Phase=="STRIKE");yield return null;
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("attack3_s"),Is.True);
            Assert.That(renderer.sprite.name,Is.EqualTo("attack3_s_006"),"Tide-hook contact is authored at frame index six");
        }
#endif
    }
}
