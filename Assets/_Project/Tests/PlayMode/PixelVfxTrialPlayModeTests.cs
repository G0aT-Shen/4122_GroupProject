using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Whisper.Blessings;
using Whisper.Combat;
using Whisper.Core;
using Whisper.Player;
using Whisper.Presentation;
using Object = UnityEngine.Object;

namespace Whisper.Tests.PlayMode
{
    public sealed class PixelVfxTrialPlayModeTests
    {
        private const string MotionKey = "Whisper.ReducedCombatMotion";
        private const string RetiredPixelPreference = "Whisper.PixelVfxTrial";
        private readonly List<GameObject> _objects = new();
        private static readonly Vector2 Origin = new(100.113f, 100.207f);
        private GameObject _player, _pool;
        private PlayerAttack _attack;
        private CombatEffects _effects;
        private CombatProfile _profile;
        private InputActionAsset _actions;
        private Keyboard _keyboard;
        private bool _previousReduced, _hadPixelPreference, _hadMotionPreference;
        private int _pixelPreference, _motionPreference;
        private InputSettings.BackgroundBehavior _previousBackground;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _previousEditorInput;
#endif

        private static void Set(object owner, string field, object value) =>
            owner.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(owner, value);

        [UnitySetUp]
        public IEnumerator Setup()
        {
            _previousReduced = CombatEffects.ReducedMotion;
            _hadPixelPreference = PlayerPrefs.HasKey(RetiredPixelPreference);
            _pixelPreference = PlayerPrefs.GetInt(RetiredPixelPreference, 1);
            PlayerPrefs.SetInt(RetiredPixelPreference, 0);
            _hadMotionPreference = PlayerPrefs.HasKey(MotionKey);
            _motionPreference = PlayerPrefs.GetInt(MotionKey, 0);
            _previousBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            _previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            _actions = ScriptableObject.CreateInstance<InputActionAsset>();
            var gameplay = _actions.AddActionMap("Gameplay");
            var move = gameplay.AddAction("Move", InputActionType.Value);
            move.expectedControlType = "Vector2";
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            gameplay.AddAction("Attack", InputActionType.Button, "<Keyboard>/j");
            gameplay.AddAction("Dash", InputActionType.Button, "<Keyboard>/space");
            gameplay.AddAction("Skill", InputActionType.Button, "<Keyboard>/q");
            _actions.AddActionMap("UI").AddAction("Restart", InputActionType.Button, "<Keyboard>/r");
            _profile = ScriptableObject.CreateInstance<CombatProfile>();
            _player = new GameObject("Pixel VFX Test Player");
            _objects.Add(_player);
            _player.SetActive(false);
            _player.transform.position = Origin;
            var body = _player.AddComponent<Rigidbody2D>();
            body.gravityScale = 0;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            _player.AddComponent<CircleCollider2D>().radius = .25f;
            var health = _player.AddComponent<Health>();
            var input = _player.AddComponent<PrototypeInput>();
            Set(input, "actions", _actions);
            _player.AddComponent<PlayerController>();
            _attack = _player.AddComponent<PlayerAttack>();
            Set(_attack, "profile", _profile);
            Set(_attack, "enemyLayers", (LayerMask)(1 << LayerMask.NameToLayer("Enemy")));
            _effects = _player.AddComponent<CombatEffects>();
            _player.SetActive(true);
            health.Initialize(30);
            CombatEffects.SetReducedMotion(true);
            _pool = (GameObject)typeof(CombatEffects).GetField("_root", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_effects);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Teardown()
        {
            if (_keyboard != null) { InputSystem.RemoveDevice(_keyboard); _keyboard = null; }
            CombatEffects.SetReducedMotion(_previousReduced);
            RestorePreference(RetiredPixelPreference, _hadPixelPreference, _pixelPreference);
            RestorePreference(MotionKey, _hadMotionPreference, _motionPreference);
            PlayerPrefs.Save();
            foreach (var item in _objects) if (item != null) Object.Destroy(item);
            _objects.Clear();
            if (_profile != null) Object.Destroy(_profile);
            if (_actions != null) Object.Destroy(_actions);
            yield return null;
            InputSystem.settings.backgroundBehavior = _previousBackground;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = _previousEditorInput;
#endif
        }

        private static void RestorePreference(string key, bool existed, int value)
        {
            if (existed) PlayerPrefs.SetInt(key, value);
            else PlayerPrefs.DeleteKey(key);
        }

        private Health Target()
        {
            var target = new GameObject("Pixel VFX Test Target");
            _objects.Add(target);
            target.layer = LayerMask.NameToLayer("Enemy");
            target.transform.position = Origin + Vector2.right * 1.2f;
            target.AddComponent<CircleCollider2D>().radius = .2f;
            var health = target.AddComponent<Health>();
            health.Initialize(100);
            Physics2D.SyncTransforms();
            return health;
        }

        private SpriteRenderer FindLive(Sprite[] frames)
        {
            if (frames == null || _pool == null) return null;
            foreach (var renderer in _pool.GetComponentsInChildren<SpriteRenderer>())
                if (renderer.enabled && Array.IndexOf(frames, renderer.sprite) >= 0) return renderer;
            return null;
        }

        private static void AssertNativePixelEffect(SpriteRenderer renderer)
        {
            Assert.That(renderer, Is.Not.Null);
            Assert.That(renderer.enabled, Is.True);
            Assert.That(renderer.sprite.pixelsPerUnit, Is.EqualTo(48));
            Assert.That(renderer.sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(renderer.transform.localScale, Is.EqualTo(Vector3.one));
            Assert.That(Quaternion.Angle(renderer.transform.rotation, Quaternion.identity), Is.LessThan(.001f));
            Assert.That(renderer.color, Is.EqualTo(Color.white), "Pixel effects must not acquire a smooth alpha fade or tint");
            var position = renderer.transform.position;
            Assert.That(Mathf.Abs(position.x * 48 - Mathf.Round(position.x * 48)), Is.LessThan(.002f));
            Assert.That(Mathf.Abs(position.y * 48 - Mathf.Round(position.y * 48)), Is.LessThan(.002f));
        }

        private static IEnumerator Until(Func<bool> predicate, float timeout = 2)
        {
            float limit = Time.realtimeSinceStartup + timeout;
            while (!predicate() && Time.realtimeSinceStartup < limit) yield return null;
            Assert.That(predicate(), Is.True, "Timed out waiting for a real effect or combat transition");
        }

        [UnityTest]
        public IEnumerator ConfirmedHitUsesCurrentPixelsDespiteRetiredPreferenceAndF10()
        {
            Assert.That(PixelVfxLibrary.Ready, Is.True, "Import the current pixel VFX sheets before running this test");
            var slashFrames = PixelVfxLibrary.Directional("slash_1", Vector2.right);
            var impactFrames = PixelVfxLibrary.Load("impact");
            var target = Target();
            Assert.That(_attack.TryAttack(Time.time), Is.True);
            yield return Until(() => target.Current < 100 && FindLive(slashFrames) != null && FindLive(impactFrames) != null);
            Assert.That(target.Current, Is.EqualTo(98), "Presentation must preserve damage resolution");
            var slash = FindLive(slashFrames);
            var impact = FindLive(impactFrames);
            AssertNativePixelEffect(slash);
            AssertNativePixelEffect(impact);
            yield return new WaitForSeconds(.14f);
            AssertNativePixelEffect(slash);
            AssertNativePixelEffect(impact);

            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.F10));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            yield return Until(() => !_attack.IsAttacking);
            _attack.CancelAttack();
            Assert.That(_attack.TryAttack(Time.time), Is.True);
            yield return Until(() => FindLive(slashFrames) != null);
            AssertNativePixelEffect(FindLive(slashFrames));
            Assert.That(_effects.PlayLibraryEffect("sun", Origin + Vector2.up, .4f), Is.True);
            AssertNativePixelEffect(FindLive(PixelVfxLibrary.Load("sun")));
        }

        [UnityTest]
        public IEnumerator LifestealTrailFollowsMovingDestinationOnThePixelGrid()
        {
            Assert.That(PixelVfxLibrary.Ready, Is.True);
            var destination = new GameObject("Moving lifesteal destination");
            _objects.Add(destination);
            destination.transform.position = Origin + new Vector2(1.31f, .263f);
            var from = Origin + new Vector2(-1.217f, -.137f);
            var to = (Vector2)destination.transform.position + Vector2.up * .85f;
            Assert.That(_effects.PlayLibraryEffectTrail("lifesteal", from, to, .6f, destination.transform), Is.True);
            var trail = FindLive(PixelVfxLibrary.Load("lifesteal"));
            AssertNativePixelEffect(trail);
            var start = trail.transform.position;
            float limit = Time.time + .25f;
            while (Time.time < limit)
            {
                destination.transform.position += new Vector3(.017f, .031f, 0);
                yield return null;
                AssertNativePixelEffect(trail);
            }
            Assert.That((trail.transform.position - start).sqrMagnitude, Is.GreaterThan(.1f), "A trail must advance while following its moving target");
        }

        [UnityTest]
        public IEnumerator BlessingBurnUsesCurrentPixelsOnScaledTargetsAndPreservesDamage()
        {
            var target = Target();
            target.transform.localScale = new Vector3(2, 2, 1);
            var burn = target.gameObject.AddComponent<BlessingBurn>();
            burn.Ignite(_player.GetComponent<Health>(), "sun_brand");
            yield return null;
            var flame = target.transform.Find("Blessing burn (3 seconds)").GetComponent<SpriteRenderer>();
            Assert.That(Array.IndexOf(PixelVfxLibrary.Load("burn"), flame.sprite), Is.GreaterThanOrEqualTo(0));
            Assert.That(flame.transform.lossyScale, Is.EqualTo(Vector3.one));
            Assert.That(flame.color, Is.EqualTo(Color.white));
            Assert.That(flame.sprite.pixelsPerUnit, Is.EqualTo(48));
            var position = flame.transform.position;
            Assert.That(Mathf.Abs(position.x * 48 - Mathf.Round(position.x * 48)), Is.LessThan(.002f));
            Assert.That(Mathf.Abs(position.y * 48 - Mathf.Round(position.y * 48)), Is.LessThan(.002f));
            yield return Until(() => target.Current < 100);
            Assert.That(target.Current, Is.EqualTo(97), "Migrating the burn sprite must preserve its damage tick");
        }
    }
}
