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
            RestoreSyntheticLibrary();
            InputSystem.settings.backgroundBehavior = _previousBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = _previousEditorInput;
        }

        // In-memory test sheets exercise the ready-library branch. They are not character
        // artwork, Resources assets, generated animations or production acceptance evidence.
        private Dictionary<string, object> _savedEightStatics;
        private readonly List<Sprite> _syntheticSprites = new();
        private Texture2D _syntheticTexture;

        private static FieldInfo EightStatic(string name) => typeof(CA01EightDirectionLibrary)
            .GetField(name, BindingFlags.Static | BindingFlags.NonPublic);

        private void InstallSyntheticLibrary()
        {
            _savedEightStatics = new Dictionary<string, object>();
            foreach (var name in new[] { "_clips", "_tips", "_loadAttempted", "_notReadyReason" })
                _savedEightStatics.Add(name, EightStatic(name).GetValue(null));
            _syntheticTexture = new Texture2D(256 * 12, 160, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            _syntheticTexture.SetPixels32(new Color32[_syntheticTexture.width * _syntheticTexture.height]);
            for (int i = 0; i < 12; i++) _syntheticTexture.SetPixel(i * 256 + 128 + i, 80, Color.white);
            _syntheticTexture.Apply();
            var manifest = new CA01EightDirectionLibrary.Manifest
                { version = 1, frameWidth = 256, frameHeight = 160, pixelsPerUnit = 48,
                  clips = new CA01EightDirectionLibrary.ClipSpec[24] };
            var clips = new Dictionary<string, CA01EightDirectionLibrary.Clip>();
            var tips = new Dictionary<Sprite, Vector2>();
            var constructor = typeof(CA01EightDirectionLibrary.Clip).GetConstructor(
                BindingFlags.Instance | BindingFlags.NonPublic, null,
                new[] { typeof(CA01EightDirectionLibrary.ClipSpec), typeof(Sprite[]) }, null);
            Assert.That(constructor, Is.Not.Null);
            int index = 0;
            foreach (string action in new[] { "attack", "attack2", "attack3" })
                foreach (string direction in new[] { "e", "ne", "n", "nw", "w", "sw", "s", "se" })
                {
                    string name = action + "_" + direction;
                    var spec = new CA01EightDirectionLibrary.ClipSpec
                    {
                        name = name, resource = CA01EightDirectionLibrary.ResourceRoot + name,
                        width = 256, height = 160, columns = 12, count = 12, fps = 24,
                        pivotX = .5f, pivotY = .175f, contactFrame = 5, followThroughFrame = 8,
                        tipX = new float[12], tipY = new float[12]
                    };
                    var frames = new Sprite[12];
                    for (int frame = 0; frame < 12; frame++)
                    {
                        frames[frame] = Sprite.Create(_syntheticTexture, new Rect(frame * 256, 0, 256, 160),
                            new Vector2(.5f, .175f), 48, 0, SpriteMeshType.FullRect);
                        frames[frame].name = name + "_" + frame.ToString("D3");
                        _syntheticSprites.Add(frames[frame]);
                        spec.tipX[frame] = 128 + frame; spec.tipY[frame] = 80;
                        tips.Add(frames[frame], new Vector2((frame + .5f) / 48, 51.5f / 48));
                    }
                    CA01EightDirectionLibrary.ValidateSprites(manifest, spec, frames);
                    manifest.clips[index++] = spec;
                    clips.Add(name, (CA01EightDirectionLibrary.Clip)constructor.Invoke(new object[] { spec, frames }));
                }
            CA01EightDirectionLibrary.ValidateManifest(manifest);
            EightStatic("_tips").SetValue(null, tips);
            EightStatic("_clips").SetValue(null, clips);
            EightStatic("_loadAttempted").SetValue(null, true);
            EightStatic("_notReadyReason").SetValue(null, null);
            Assert.That(_video.EightDirectionReady, Is.True);
        }

        private void RestoreSyntheticLibrary()
        {
            if (_savedEightStatics == null) return;
            foreach (var pair in _savedEightStatics) EightStatic(pair.Key).SetValue(null, pair.Value);
            _savedEightStatics = null;
            foreach (var sprite in _syntheticSprites) Object.Destroy(sprite);
            _syntheticSprites.Clear();
            if (_syntheticTexture != null) Object.Destroy(_syntheticTexture);
            _syntheticTexture = null;
        }

        [UnityTest]
        public IEnumerator AuthoredEightDirectionsSelectIndependentKeysAndNeverMirrorOrRetargetMidAttack()
        {
            InstallSyntheticLibrary();
            _profile.combo[0].windup = .6f;
            var directions = new[] { Vector2.right, new Vector2(1, 1), Vector2.up, new Vector2(-1, 1),
                Vector2.left, new Vector2(-1, -1), Vector2.down, new Vector2(1, -1) };
            var names = new[] { "e", "ne", "n", "nw", "w", "sw", "s", "se" };
            for (int i = 0; i < directions.Length; i++)
            {
                _controller.Face(directions[i]);
                _hero.flipX = _hero.flipY = true;
                Assert.That(_attack.TryAttack(Time.time), Is.True);
                yield return new WaitForEndOfFrame();
                string key = "attack_" + names[i];
                Assert.That(_video.CurrentClip, Is.EqualTo(key));
                Assert.That(CA01EightDirectionLibrary.TryGetClip(key, out var clip), Is.True);
                Assert.That(_hero.sprite, Is.SameAs(clip.sprites[_video.CurrentFrame]));
                Assert.That(_hero.flipX || _hero.flipY, Is.False);
                _controller.Face(-directions[i]);
                yield return new WaitForEndOfFrame();
                Assert.That(_video.CurrentClip, Is.EqualTo(key), "Facing changes cannot switch a locked authored attack.");
                _attack.CancelAttack();
                yield return new WaitForEndOfFrame();
            }
        }

        [UnityTest]
        public IEnumerator EightDirectionContactUsesItsOwnMarkerAndTipOnceAcrossImpactAndReenable()
        {
            InstallSyntheticLibrary();
            _controller.Face(new Vector2(-1, 1));
            _attack.ActiveWindowOpened += () => _attack.PauseForImpact(.4f);
            Assert.That(_attack.TryAttack(Time.time), Is.True);
            yield return Until(() => _controller.IsImpactPaused);
            yield return new WaitForEndOfFrame();
            Assert.That(_video.CurrentClip, Is.EqualTo("attack_nw"));
            Assert.That(_video.CurrentFrame, Is.EqualTo(5), "Use the authored marker, not the legacy contact index 6.");
            var contact = _hero.sprite;
            Assert.That(_trail.SourceFamily, Is.EqualTo("eight-direction"));
            Assert.That(_trail.TrailRenderer.enabled, Is.False, "Old three-direction traces cannot overlay the new frame.");
            int impacts = 0;
            Vector3 point = default;
            _trail.QueueGroundImpact(tip => { impacts++; point = tip; });
            _trail.RefreshVisibleFrame(); _trail.RefreshVisibleFrame();
            Assert.That(impacts, Is.EqualTo(1));
            var expected = _hero.transform.TransformPoint(new Vector3(5.5f / 48, 51.5f / 48, 0));
            Assert.That(Vector3.Distance(point, expected), Is.LessThan(.0001f));
            _video.enabled = false;
            yield return new WaitForSeconds(.05f);
            _video.enabled = true;
            Assert.That(_video.CurrentFrame, Is.EqualTo(5));
            Assert.That(_hero.sprite, Is.SameAs(contact));
            Assert.That(_hero.flipX || _hero.flipY, Is.False);
        }

        [UnityTest]
        public IEnumerator ReadyLibraryResyncsTheMissedSecondComboAndDeathLeavesTheNewAttack()
        {
            InstallSyntheticLibrary();
            _controller.Face(new Vector2(-1, -1));
            _profile.combo[1].windup = .5f;
            Assert.That(_attack.TryAttack(Time.time), Is.True);
            Assert.That(_attack.TryAttack(Time.time), Is.True);
            _video.enabled = false;
            yield return Until(() => _attack.ComboIndex == 1 && _attack.Elapsed >= .12f);
            _video.enabled = true;
            Assert.That(_video.CurrentClip, Is.EqualTo("attack2_sw"));
            Assert.That(_video.CurrentFrame, Is.GreaterThan(0));
            Assert.That(_hero.flipX || _hero.flipY, Is.False);
            Assert.That(_health.TryApplyDamage(100), Is.True);
            yield return new WaitForEndOfFrame();
            Assert.That(_video.CurrentClip, Does.StartWith("death_"));
            Assert.That(_trail.TrailRenderer.enabled, Is.False);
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
        public IEnumerator ReenabledVisualResamplesAnAttackThatAdvancedWhileDisabled()
        {
            _controller.Face(Vector2.left);
            _profile.combo[0].windup = .6f;
            Assert.That(_attack.TryAttack(Time.time), Is.True);
            yield return new WaitForEndOfFrame();
            string clip = _video.CurrentClip;
            int before = _video.CurrentFrame;
            bool flip = _hero.flipX;
            _video.enabled = false;
            yield return new WaitForSeconds(.24f);
            Assert.That(_attack.IsAttacking, Is.True);
            _video.enabled = true;
            Assert.That(_video.CurrentClip, Is.EqualTo(clip));
            Assert.That(_video.CurrentFrame, Is.GreaterThan(before), "OnEnable must sample the current combat time immediately.");
            Assert.That(_hero.flipX, Is.EqualTo(flip));
            Assert.That(_hero.sprite, Is.Not.Null);
            yield return new WaitForEndOfFrame();
            _trail.RefreshVisibleFrame();
            if (!_video.EightDirectionReady) AssertRegisteredToActualHero();
        }

        [UnityTest]
        public IEnumerator ReenabledVisualRecoversTheContactPoseDuringImpactStop()
        {
            _controller.Face(Vector2.left);
            _attack.ActiveWindowOpened += () => _attack.PauseForImpact(.4f);
            Assert.That(_attack.TrySkill(), Is.True);
            yield return Until(() => _attack.Phase == "STRIKE");
            yield return new WaitForEndOfFrame();
            Sprite contact = _hero.sprite;
            _video.enabled = false;
            yield return new WaitForSeconds(.05f);
            Assert.That(_controller.IsImpactPaused, Is.True);
            _video.enabled = true;
            Assert.That(_video.CurrentClip, Is.EqualTo("charge_release_s"));
            Assert.That(_video.CurrentFrame, Is.EqualTo(6));
            Assert.That(_hero.sprite, Is.SameAs(contact));
            Assert.That(_hero.flipX, Is.True);
            _trail.RefreshVisibleFrame();
            AssertRegisteredToActualHero();
        }

        [UnityTest]
        public IEnumerator ReenabledVisualUsesTheNewComboRatherThanTheMissedAttackEvent()
        {
            _profile.combo[1].windup = .5f;
            Assert.That(_attack.TryAttack(Time.time), Is.True);
            Assert.That(_attack.TryAttack(Time.time), Is.True);
            _video.enabled = false;
            yield return Until(() => _attack.ComboIndex == 1 && _attack.Elapsed >= .12f);
            _video.enabled = true;
            Assert.That(_video.CurrentClip, Does.StartWith("attack2_"));
            Assert.That(_video.CurrentFrame, Is.GreaterThan(0));
            yield return new WaitForEndOfFrame();
            _trail.RefreshVisibleFrame();
            if (!_video.EightDirectionReady) AssertRegisteredToActualHero();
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
