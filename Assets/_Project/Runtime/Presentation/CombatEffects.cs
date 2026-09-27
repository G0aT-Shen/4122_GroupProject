using UnityEngine;
using Whisper.Combat;
using Whisper.Core;
using Whisper.Player;

namespace Whisper.Presentation
{
    [RequireComponent(typeof(PlayerAttack),typeof(PlayerController))]
    public sealed class CombatEffects : MonoBehaviour
    {
        private sealed class Visual
        {
            public SpriteRenderer renderer;
            public Sprite[] frames;
            public float age, duration, alpha;
            public bool live;
        }
        private readonly Visual[] _pool=new Visual[32];
        private GameObject _root;
        private int _next;
        private PlayerAttack _attack;
        private PlayerController _controller;
        private Health _health;
        private SpriteRenderer _hero;
        private CameraFollow2D _camera;
        private AudioSource _audio;
        private float _ghostAt, _lastHitSound=-1;
        public static bool ReducedMotion { get; private set; }
        public static void SetReducedMotion(bool value)
        {
            ReducedMotion=value; PlayerPrefs.SetInt("Whisper.ReducedCombatMotion",value?1:0);
        }
        private CombatProfile Profile=>_attack.Profile;
        private void Awake()
        {
            ReducedMotion=PlayerPrefs.GetInt("Whisper.ReducedCombatMotion",0)!=0;
            _attack=GetComponent<PlayerAttack>(); _controller=GetComponent<PlayerController>(); _health=GetComponent<Health>();
            var visual=GetComponentInChildren<CA01CharacterVisual>(); if(visual!=null)_hero=visual.GetComponent<SpriteRenderer>();
            if(Camera.main!=null)_camera=Camera.main.GetComponent<CameraFollow2D>();
            _audio=gameObject.AddComponent<AudioSource>(); _audio.playOnAwake=false; _audio.spatialBlend=0; _audio.volume=.32f;
            _root=new GameObject("Combat Effects Pool");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(_root,gameObject.scene);
            for(int i=0;i<_pool.Length;i++)
            {
                var go=new GameObject("Effect "+i);go.transform.SetParent(_root.transform);
                var sr=go.AddComponent<SpriteRenderer>();sr.enabled=false;
                _pool[i]=new Visual{renderer=sr};
            }
        }
        private void OnEnable()
        {
            _attack=GetComponent<PlayerAttack>();_controller=GetComponent<PlayerController>();_health=GetComponent<Health>();
            _attack.ActiveWindowOpened+=OnSwing;_attack.HitConfirmed+=OnHit;
            _controller.DashStarted+=OnDash;_health.Damaged+=OnHurt;
        }
        private void OnDisable()
        {
            if(_attack!=null){_attack.ActiveWindowOpened-=OnSwing;_attack.HitConfirmed-=OnHit;}
            if(_controller!=null)_controller.DashStarted-=OnDash;
            if(_health!=null)_health.Damaged-=OnHurt;
            // Scene unloading can destroy the separate pool before this component.
            foreach(var v in _pool)
            {
                if(v==null)continue;
                v.live=false;
                if(v.renderer!=null)v.renderer.enabled=false;
            }
        }
        private void OnDestroy() { if(_root!=null)Destroy(_root); }
        private void Update()
        {
            if(_controller.IsDashing && !ReducedMotion && Time.time>=_ghostAt && _hero!=null)
            {
                _ghostAt=Time.time+.045f;
                Spawn(null,_hero.transform.position,0,_hero.transform.lossyScale,.15f,new Color(.29f,.38f,.42f,.38f),_hero.sprite,_hero.flipX,-2);
            }
            foreach(var v in _pool)
            {
                if(!v.live)continue;
                v.age+=Time.deltaTime;
                if(v.age>=v.duration){v.live=false;v.renderer.enabled=false;continue;}
                float progress=v.age/v.duration;
                if(v.frames!=null && v.frames.Length>0)v.renderer.sprite=v.frames[Mathf.Min(v.frames.Length-1,(int)(progress*v.frames.Length))];
                var color=v.renderer.color;color.a=v.alpha*(1f-progress*.85f);v.renderer.color=color;
            }
        }
        private void OnSwing()
        {
            var direction=_attack.AttackDirection;
            float angle=Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg;
            if(_attack.IsSkill)
            {
                Spawn(Profile.skillFrames,(Vector2)transform.position+direction*Profile.skill.reach,0,Vector3.one*1.3f,.32f,Color.white);
                Play(Profile.skillSound,.9f);
            }
            else
            {
                var center=(Vector2)transform.position+Vector2.up*.8f+direction*.55f;
                float size=_attack.ComboIndex==2?1.35f:1f;
                Spawn(Profile.slashFrames,center,angle,new Vector3(size,_attack.ComboIndex==1?-size:size,1),.18f,Color.white);
                Play(Profile.swingSound,1f+_attack.ComboIndex*.08f);
            }
        }
        private void OnHit(Health target,Vector2 point,int amount)
        {
            Spawn(Profile.impactFrames,point+Vector2.up*.45f,0,Vector3.one*(amount>=4?1.25f:1),.2f,Color.white);
            if(_camera!=null && !ReducedMotion)_camera.AddImpact(amount>=4?.075f:.035f);
            if(Time.time-_lastHitSound>.035f){Play(Profile.impactSound,amount>=4?.8f:1.1f);_lastHitSound=Time.time;}
        }
        private void OnDash()
        {
            _ghostAt=Time.time;
            Spawn(Profile.dustFrames,transform.position,Mathf.Atan2(_controller.Facing.y,_controller.Facing.x)*Mathf.Rad2Deg,Vector3.one,.2f,Color.white);
            Play(Profile.dashSound,1);
        }
        private void OnHurt(int amount)
        {
            Spawn(Profile.impactFrames,(Vector2)transform.position+Vector2.up,0,Vector3.one,.18f,new Color(.78f,.5f,.38f));
            if(_camera!=null && !ReducedMotion)_camera.AddImpact(.055f);
            Play(Profile.impactSound,.65f);
        }
        private void Play(AudioClip clip,float pitch)
        {
            if(clip==null || _audio==null)return;
            _audio.pitch=pitch;_audio.PlayOneShot(clip);
        }
        private void Spawn(Sprite[] frames,Vector3 position,float angle,Vector3 scale,float duration,Color color,Sprite sprite=null,bool flip=false,int order=2)
        {
            if(sprite==null && (frames==null || frames.Length==0))return;
            var v=_pool[_next++%_pool.Length];
            v.frames=frames;v.age=0;v.duration=duration;v.alpha=color.a;v.live=true;
            var t=v.renderer.transform;
            position.x=Mathf.Round(position.x*48)/48;position.y=Mathf.Round(position.y*48)/48;
            t.position=position;t.rotation=Quaternion.Euler(0,0,angle);t.localScale=scale;
            v.renderer.sprite=sprite!=null?sprite:frames[0];v.renderer.flipX=flip;v.renderer.color=color;
            v.renderer.sortingOrder=(_hero!=null?_hero.sortingOrder:1000)+order;v.renderer.enabled=true;
        }
    }
}
