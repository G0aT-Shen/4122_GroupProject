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
        [Serializable] private sealed class Entry { public string id, resource, acquisition; }
        [Serializable] private sealed class Manifest { public Entry[] entries; }
        private readonly Dictionary<string, Entry> _entries = new();
        private BlessingService _service;
        private CombatEffects _effects;
        private BlessingCombatRuntime _runtime;
        private Player.PlayerController _player;
        private CA01CharacterVisual _hero;
        private SpriteRenderer _heroRenderer;
        private Core.Health _health;
        private readonly SpriteRenderer[] _states=new SpriteRenderer[5];
        private readonly HashSet<string> _frameEffects=new();
        private int _effectFrame=-1;
        public int PreparedCount => _entries.Count;

        private void Awake()
        {
            _effects = GetComponent<CombatEffects>();
            _player=GetComponent<Player.PlayerController>(); _hero=GetComponentInChildren<CA01CharacterVisual>();
            _health=GetComponent<Core.Health>(); _heroRenderer=_hero!=null?_hero.GetComponent<SpriteRenderer>():null;
            string[] names={"sun_shield","maw_shield","night_shield","night","sacrifice"};
            for(int i=0;i<_states.Length;i++)
            {
                var child=new GameObject("Blessing state "+names[i]); child.transform.SetParent(transform,false);
                var renderer=child.AddComponent<SpriteRenderer>(); renderer.enabled=false;
                var frames=FreeVfxLibrary.Load(names[i]);
                if(frames!=null) renderer.sprite=frames[Mathf.Min(4,frames.Length-1)];
                _states[i]=renderer;
            }
            var asset = Resources.Load<TextAsset>("FreeVisuals/blessing-vfx");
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
        private void Activated(BlessingDefinition definition) => PlayFor(definition.Id, (Vector2)transform.position + Vector2.up * .85f);

        private void CombatTriggered(BlessingTrigger trigger)
        {
            if(!_entries.TryGetValue(trigger.Id,out var entry)) return;
            if(_effectFrame!=Time.frameCount) { _effectFrame=Time.frameCount; _frameEffects.Clear(); }
            // Several crit blessings can confirm on one hit; draw that family once per target.
            var key=entry.resource+":"+(trigger.Target!=null?trigger.Target.GetEntityId():GetEntityId());
            if(!_frameEffects.Add(key)) return;
            if(trigger.Id=="maw_feast")
                _effects.PlayLibraryEffectTrail(entry.resource,trigger.Position,
                    (Vector2)transform.position+Vector2.up*.85f,.75f,.45f,transform);
            else PlayFor(trigger.Id,trigger.Position);
        }
        private void LateUpdate()
        {
            if(_runtime==null || _hero==null) return;
            var order=_heroRenderer.sortingOrder;
            for(int i=0;i<_states.Length;i++)
            {
                bool active=i switch { 0=>_runtime.SunShield>0, 1=>_runtime.MawShield>0,
                    2=>_runtime.DashDefenseActive, 3=>_runtime.NextCriticalReady, _=>_runtime.SacrificeStacks>0 };
                var state=_states[i]; state.enabled=active && state.sprite!=null && !_health.IsDead;
                if(!state.enabled) continue;
                var offset=Vector2.up*.85f;
                if(i>=3) offset+=_player.Facing*.52f;
                state.transform.localPosition=new Vector3(Mathf.Round(offset.x*48)/48,Mathf.Round(offset.y*48)/48,0);
                state.transform.localScale=Vector3.one*(i==0?1.1f:i==1?1.25f:i==2?1.35f:i==3?.42f:.45f+_runtime.SacrificeStacks*.05f);
                state.sortingOrder=order+(i>=3?5:2);
                state.color=new Color(1,1,1,i>=3?.65f:.28f);
            }
        }

        public bool PlayFor(string blessingId, Vector2 position, bool acquisition = false)
        {
            if (!_entries.TryGetValue(blessingId, out var entry)) return false;
            float scale=blessingId=="sun_embers"?2.2f:blessingId=="sun_break_mist"?2.4f:
                entry.resource=="burn"?.7f:entry.resource=="night"?.85f:1.15f;
            float duration=entry.resource=="night"?.3f:blessingId=="sun_break_mist"?.9f:.55f;
            return _effects.PlayLibraryEffect(acquisition ? entry.acquisition : entry.resource, position,
                acquisition ? 1.65f : scale, acquisition ? .8f : duration);
        }
        public void PreviewGod(BlessingGod god)
        {
            var family = god == BlessingGod.KindledSun ? "sun" : god == BlessingGod.MutedNight ? "night" : "maw";
            _effects.PlayLibraryEffect(family, (Vector2)transform.position + Vector2.up * .85f, 1.65f, .8f);
        }
    }
}
