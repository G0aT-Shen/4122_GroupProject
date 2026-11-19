#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Whisper.Core;
using Whisper.Enemy;
using Whisper.Presentation;
using Object = UnityEngine.Object;

namespace Whisper.Tests.PlayMode
{
    public sealed class WebbedJuvenileDirectionalPlayModeTests
    {
        private GameObject _root, _owner, _player;
        private Health _target, _health;
        private EnemyChaser _chaser;
        private WebbedJuvenileAttack _attack;
        private Rigidbody2D _body;
        private static readonly Vector2 Origin = new(170,130);
        private static readonly Vector2[] Cardinals = { Vector2.right,Vector2.up,Vector2.left,Vector2.down };
        private static void Set(object owner,string field,object value) => owner.GetType().GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(owner,value);
        private static float Phase(WebbedJuvenileAttack attack) => (float)typeof(WebbedJuvenileAttack).GetField("_stridePhase",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(attack);

        [UnitySetUp] public IEnumerator Setup()
        {
            Time.timeScale=1;
            _root=new GameObject("Existing-pixel juvenile motion test");
            _player=new GameObject("Directional claw target");_player.transform.SetParent(_root.transform);
            _player.transform.position=Origin+Vector2.right*5;
            _player.AddComponent<CircleCollider2D>().radius=.3f;
            _target=_player.AddComponent<Health>();_target.Initialize(100);
            _owner=new GameObject("Directional juvenile");_owner.SetActive(false);_owner.transform.SetParent(_root.transform);_owner.transform.position=Origin;
            _owner.AddComponent<SpriteRenderer>();_body=_owner.AddComponent<Rigidbody2D>();_body.gravityScale=0;_body.freezeRotation=true;
            _owner.AddComponent<CircleCollider2D>().radius=.3f;_health=_owner.AddComponent<Health>();
            _chaser=_owner.AddComponent<EnemyChaser>();Set(_chaser,"target",_player.transform);Set(_chaser,"targetHealth",_target);
            _owner.SetActive(true);_health.Initialize(24);_attack=WebbedJuvenileAttack.TryAttach(_owner,_target);
            yield return null;
        }
        [UnityTearDown] public IEnumerator Teardown() { Time.timeScale=1;Object.Destroy(_root);yield return null; }
        private void Place(Vector2 delta)
        {
            _body.position=Origin;_owner.transform.position=Origin;_body.linearVelocity=Vector2.zero;
            _player.transform.position=Origin+delta;Physics2D.SyncTransforms();
            Set(_attack,"_lastPosition",Origin);Set(_attack,"_readyAt",Time.time);
        }
        private static void Advance(WebbedJuvenileAttack attack,float age) => typeof(WebbedJuvenileAttack)
            .GetMethod("AdvanceAttack",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(attack,new object[]{age});

        [UnityTest] public IEnumerator AllEightGaitsAndBothNewClawsHaveRegisteredSprites()
        {
            Assert.That(WebbedJuvenileMotion.Ready,Is.True);
            foreach(var direction in new[]{"n","ne","e","se","s","sw","w","nw"})
            {
                var unique=new HashSet<Sprite>();
                for(int f=0;f<16;f++)
                {
                    var sprite=WebbedJuvenileMotion.Walk(direction,f);Assert.That(sprite,Is.Not.Null);unique.Add(sprite);
                    Assert.That(sprite.rect.size,Is.EqualTo(new Vector2(256,256)));Assert.That(sprite.pivot,Is.EqualTo(new Vector2(128,48)));
                    Assert.That(sprite.pixelsPerUnit,Is.EqualTo(48));Assert.That(sprite.texture.filterMode,Is.EqualTo(FilterMode.Point));
                }
                Assert.That(unique.Count,Is.EqualTo(16));Assert.That(WebbedJuvenileMotion.Idle(direction),Is.Not.Null);
            }
            foreach(var direction in new[]{Vector2.up,Vector2.down})
                for(int f=0;f<28;f++)Assert.That(WebbedJuvenileMotion.Attack(direction,f),Is.Not.Null);
            yield return null;LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator EveryCardinalAttackLocksItsVisibleDirectionAndHitsOnlyInTheWindow()
        {
            foreach(var facing in Cardinals)
            {
                Place(facing*1.25f);_target.Initialize(100);
                Assert.That(_attack.TryAttack(),Is.True);Assert.That(_attack.LockedDirection,Is.EqualTo(facing));
                Assert.That(_owner.GetComponent<SpriteRenderer>().sprite,Is.SameAs(WebbedJuvenileFrames.Attack(facing,0)));
                Assert.That(_owner.GetComponent<SpriteRenderer>().flipX,Is.EqualTo(facing==Vector2.left));
                Advance(_attack,.57f);Assert.That(_target.Current,Is.EqualTo(100));
                Advance(_attack,.15f);Assert.That(_target.Current,Is.EqualTo(99));
                Advance(_attack,.1f);Assert.That(_target.Current,Is.EqualTo(99));
                Advance(_attack,.5f);Assert.That(_attack.IsAttacking,Is.False);
            }
            yield return null;LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator VerticalAttacksCanBeDodgedAndCannotFollowCrossingTargets()
        {
            Place(Vector2.up*1.25f);Assert.That(_attack.TryAttack(),Is.True);
            _player.transform.position=Origin+Vector2.down*1.25f;Physics2D.SyncTransforms();Advance(_attack,.75f);
            Assert.That(_attack.LockedDirection,Is.EqualTo(Vector2.up));Assert.That(_target.Current,Is.EqualTo(100));Advance(_attack,.5f);
            Place(Vector2.down*1.25f);Assert.That(_attack.TryAttack(),Is.True);_target.GrantDashInvulnerability(2);
            Advance(_attack,.75f);Assert.That(_target.Current,Is.EqualTo(100));
            yield return null;
        }

        [UnityTest] public IEnumerator VerticalDamageAndWallsInterruptOrBlockTheClaw()
        {
            Place(Vector2.up*1.25f);Assert.That(_attack.TryAttack(),Is.True);_health.ApplyDamage(1);
            Assert.That(_attack.IsAttacking,Is.False);Set(_attack,"_readyAt",Time.time+10);
            yield return new WaitForSeconds(.75f);Assert.That(_target.Current,Is.EqualTo(100));Place(Vector2.up*1.25f);
            var wall=new GameObject("North blocking wall");wall.transform.SetParent(_root.transform);wall.transform.position=Origin+Vector2.up*.65f;
            wall.AddComponent<BoxCollider2D>().size=new Vector2(2,.12f);Physics2D.SyncTransforms();Set(_attack,"_readyAt",Time.time);
            Assert.That(_attack.TryAttack(),Is.False);yield return null;
        }

        [UnityTest] public IEnumerator ActualPursuitUsesEveryGaitAndKeepsPhaseWhileStopped()
        {
            foreach(var facing in new[]{new Vector2(1,0),new Vector2(1,1),new Vector2(0,1),new Vector2(-1,1),new Vector2(-1,0),new Vector2(-1,-1),new Vector2(0,-1),new Vector2(1,-1)})
            {
                Place(facing.normalized*5);Set(_attack,"_readyAt",Time.time+100);Set(_chaser,"moveSpeed",2.25f);
                var seen=new HashSet<int>();
                for(int i=0;i<15;i++) { yield return new WaitForFixedUpdate();yield return new WaitForEndOfFrame();if(_attack.CurrentMotion.StartsWith("walk_"))seen.Add(_attack.DisplayedFrame); }
                Assert.That(_attack.CurrentMotion,Is.EqualTo("walk_"+WebbedJuvenileMotion.Direction(facing)));Assert.That(seen.Count,Is.GreaterThan(3));
                Set(_chaser,"moveSpeed",0f);yield return new WaitForSeconds(.1f);var phase=Phase(_attack);
                Assert.That(_attack.CurrentMotion,Does.StartWith("idle_"));yield return new WaitForSeconds(.1f);Assert.That(Phase(_attack),Is.EqualTo(phase).Within(.0001f));
            }
        }

        [UnityTest] public IEnumerator ABlockedBodyStopsCyclingAndPauseHoldsTheDisplayedPose()
        {
            Place(Vector2.right*5);Set(_attack,"_readyAt",Time.time+100);
            var wall=new GameObject("Gait collision stop");wall.transform.SetParent(_root.transform);wall.transform.position=Origin+Vector2.right*.8f;
            wall.AddComponent<BoxCollider2D>().size=new Vector2(.15f,3);Physics2D.SyncTransforms();
            yield return new WaitForSeconds(.5f);Assert.That(_attack.CurrentMotion,Does.StartWith("idle_"));
            var phase=Phase(_attack);yield return new WaitForSeconds(.15f);Assert.That(Phase(_attack),Is.EqualTo(phase).Within(.0001f));
            var sprite=_owner.GetComponent<SpriteRenderer>().sprite;Time.timeScale=0;yield return new WaitForSecondsRealtime(.1f);
            Assert.That(_owner.GetComponent<SpriteRenderer>().sprite,Is.SameAs(sprite));Time.timeScale=1;
        }

        [UnityTest] public IEnumerator RenderFramesBetweenPhysicsStepsKeepTheGaitPose()
        {
            Place(Vector2.right*5);Set(_attack,"_readyAt",Time.time+100);
            var previous=Time.fixedDeltaTime;
            try
            {
                Time.fixedDeltaTime=.08f;
                yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();yield return new WaitForEndOfFrame();
                Assert.That(_attack.CurrentMotion,Is.EqualTo("walk_e"));
                for(int i=0;i<3;i++) { yield return null;Assert.That(_attack.CurrentMotion,Is.EqualTo("walk_e"),"Extra render frames must not insert idle poses."); }
            }
            finally { Time.fixedDeltaTime=previous; }
        }
    }
}
#endif
