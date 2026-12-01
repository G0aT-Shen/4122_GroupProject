using System;
using System.Collections.Generic;
using UnityEngine;
using Whisper.Blessings;

namespace Whisper.Presentation
{
    /// <summary>Acquisition bursts, confirmed combat triggers, and persistent blessing states.</summary>
    [RequireComponent(typeof(CombatEffects))]
    public sealed class FreeBlessingEffects : MonoBehaviour
    {
        [Serializable]
        private sealed class Entry
        {
            public string id, resource, acquisition;
            public float acquisitionSeconds, effectSeconds;
        }
        [Serializable] private sealed class Manifest { public Entry[] entries; }
        private readonly Dictionary<string, Entry> _entries = new();
        private BlessingService _service;
        private CombatEffects _effects;
        private BlessingCombatRuntime _runtime;
        private Player.PlayerController _player;
        private SpriteRenderer _heroRenderer;
        private Core.Health _health;
        private readonly SpriteRenderer[] _states=new SpriteRenderer[5];
        private readonly HashSet<string> _frameEffects=new();
        private int _effectFrame=-1;
        private readonly float[] _stateStarts = new float[5];
        private static readonly string[] StateNames={"sun_shield","maw_shield","night_shield","night","sacrifice"};
        public int PreparedCount => _entries.Count;

        private void Awake()
        {
            _effects = GetComponent<CombatEffects>();
            _player = GetComponent<Player.PlayerController>();
            _health = GetComponent<Core.Health>();
            var hero = GetComponentInChildren<CA01CharacterVisual>();
            _heroRenderer = hero != null ? hero.GetComponent<SpriteRenderer>() : GetComponent<SpriteRenderer>();
            for(int i=0;i<_states.Length;i++)
            {
                var child=new GameObject("Blessing state "+StateNames[i]); child.transform.SetParent(transform,false);
                var renderer=child.AddComponent<SpriteRenderer>(); renderer.enabled=false;
                if (i < 3)
                {
                    var frames = PixelVfxLibrary.Load(StateNames[i] + "_state");
                    if (frames != null) renderer.sprite = frames[0];
                }
                _states[i]=renderer;
            }
            var asset = Resources.Load<TextAsset>("PixelVfxTrial/blessing-vfx");
            if (asset == null) return;
            foreach (var entry in JsonUtility.FromJson<Manifest>(asset.text).entries)
                _entries.Add(entry.id, entry);
        }

        public void Bind(BlessingService service)
        {
            Unbind();
            _service = service;
            if (_service == null) return;
            _service.SelectionConfirmed += Acquired;
            _service.ActivationConfirmed += Activated;
            _runtime=GetComponent<BlessingCombatRuntime>();
            if(_runtime!=null) _runtime.Triggered+=CombatTriggered;
        }
        public void Unbind()
        {
            if (_service != null)
            { _service.SelectionConfirmed -= Acquired; _service.ActivationConfirmed -= Activated; }
            if(_runtime!=null) _runtime.Triggered-=CombatTriggered;
            _runtime=null;
            foreach(var state in _states) if(state!=null)state.enabled=false;
            _service = null;
        }
        private void OnDisable() => Unbind();
        private void Acquired(BlessingSelection selection) => PlayFor(selection.Definition.Id, (Vector2)transform.position + Vector2.up * .85f, true);
        private void Activated(BlessingDefinition definition)
        {
            var anchor = (Vector2)transform.position;
            if (definition.Id != "sun_break_mist") anchor += Vector2.up * .85f;
            PlayFor(definition.Id, anchor);
        }

        private void CombatTriggered(BlessingTrigger trigger)
        {
            if(!_entries.TryGetValue(trigger.Id,out var entry)) return;
            // Ignite owns both the first visible flame and all refreshes on a living target.
            if (trigger.Id == "sun_brand" && trigger.Target != null && !trigger.Target.IsDead &&
                trigger.Target.TryGetComponent<BlessingBurn>(out var burn) && burn.IsBurning) return;
            if (trigger.Id == "night_shadow" && trigger.Target == null)
            {
                // The opening of the same skull clip is the prime. Its intact phase persists until spent.
                _states[3].enabled = false;
                return;
            }
            if(_effectFrame!=Time.frameCount) { _effectFrame=Time.frameCount; _frameEffects.Clear(); }
            // Several crit blessings can confirm on one hit; draw that family once per target.
            var key=entry.resource+":"+(trigger.Target!=null?trigger.Target.GetEntityId():GetEntityId());
            if(!_frameEffects.Add(key)) return;
            if(trigger.Id=="maw_feast")
                _effects.PlayLibraryEffectTrail(entry.resource,trigger.Position,
                    (Vector2)transform.position+Vector2.up*.85f,Duration(entry, false),transform);
            else
            {
                var point = trigger.Position;
                if (entry.resource == ReviewedBlessingClips.Prefix + "fire-ring" && trigger.Target != null)
                    point = trigger.Target.transform.position;
                PlayFor(trigger.Id, point);
            }
        }
        private void LateUpdate()
        {
            if (_runtime == null) return;
            var order = _heroRenderer != null ? _heroRenderer.sortingOrder : 1000;
            for(int i=0;i<_states.Length;i++)
            {
                bool active=i switch { 0=>_runtime.SunShield>0, 1=>_runtime.MawShield>0,
                    2=>_runtime.DashDefenseActive, 3=>_runtime.NextCriticalReady, _=>_runtime.SacrificeStacks>0 };
                var state=_states[i];
                if (!active || _health.IsDead) { state.enabled = false; continue; }
                if (i >= 3)
                {
                    if (!state.enabled) _stateStarts[i] = Time.time;
                    var clip = ReviewedBlessingClips.Get(i == 3 ? ReviewedBlessingClips.Curse : ReviewedBlessingClips.ReverseClock);
                    var frames = clip?.Frames;
                    if (frames == null) continue;
                    var age = Time.time - _stateStarts[i];
                    int frame;
                    if (i == 3)
                    {
                        // Use the 1.5x duration from the acquisition. Loop only the intact, burning skull.
                        frame = (int)(age * clip.fps / 1.5f);
                        const int intactStart = 31, intactEnd = 49;
                        if (frame >= intactEnd) frame = intactStart + (frame - intactStart) % (intactEnd - intactStart);
                    }
                    else frame = (int)(age * clip.fps) % frames.Length;
                    state.sprite = frames[frame];
                }
                state.enabled = state.sprite != null;
                if (!state.enabled) continue;
                var offset=Vector2.up*.85f;
                if(i>=3) offset+=_player.Facing*.52f;
                var world=transform.position+(Vector3)offset;
                world.x=Mathf.Round(world.x*48)/48;world.y=Mathf.Round(world.y*48)/48;
                state.transform.position=world;
                state.transform.localScale=Vector3.one;
                state.sortingOrder=order+(i>=3?5:2);
                state.color=Color.white;
            }
        }

        public bool PlayFor(string blessingId, Vector2 position, bool acquisition = false)
        {
            if (!_entries.TryGetValue(blessingId, out var entry)) return false;
            return _effects.PlayLibraryEffect(acquisition ? entry.acquisition : entry.resource, position, Duration(entry, acquisition));
        }

        private static float Duration(Entry entry, bool acquisition)
        {
            var configured = acquisition ? entry.acquisitionSeconds : entry.effectSeconds;
            if (configured > 0) return configured;
            var reviewed = ReviewedBlessingClips.Get(acquisition ? entry.acquisition : entry.resource);
            if (reviewed != null) return reviewed.duration;
            return acquisition ? .8f : .55f;
        }
        public void PreviewGod(BlessingGod god)
        {
            var family = god == BlessingGod.KindledSun ? "sun" : god == BlessingGod.MutedNight ? "night" : "maw";
            _effects.PlayLibraryEffect(family, (Vector2)transform.position + Vector2.up * .85f, .8f);
        }
    }
}
