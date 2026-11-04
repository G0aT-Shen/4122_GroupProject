using System;
using System.Collections.Generic;
using UnityEngine;
using Whisper.Core;
using Whisper.Player;

namespace Whisper.Presentation
{
    /// <summary>Samples an overlay for the exact current CA01 sprite rendered this frame.</summary>
    [DefaultExecutionOrder(200)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class CA01WeaponTrail : MonoBehaviour
    {
        [Serializable] private sealed class Manifest { public int version; public Clip[] clips; }
        [Serializable] private sealed class Clip
        {
            public string name, family, sourceClip, sourceResource, resource;
            public int count, width, height;
            public bool[] visible;
            public float[] tipX, tipY;
        }
        private sealed class Frame { public Clip clip; public int index; public Sprite overlay; }
        private static readonly Dictionary<Sprite, Frame> Frames = new();
        private static bool _loaded, _ready;
        private SpriteRenderer _hero;
        private CA01VideoMotionTrial _motion;
        private PlayerAttack _attack;
        private Health _health;
        private CombatEffects _effects;
        private Action<Vector3> _pendingImpact;
        public SpriteRenderer TrailRenderer { get; private set; }
        public string SourceFamily { get; private set; }
        public string SourceClip { get; private set; }
        public int SourceFrame { get; private set; } = -1;
        public Sprite SourceSprite { get; private set; }
        public bool Available { get { EnsureLoaded(); return _ready; } }
        public Vector3 TipWorldPosition { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { Frames.Clear(); _loaded = false; _ready = false; }

        private static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            var asset = Resources.Load<TextAsset>("CA01WeaponTrails/manifest");
            if (asset == null) return;
            try
            {
                var manifest = JsonUtility.FromJson<Manifest>(asset.text);
                if (manifest?.version != 1 || manifest.clips == null || manifest.clips.Length == 0)
                    throw new ArgumentException("Invalid weapon trace manifest");
                foreach (var clip in manifest.clips)
                {
                    if (clip.family != "video" || string.IsNullOrEmpty(clip.sourceResource) ||
                        !clip.sourceResource.StartsWith("CA01VideoTrial/", StringComparison.Ordinal))
                        throw new ArgumentException("Weapon traces require the current CA01 frame library");
                    var source = Resources.LoadAll<Sprite>(clip.sourceResource);
                    var overlays = Resources.LoadAll<Sprite>(clip.resource);
                    Array.Sort(source, (a, b) => string.CompareOrdinal(a.name, b.name));
                    Array.Sort(overlays, (a, b) => string.CompareOrdinal(a.name, b.name));
                    if (source.Length != clip.count || overlays.Length != clip.count || clip.visible?.Length != clip.count ||
                        clip.tipX?.Length != clip.count || clip.tipY?.Length != clip.count)
                        throw new ArgumentException("Incomplete weapon trace " + clip.name);
                    for (int i = 0; i < source.Length; i++)
                    {
                        if ((source[i].pivot - overlays[i].pivot).sqrMagnitude > .001f || source[i].rect.size != overlays[i].rect.size ||
                            source[i].pixelsPerUnit != overlays[i].pixelsPerUnit)
                            throw new ArgumentException("Weapon trace registration differs from " + source[i].name);
                        Frames.Add(source[i], new Frame { clip = clip, index = i, overlay = overlays[i] });
                    }
                }
                _ready = Frames.Count > 0;
            }
            catch (ArgumentException issue)
            {
                Frames.Clear(); _ready = false;
                Debug.LogWarning("[Weapon trace] " + issue.Message + "; keeping the existing effects path.");
            }
        }

        private void Awake()
        {
            _hero = GetComponent<SpriteRenderer>();
            _motion = GetComponent<CA01VideoMotionTrial>();
            _attack = GetComponentInParent<PlayerAttack>(); _health = GetComponentInParent<Health>();
            _effects = GetComponentInParent<CombatEffects>();
            var child = new GameObject("CA01 frame-locked weapon trail");
            child.transform.SetParent(transform, false);
            TrailRenderer = child.AddComponent<SpriteRenderer>(); TrailRenderer.enabled = false;
            EnsureLoaded();
        }

        public void QueueGroundImpact(Action<Vector3> impact)
        {
            if (isActiveAndEnabled) _pendingImpact = impact;
        }
        public void Clear()
        {
            _pendingImpact = null;
            if (TrailRenderer != null) TrailRenderer.enabled = false;
            SourceSprite = null; SourceFrame = -1; SourceFamily = null; SourceClip = null;
        }
        private void OnDisable() => Clear();
        private void LateUpdate() => RefreshVisibleFrame();

        public void RefreshVisibleFrame()
        {
            if (!isActiveAndEnabled || !PixelVfxLibrary.Ready || _effects == null || !_effects.isActiveAndEnabled ||
                _hero == null || !_hero.enabled || _attack == null || !_attack.IsAttacking || _attack.IsCharging ||
                (_health != null && _health.IsDead) || _hero.sprite == null)
            { Clear(); return; }
            if (CA01EightDirectionLibrary.TryGetTip(_hero.sprite, out var authoredTip))
            {
                // Old overlays are registered to different body/weapon pixels and cannot be reused.
                // Keep the existing ground-impact callback, registered to this new frame's real tip.
                if (TrailRenderer != null) TrailRenderer.enabled = false;
                SourceSprite = _hero.sprite; SourceFamily = "eight-direction";
                SourceClip = _motion != null ? _motion.CurrentClip : null;
                SourceFrame = _motion != null ? _motion.CurrentFrame : -1;
                var authoredLocalTip = new Vector3(authoredTip.x, authoredTip.y, 0);
                if (_hero.flipX) authoredLocalTip.x = -authoredLocalTip.x;
                if (_hero.flipY) authoredLocalTip.y = -authoredLocalTip.y;
                TipWorldPosition = _hero.transform.TransformPoint(authoredLocalTip);
                FlushPendingImpact();
                return;
            }
            if (!Available || !Frames.TryGetValue(_hero.sprite, out var frame)) { Clear(); return; }
            SourceSprite = _hero.sprite; SourceFamily = frame.clip.family;
            SourceClip = frame.clip.sourceClip; SourceFrame = frame.index;
            TrailRenderer.sprite = frame.overlay;
            TrailRenderer.flipX = _hero.flipX; TrailRenderer.flipY = _hero.flipY;
            TrailRenderer.sortingLayerID = _hero.sortingLayerID;
            // The visible weapon and body occlude their own short trail.
            TrailRenderer.sortingOrder = _hero.sortingOrder - 1;
            TrailRenderer.color = Color.white;
            TrailRenderer.enabled = frame.clip.visible[frame.index];
            var tip = new Vector3((frame.clip.tipX[frame.index] + .5f - _hero.sprite.pivot.x) / _hero.sprite.pixelsPerUnit,
                (frame.clip.height - frame.clip.tipY[frame.index] - .5f - _hero.sprite.pivot.y) / _hero.sprite.pixelsPerUnit, 0);
            if (_hero.flipX) tip.x = -tip.x;
            if (_hero.flipY) tip.y = -tip.y;
            TipWorldPosition = _hero.transform.TransformPoint(tip);
            FlushPendingImpact();
        }

        private void FlushPendingImpact()
        {
            if (_pendingImpact != null)
            {
                var impact = _pendingImpact; _pendingImpact = null;
                impact(TipWorldPosition);
            }
        }
    }
}
