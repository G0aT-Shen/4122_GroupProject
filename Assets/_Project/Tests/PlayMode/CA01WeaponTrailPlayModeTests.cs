#if UNITY_EDITOR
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
using Whisper.Presentation;
using Object = UnityEngine.Object;

namespace Whisper.Tests.PlayMode
{
    public sealed class CA01WeaponTrailPlayModeTests
    {
        [Serializable] private sealed class Manifest { public Clip[] clips; }
        [Serializable]
        private sealed class Clip
        {
            public string family, sourceClip, sourceResource, resource;
            public int count;
            public bool[] visible;
        }
        private sealed class SourceFrame { public Clip clip; public int index; public Sprite trail; }

        private const string MotionKey = "Whisper.ReducedCombatMotion";
        private readonly Dictionary<Sprite, SourceFrame> _sources = new();
        private readonly Dictionary<string, (bool existed, int value)> _preferences = new();
        private GameObject _player;
        private PlayerAttack _attack;
        private PlayerController _controller;
        private Health _health;
        private CombatEffects _effects;
        private CA01VideoMotionTrial _video;
        private CA01WeaponTrail _trail;
        private SpriteRenderer _hero;
        private CombatProfile _profile;
        private InputActionAsset _actions;
        private Keyboard _keyboard;
        private bool _previousReduced;
        private InputSettings.BackgroundBehavior _previousBackground;
        private InputSettings.EditorInputBehaviorInPlayMode _previousEditorInput;

        private static void Set(object owner, string field, object value) =>
            owner.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(owner, value);

        [UnitySetUp]
        public IEnumerator Setup()
        {
            _preferences.Clear();
            foreach (var key in new[] { MotionKey })
                _preferences.Add(key, (PlayerPrefs.HasKey(key), PlayerPrefs.GetInt(key)));
            _previousReduced = CombatEffects.ReducedMotion;
            _previousBackground = InputSystem.settings.backgroundBehavior;
            _previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _keyboard = InputSystem.AddDevice<Keyboard>();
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
            _player = new GameObject("CA01 weapon registration test player");
            _player.SetActive(false);
            _player.transform.position = new Vector3(100, 100, 0);
            var body = _player.AddComponent<Rigidbody2D>();
            body.gravityScale = 0;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            _player.AddComponent<CircleCollider2D>().radius = .25f;
            _health = _player.AddComponent<Health>();
            var input = _player.AddComponent<PrototypeInput>();
            Set(input, "actions", _actions);
            _controller = _player.AddComponent<PlayerController>();
            _attack = _player.AddComponent<PlayerAttack>();
            Set(_attack, "profile", _profile);
            Set(_attack, "enemyLayers", (LayerMask)(1 << LayerMask.NameToLayer("Enemy")));
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Sprites/chr_hushed_ca01/ca01_character.prefab");
            Assert.That(prefab, Is.Not.Null);
            var rig = Object.Instantiate(prefab, _player.transform, false);
            _hero = rig.GetComponent<SpriteRenderer>();
            _effects = _player.AddComponent<CombatEffects>();
            if (Object.FindFirstObjectByType<AudioListener>() == null) _player.AddComponent<AudioListener>();
            _player.SetActive(true);
            _health.Initialize(30);
            _video = rig.GetComponent<CA01VideoMotionTrial>();
            _trail = rig.GetComponent<CA01WeaponTrail>();
            Assert.That(_video, Is.Not.Null);
            Assert.That(_trail, Is.Not.Null, "CombatEffects must install the trail on the real hero visual");
            Assert.That(_video.Available, Is.True);
            Assert.That(_trail.Available, Is.True, "Import the weapon frame trace sheets before this test");
            CombatEffects.SetReducedMotion(false);
            LoadSourceFrames();
            yield return null;
            yield return new WaitForEndOfFrame();
        }

        [UnityTearDown]
        public IEnumerator Teardown()
        {
            if (_keyboard != null) { InputSystem.RemoveDevice(_keyboard); _keyboard = null; }
            CombatEffects.SetReducedMotion(_previousReduced);
            foreach (var preference in _preferences)
            {
                if (preference.Value.existed) PlayerPrefs.SetInt(preference.Key, preference.Value.value);
                else PlayerPrefs.DeleteKey(preference.Key);
            }
            PlayerPrefs.Save();
            if (_player != null) Object.Destroy(_player);
            if (_profile != null) Object.Destroy(_profile);
            if (_actions != null) Object.Destroy(_actions);
            _sources.Clear();
            yield return null;
            InputSystem.settings.backgroundBehavior = _previousBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = _previousEditorInput;
        }

        [UnityTest]
        public IEnumerator CandidateInteractionsAndDeathsUseAllEightAuthoredDirectionsAndHoldTheFinalPose()
        {
            var directions = new[] { Vector2.right, new Vector2(1, 1), Vector2.up, new Vector2(-1, 1),
                Vector2.left, new Vector2(-1, -1), Vector2.down, new Vector2(1, -1) };
            foreach (var facing in directions)
            {
                Assert.That(ActionPack04Library.TryGet("interact", facing, out _), Is.True);
                Assert.That(ActionPack04Library.TryGet("death", facing, out var death), Is.True);
                yield return null;
                _health.Initialize(30);
                _video.ResetPreview();
                _controller.Face(facing);
                var direction = ActionPack04Library.Direction(facing.x, facing.y);
                _video.PlayInteract();
                yield return new WaitForEndOfFrame();
                Assert.That(_video.CurrentClip, Is.EqualTo("pack04/interact_" + direction));
                Assert.That(_hero.flipX || _hero.flipY, Is.False);
                var heldFrame = _video.CurrentFrame;
                try
                {
                    Time.timeScale = 0;
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    Assert.That(_video.CurrentFrame, Is.EqualTo(heldFrame), "Presentation pause must hold the new frame.");
                }
                finally { Time.timeScale = 1; }
                yield return new WaitForSeconds(.45f);
                Assert.That(_video.CurrentClip, Does.Not.StartWith("pack04/interact_"));
                Assert.That(_health.TryApplyDamage(100), Is.True);
                yield return new WaitForEndOfFrame();
                Assert.That(_video.CurrentClip, Is.EqualTo("pack04/death_" + direction));
                Assert.That(_hero.flipX || _hero.flipY, Is.False);
                yield return new WaitForSeconds(death.Duration + .05f);
                yield return new WaitForEndOfFrame();
                Assert.That(_video.CurrentFrame, Is.EqualTo(death.Spec.endFrame));
                var finalPose = _hero.sprite;
                yield return null;
                Assert.That(_hero.sprite, Is.SameAs(finalPose));
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator CandidateRendKeepsItsForwardFootprintWithoutTheChargeExplosion()
        {
            var runtime = _player.AddComponent<Whisper.Prosthetics.ProstheticCombatRuntime>();
            runtime.Bind(2, 0, 0);
            Assert.That(ActionPack04Library.TryGet("rend", Vector2.left, out var clip), Is.True);
            yield return null;
            _controller.Face(Vector2.left);
            _attack.ActiveWindowOpened += () => _attack.PauseForImpact(.4f);
            Assert.That(_attack.TryProstheticSkill(), Is.True);
            yield return Until(() => _controller.IsImpactPaused);
            yield return new WaitForEndOfFrame();
            Assert.That(_video.CurrentClip, Is.EqualTo("pack04/rend_w"));
            Assert.That(_video.CurrentFrame, Is.EqualTo(clip.Spec.contactFrame));
            Assert.That(_hero.flipX || _hero.flipY, Is.False);
            var footprint = _player.GetComponent<ProstheticStrikeEffects>();
            Assert.That(footprint.Visible, Is.True);
            Assert.That(footprint.IsWhirl, Is.False);
            Assert.That(LivePoolEffects("skill"), Is.Empty, "C must keep its forward fan instead of Q's circular explosion.");
            Assert.That(_trail.TrailRenderer.enabled, Is.False, "The old weapon overlay is not registered to these new pixels.");
            _attack.CancelAttack();
            Assert.That(footprint.Visible, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator CandidateWhirlKeepsItsCircularFootprintAndOneGroundDustImpact()
        {
            var runtime = _player.AddComponent<Whisper.Prosthetics.ProstheticCombatRuntime>();
            runtime.Bind(3, 0, 0);
            Assert.That(ActionPack04Library.TryGet("whirl", Vector2.up, out var clip), Is.True);
            yield return null;
            _controller.Face(Vector2.up);
            _attack.ActiveWindowOpened += () => { if (_attack.IsWhirlFinisher) _attack.PauseForImpact(.4f); };
            Assert.That(_attack.TryAttack(Time.time), Is.True);
            Assert.That(_attack.TryAttack(Time.time), Is.True);
            yield return Until(() => _attack.ComboIndex == 1);
            Assert.That(_attack.TryAttack(Time.time), Is.True);
            yield return Until(() => _attack.ComboIndex == 2 && _controller.IsImpactPaused);
            yield return new WaitForEndOfFrame();
            Assert.That(_video.CurrentClip, Is.EqualTo("pack04/whirl_n"));
            Assert.That(_video.CurrentFrame, Is.EqualTo(clip.Spec.contactFrame));
            var footprint = _player.GetComponent<ProstheticStrikeEffects>();
            Assert.That(footprint.Visible && footprint.IsWhirl, Is.True);
            Assert.That(LivePoolEffects("dust").Count, Is.EqualTo(1), "A new body sprite must not discard the ground-impact effect.");
            Assert.That(_trail.TrailRenderer.enabled, Is.False);
            _attack.CancelAttack();
            Assert.That(footprint.Visible, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        private void LoadSourceFrames()
        {
            _sources.Clear();
            var text = Resources.Load<TextAsset>("CA01WeaponTrails/manifest");
            Assert.That(text, Is.Not.Null);
            foreach (var clip in JsonUtility.FromJson<Manifest>(text.text).clips)
            {
                Assert.That(clip.family, Is.EqualTo("video"));
                Assert.That(clip.sourceResource, Does.StartWith("CA01VideoTrial/"));
                var sources = Resources.LoadAll<Sprite>(clip.sourceResource);
                var trails = Resources.LoadAll<Sprite>(clip.resource);
                Array.Sort(sources, (a, b) => string.CompareOrdinal(a.name, b.name));
                Array.Sort(trails, (a, b) => string.CompareOrdinal(a.name, b.name));
                Assert.That(sources.Length, Is.EqualTo(clip.count), clip.sourceResource);
                Assert.That(trails.Length, Is.EqualTo(clip.count), clip.resource);
                for (int i = 0; i < clip.count; i++)
                    _sources.Add(sources[i], new SourceFrame { clip = clip, index = i, trail = trails[i] });
            }
        }

        private void AssertRegisteredToActualHero()
        {
            Assert.That(_sources.TryGetValue(_hero.sprite, out var expected), Is.True, "The actually rendered hero sprite must identify the trail source");
            Assert.That(_trail.SourceFamily, Is.EqualTo(expected.clip.family));
            Assert.That(_trail.SourceClip, Is.EqualTo(expected.clip.sourceClip));
            Assert.That(_trail.SourceFrame, Is.EqualTo(expected.index), "The trail must use this rendered character frame, without a second animation clock");
            var renderer = _trail.TrailRenderer;
            Assert.That(renderer.enabled, Is.EqualTo(expected.clip.visible[expected.index]));
            if (!renderer.enabled) return;
            Assert.That(renderer.sprite, Is.SameAs(expected.trail));
            Assert.That(renderer.transform.parent, Is.SameAs(_hero.transform));
            Assert.That(renderer.transform.localPosition, Is.EqualTo(Vector3.zero));
            Assert.That(renderer.transform.position, Is.EqualTo(_hero.transform.position));
            Assert.That(renderer.transform.localScale, Is.EqualTo(Vector3.one));
            Assert.That(Quaternion.Angle(renderer.transform.localRotation, Quaternion.identity), Is.LessThan(.001f));
            Assert.That(renderer.flipX, Is.EqualTo(_hero.flipX));
            Assert.That(renderer.sprite.pixelsPerUnit, Is.EqualTo(_hero.sprite.pixelsPerUnit));
            Assert.That(renderer.sprite.pivot, Is.EqualTo(_hero.sprite.pivot));
        }

        private static IEnumerator Until(Func<bool> condition, float timeout = 3)
        {
            float limit = Time.realtimeSinceStartup + timeout;
            while (!condition() && Time.realtimeSinceStartup < limit) yield return null;
            Assert.That(condition(), Is.True, "Timed out waiting for a combat/trail transition");
        }

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
            yield return null;
            yield return new WaitForEndOfFrame();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            yield return new WaitForEndOfFrame();
        }

        private List<SpriteRenderer> LivePoolEffects(string resource)
        {
            var frames = PixelVfxLibrary.Load(resource);
            Assert.That(frames, Is.Not.Null, resource);
            var pool = (GameObject)typeof(CombatEffects).GetField("_root", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_effects);
            var matches = new List<SpriteRenderer>();
            foreach (var renderer in pool.GetComponentsInChildren<SpriteRenderer>())
                if (renderer.enabled && Array.IndexOf(frames, renderer.sprite) >= 0) matches.Add(renderer);
            return matches;
        }

        private static void AssertImpactRegisteredAtTip(SpriteRenderer renderer, Vector3 tip, float spriteAnchorOffset)
        {
            // Ground art has an authored anchor below its center; one half-pixel is the maximum snapping error.
            var expected = tip + Vector3.up * spriteAnchorOffset;
            var actual = renderer.transform.position;
            Assert.That(Mathf.Abs(actual.x - expected.x), Is.LessThanOrEqualTo(1f / 96 + .001f));
            Assert.That(Mathf.Abs(actual.y - expected.y), Is.LessThanOrEqualTo(1f / 96 + .001f));
            Assert.That(Mathf.Abs(actual.x * 48 - Mathf.Round(actual.x * 48)), Is.LessThan(.002f));
            Assert.That(Mathf.Abs(actual.y * 48 - Mathf.Round(actual.y * 48)), Is.LessThan(.002f));
            Assert.That(renderer.transform.localScale, Is.EqualTo(Vector3.one));
        }

        [UnityTest]
        public IEnumerator SkillContactTracksTheActualMirroredHeroFrameAndHoldsDuringImpactStop()
        {
            _controller.Face(Vector2.left);
            _attack.ActiveWindowOpened += () => _attack.PauseForImpact(.3f);
            Assert.That(_attack.TrySkill(), Is.True);
            yield return Until(() => _attack.Phase == "STRIKE");
            yield return new WaitForEndOfFrame();
            Assert.That(_trail.SourceFamily, Is.EqualTo("video"));
            Assert.That(_trail.SourceClip, Is.EqualTo("charge_release_s"));
            Assert.That(_trail.SourceFrame, Is.EqualTo(6));
            Assert.That(_hero.flipX, Is.True);
            Assert.That(_trail.TrailRenderer.enabled, Is.True);
            AssertRegisteredToActualHero();
            var heroContact = _hero.sprite;
            var trailContact = _trail.TrailRenderer.sprite;
            yield return new WaitForSeconds(.08f);
            yield return new WaitForEndOfFrame();
            Assert.That(_controller.IsImpactPaused, Is.True);
            Assert.That(_hero.sprite, Is.SameAs(heroContact));
            Assert.That(_trail.TrailRenderer.sprite, Is.SameAs(trailContact));
            AssertRegisteredToActualHero();
            yield return Until(() => !_attack.IsAttacking);
            yield return new WaitForEndOfFrame();
            Assert.That(_trail.TrailRenderer.enabled, Is.False);
        }

        [UnityTest]
        public IEnumerator RetiredComparisonKeysKeepCurrentContactFrameAndCancelClearsIt()
        {
            _attack.ActiveWindowOpened += () => _attack.PauseForImpact(1.2f);
            Assert.That(_attack.TrySkill(), Is.True);
            yield return Until(() => _attack.Phase == "STRIKE");
            yield return new WaitForEndOfFrame();
            AssertRegisteredToActualHero();
            var contact = _trail.TrailRenderer.sprite;
            foreach (var key in new[] { Key.F9, Key.F10 })
            {
                yield return Press(key);
                Assert.That(_trail.SourceFamily, Is.EqualTo("video"));
                Assert.That(_trail.SourceClip, Is.EqualTo("charge_release_s"));
                Assert.That(_trail.SourceFrame, Is.EqualTo(6));
                Assert.That(_trail.TrailRenderer.sprite, Is.SameAs(contact));
                Assert.That(_trail.TrailRenderer.enabled, Is.True);
                AssertRegisteredToActualHero();
            }
            _attack.CancelAttack();
            yield return new WaitForEndOfFrame();
            Assert.That(_trail.TrailRenderer.enabled, Is.False, "Cancel must remove the last held contact trace");
        }

        [UnityTest]
        public IEnumerator ComboChangesSourceClipAndEarlyDashCancelLeavesNoWeaponTrace()
        {
            _profile.combo[0].windup = .16f;
            _profile.combo[1].windup = .22f;
            _profile.combo[1].dashCancelAfter = 0;
            Assert.That(_attack.TryAttack(Time.time), Is.True);
            Assert.That(_attack.TryAttack(Time.time), Is.True);
            yield return Until(() => _trail.SourceClip == "attack_s" && _trail.TrailRenderer.enabled);
            yield return new WaitForEndOfFrame();
            AssertRegisteredToActualHero();
            yield return Until(() => _attack.ComboIndex == 1 && _trail.SourceClip == "attack2_s" && _trail.TrailRenderer.enabled);
            yield return new WaitForEndOfFrame();
            AssertRegisteredToActualHero();
            Assert.That(_controller.TryDash(Vector2.up), Is.True);
            yield return new WaitForEndOfFrame();
            Assert.That(_attack.IsAttacking, Is.False);
            Assert.That(_trail.TrailRenderer.enabled, Is.False, "Dash cancel must not leave a free-running slash behind");
            yield return Until(() => !_controller.IsDashing);
            yield return new WaitForSeconds(.1f);
            Assert.That(_trail.TrailRenderer.enabled, Is.False);
            Assert.That(_attack.BeginSkillCharge(), Is.True);
            yield return new WaitForEndOfFrame();
            Assert.That(_trail.TrailRenderer.enabled, Is.False, "Charging is a pose, not a swinging weapon trace");
            Assert.That(_health.TryApplyDamage(100), Is.True);
            yield return new WaitForEndOfFrame();
            Assert.That(_health.IsDead, Is.True);
            Assert.That(_trail.TrailRenderer.enabled, Is.False);
        }

        [UnityTest]
        public IEnumerator RealSkillGroundImpactUsesTheRenderedWeaponTipOnceAndPendingCallbacksCannotLeak()
        {
            // Subscribe effects after the Animator and motion callbacks. The renderer can still
            // contain the Animator's intermediate sprite until the motion's LateUpdate runs.
            _effects.enabled = false;
            _effects.enabled = true;
            _controller.Face(Vector2.left);
            _attack.ActiveWindowOpened += () => _attack.PauseForImpact(.3f);
            Assert.That(_attack.TrySkill(), Is.True);
            Assert.That(LivePoolEffects("skill"), Is.Empty, "The ring must wait for weapon contact");
            yield return Until(() => _attack.Phase == "STRIKE");
            yield return new WaitForEndOfFrame();
            AssertRegisteredToActualHero();
            Assert.That(_trail.SourceFrame, Is.EqualTo(6));
            Assert.That(_hero.flipX, Is.True);
            var rings = LivePoolEffects("skill");
            var dust = LivePoolEffects("dust");
            Assert.That(rings.Count, Is.EqualTo(1), "The real attack event must emit one tracked ring");
            Assert.That(dust.Count, Is.EqualTo(1));
            var contactTip = _trail.TipWorldPosition;
            AssertImpactRegisteredAtTip(rings[0], contactTip, 13f / 48);
            AssertImpactRegisteredAtTip(dust[0], contactTip, 12f / 48);
            var ringPosition = rings[0].transform.position;
            _trail.RefreshVisibleFrame();
            _trail.RefreshVisibleFrame();
            yield return new WaitForSeconds(.06f);
            yield return new WaitForEndOfFrame();
            Assert.That(_controller.IsImpactPaused, Is.True);
            Assert.That(LivePoolEffects("skill").Count, Is.EqualTo(1), "Refreshing the held contact frame must not replay the queued impact");
            Assert.That(rings[0].transform.position, Is.EqualTo(ringPosition));

            int unexpectedCallbacks = 0;
            _trail.QueueGroundImpact(_ => unexpectedCallbacks++);
            _attack.CancelAttack();
            _trail.RefreshVisibleFrame();
            Assert.That(unexpectedCallbacks, Is.Zero, "Cancel must discard an unconsumed impact");
            Assert.That(_attack.TryAttack(Time.time), Is.True);
            _trail.RefreshVisibleFrame();
            Assert.That(unexpectedCallbacks, Is.Zero, "A later attack must not inherit a canceled impact");

            _trail.QueueGroundImpact(_ => unexpectedCallbacks++);
            _effects.enabled = false;
            _effects.enabled = true;
            _trail.RefreshVisibleFrame();
            Assert.That(unexpectedCallbacks, Is.Zero, "Disabling CombatEffects must cancel its queued callback");

            _trail.enabled = false;
            _trail.QueueGroundImpact(_ => unexpectedCallbacks++);
            _trail.RefreshVisibleFrame();
            Assert.That(_trail.TrailRenderer.enabled, Is.False, "Explicit refresh must respect a disabled trail component");
            Assert.That(_trail.SourceSprite, Is.Null);
            _trail.enabled = true;
            _trail.RefreshVisibleFrame();
            Assert.That(unexpectedCallbacks, Is.Zero, "A disabled trail must reject new callbacks rather than replay them on re-enable");
        }
    }
}
#endif
