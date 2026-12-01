using UnityEngine;
using Whisper.Core;
using Whisper.Presentation;

namespace Whisper.Blessings
{
    [RequireComponent(typeof(Health))]
    public sealed class BlessingBurn : MonoBehaviour
    {
        private Health _health, _source;
        private SpriteRenderer _flame, _body;
        private Sprite[] _frames;
        private int _fps;
        private CombatEffects _feedback;
        private float _nextTick, _started, _expires;
        private bool _burning;
        public bool IsBurning => _burning;
        public string BlessingId { get; private set; }
        private void Awake()
        {
            _health=GetComponent<Health>(); _body=GetComponent<SpriteRenderer>();
            var visual=new GameObject("Blessing burn (3 seconds)"); visual.transform.SetParent(transform,false);
            visual.transform.localPosition=Vector3.up*.65f;
            // Preserve the current effect's native pixel size on enlarged elites and bosses.
            visual.transform.localScale=new Vector3(1f/transform.lossyScale.x,1f/transform.lossyScale.y,1);
            _flame=visual.AddComponent<SpriteRenderer>(); _flame.color=Color.white; _flame.enabled=false;
            var clip = ReviewedBlessingClips.Get(ReviewedBlessingClips.FireTail);
            _frames = clip?.Frames;
            _fps = clip?.fps ?? 30;
        }
        public void Ignite(Health source, string id)
        {
            _source=source; BlessingId=id;
            _feedback=source!=null?source.GetComponent<CombatEffects>():null;
            // Repeated hits refresh the remaining burn without delaying its next damage tick.
            if(!_burning) { _nextTick=Time.time+1; _started=Time.time; }
            _burning=true; _expires=Time.time+3;
            _flame.enabled=_frames!=null;
            if (_frames != null) _flame.sprite = _frames[(int)((Time.time - _started) * _fps) % _frames.Length];
        }
        private void Update()
        {
            if(!_burning) return;
            if(_health.IsDead || _source==null || _source.IsDead) { Clear(); return; }
            if(_frames!=null)
            {
                _flame.sprite=_frames[(int)((Time.time - _started) * _fps) % _frames.Length];
                var point=transform.position+Vector3.up*.65f;
                point.x=Mathf.Round(point.x*48)/48; point.y=Mathf.Round(point.y*48)/48;
                _flame.transform.position=point;
                _flame.sortingOrder=(_body!=null?_body.sortingOrder:1000)+3;
            }
            while(_burning && Time.time>=_nextTick && _nextTick<=_expires+.0001f)
            {
                _nextTick+=1;
                // Keep the final tick marked as burning through its credited death event.
                var point=(Vector2)transform.position;
                if(_health.TryApplyDamage(3f,_source,DamageKind.Burn)) _feedback?.ShowDamageNumber(point,3);
                if(_health.IsDead) { Clear(); return; }
            }
            if(Time.time>=_expires) Clear();
        }
        private void Clear() { _burning=false; if(_flame!=null)_flame.enabled=false; }
        private void OnDisable() => Clear();
    }
}
