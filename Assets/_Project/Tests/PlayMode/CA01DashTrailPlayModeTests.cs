#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Whisper.Combat;
using Whisper.Core;
using Whisper.Player;
using Whisper.Presentation;
using Object = UnityEngine.Object;

namespace Whisper.Tests.PlayMode
{
    public sealed class CA01DashTrailPlayModeTests
    {
        private GameObject _player, _wall;
        private PlayerController _controller;
        private SpriteRenderer _hero;
        private CA01DashTrail _trail;
        private CombatProfile _profile;
        private InputActionAsset _actions;
        private SortingGroup _group;
        private bool _reduced, _hadPreference;
        private int _preference;
        private const string MotionKey = "Whisper.ReducedCombatMotion";

        private static void Set(object owner, string name, object value) =>
            owner.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(owner, value);

        [UnitySetUp] public IEnumerator Setup()
        {
            _reduced = CombatEffects.ReducedMotion;
            _hadPreference = PlayerPrefs.HasKey(MotionKey); _preference = PlayerPrefs.GetInt(MotionKey);
            _actions = ScriptableObject.CreateInstance<InputActionAsset>();
            var gameplay = _actions.AddActionMap("Gameplay");
            gameplay.AddAction("Move", InputActionType.Value);
            gameplay.AddAction("Attack", InputActionType.Button);
            _actions.AddActionMap("UI");
            _profile = ScriptableObject.CreateInstance<CombatProfile>();
            _player = new GameObject("Dash echo integration test"); _player.SetActive(false);
            _player.transform.position = new Vector3(100, 100, 0);
            _group = _player.AddComponent<SortingGroup>(); _group.sortingOrder = 500;
            var body = _player.AddComponent<Rigidbody2D>(); body.gravityScale = 0;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            _player.AddComponent<CircleCollider2D>().radius = .25f;
            var health = _player.AddComponent<Health>();
            Set(_player.AddComponent<PrototypeInput>(), "actions", _actions);
            _controller = _player.AddComponent<PlayerController>();
            Set(_player.AddComponent<PlayerAttack>(), "profile", _profile);
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Sprites/chr_hushed_ca01/ca01_character.prefab");
            _hero = Object.Instantiate(prefab, _player.transform, false).GetComponent<SpriteRenderer>();
            _player.AddComponent<CombatEffects>();
            _player.SetActive(true); health.Initialize(30);
            _trail = _hero.GetComponent<CA01DashTrail>();
            CombatEffects.SetReducedMotion(false);
            yield return null;
            Assert.That(_trail, Is.Not.Null);
            Assert.That(Resources.Load<Shader>("Presentation/DashEcho").isSupported, Is.True);
        }

        [UnityTearDown] public IEnumerator Teardown()
        {
            CombatEffects.SetReducedMotion(_reduced);
            if (_hadPreference) PlayerPrefs.SetInt(MotionKey, _preference); else PlayerPrefs.DeleteKey(MotionKey);
            if (_player != null) Object.Destroy(_player);
            if (_wall != null) Object.Destroy(_wall);
            Object.Destroy(_profile); Object.Destroy(_actions);
            yield return null;
        }

        [UnityTest] public IEnumerator EightDirectionsCaptureTheAuthoredPoseAndLeaveItInWorldSpace()
        {
            foreach (var direction in new[] { Vector2.right, new Vector2(1,1), Vector2.up, new Vector2(-1,1),
                Vector2.left, new Vector2(-1,-1), Vector2.down, new Vector2(1,-1) })
            {
                _trail.Clear(); _controller.ResetForRun();
                _player.GetComponent<Rigidbody2D>().position = new Vector2(100,100);
                yield return null;
                Assert.That(_controller.TryDash(direction), Is.True);
                float deadline = Time.time + .2f;
                do { yield return new WaitForEndOfFrame(); }
                while (_trail.LiveCount == 0 && Time.time < deadline);
                Assert.That(_trail.LiveCount, Is.InRange(1,8));
                var pool = GameObject.Find("CA01 dash echo pool");
                SpriteRenderer newest = null;
                foreach (var candidate in pool.GetComponentsInChildren<SpriteRenderer>())
                    if (candidate.enabled && (newest == null || candidate.color.a > newest.color.a)) newest = candidate;
                Assert.That(newest, Is.Not.Null);
                Assert.That(newest.sprite, Is.SameAs(_hero.sprite), "Capture the exact authored dash frame on the emission frame.");
                Assert.That(newest.flipX, Is.EqualTo(_hero.flipX));
                Assert.That(newest.sortingLayerID, Is.EqualTo(_hero.sortingLayerID));
                Vector3 held = newest.transform.position;
                _group.sortingOrder = 200;
                yield return null;
                yield return new WaitForEndOfFrame();
                Assert.That(newest.transform.position, Is.EqualTo(held), "Echoes must stay behind in world space.");
                foreach (var candidate in pool.GetComponentsInChildren<SpriteRenderer>())
                    if (candidate.enabled) Assert.That(candidate.sortingOrder, Is.LessThan(_group.sortingOrder), "Y-sort changes must never put echoes over the current body.");
                yield return new WaitForSeconds(.4f);
                Assert.That(_trail.LiveCount, Is.Zero);
                _group.sortingOrder = 500;
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator ReducedMotionDisableAndBlockedDashLeaveNoGhostStack()
        {
            Assert.That(_controller.TryDash(Vector2.right), Is.True);
            yield return new WaitForSeconds(.1f);
            Assert.That(_trail.LiveCount, Is.GreaterThan(0));
            CombatEffects.SetReducedMotion(true);
            yield return new WaitForEndOfFrame();
            Assert.That(_trail.LiveCount, Is.Zero);
            CombatEffects.SetReducedMotion(false);
            _controller.ResetForRun();
            Assert.That(_controller.TryDash(Vector2.left), Is.True);
            yield return new WaitForSeconds(.08f);
            _trail.enabled = false;
            Assert.That(_trail.LiveCount, Is.Zero);
            _controller.ResetForRun(); _trail.enabled = true;
            var position = _player.GetComponent<Rigidbody2D>().position;
            _wall = new GameObject("Dash blocking wall");
            _wall.transform.position = position + Vector2.right * .77f;
            _wall.AddComponent<BoxCollider2D>().size = new Vector2(1, 20);
            Physics2D.SyncTransforms();
            Assert.That(_controller.TryDash(Vector2.right), Is.True);
            yield return new WaitForSeconds(.12f);
            Assert.That(_trail.LiveCount, Is.Zero, "Blocked movement must not emit stationary ghosts.");
            Assert.That(Vector2.Distance(position, _player.transform.position), Is.LessThan(.05f));
            LogAssert.NoUnexpectedReceived();
        }
    }
}
#endif
