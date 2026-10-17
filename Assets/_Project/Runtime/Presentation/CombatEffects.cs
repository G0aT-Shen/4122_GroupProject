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
            public bool moving;
            public Vector3 start, end;
            public Transform destination;
            public Vector3 destinationOffset;
        }
        private readonly Visual[] _pool=new Visual[32];
        private GameObject _root;
        private int _next;
        private PlayerAttack _attack;
        private PlayerController _controller;
        private Health _health;
        private SpriteRenderer _hero;
        private CameraFollow2D _camera;
        private CombatCameraImpulse _cameraImpulse;
        private Camera _viewCamera;
        private Sprite[] _slash, _impact, _skill;
        private SpriteRenderer _shadow;
        private sealed class Number { public Vector3 position; public float age, amount; public bool live; }
        private readonly Number[] _numbers = new Number[12];
        private int _nextNumber;
        private GUIStyle _numberStyle;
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
            _viewCamera=Camera.main;
            if(_viewCamera!=null && _camera==null)
            {
                _cameraImpulse=_viewCamera.GetComponent<CombatCameraImpulse>();
                if(_cameraImpulse==null)_cameraImpulse=_viewCamera.gameObject.AddComponent<CombatCameraImpulse>();
            }
            _slash=FreeVfxLibrary.Load("slash")??LoadFrames("slash",8);
            _impact=FreeVfxLibrary.Load("impact")??LoadFrames("impact",6);
            _skill=FreeVfxLibrary.Load("skill")??LoadFrames("skill",8);
            _audio=gameObject.AddComponent<AudioSource>(); _audio.playOnAwake=false; _audio.spatialBlend=0; _audio.volume=.48f;
            _root=new GameObject("Combat Effects Pool");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(_root,gameObject.scene);
            for(int i=0;i<_pool.Length;i++)
            {
                var go=new GameObject("Effect "+i);go.transform.SetParent(_root.transform);
                var sr=go.AddComponent<SpriteRenderer>();sr.enabled=false;
                _pool[i]=new Visual{renderer=sr};
            }
            for(int i=0;i<_numbers.Length;i++)_numbers[i]=new Number();
            var shadowObject=new GameObject("Player contact shadow");shadowObject.transform.SetParent(transform,false);
            _shadow=shadowObject.AddComponent<SpriteRenderer>();_shadow.sprite=Resources.Load<Sprite>("Courtyard/shadow");
            shadowObject.transform.localScale=new Vector3(.9f,.8f,1);
        }
        private void OnEnable()
        {
            _attack=GetComponent<PlayerAttack>();_controller=GetComponent<PlayerController>();_health=GetComponent<Health>();
            _attack.ActiveWindowOpened+=OnSwing;_attack.DamageConfirmed+=OnHit;
            _controller.DashStarted+=OnDash;_health.Damaged+=OnHurt;
        }
        private void OnDisable()
        {
            if(_attack!=null){_attack.ActiveWindowOpened-=OnSwing;_attack.DamageConfirmed-=OnHit;}
            if(_controller!=null)_controller.DashStarted-=OnDash;
            if(_health!=null)_health.Damaged-=OnHurt;
            // Scene unloading can destroy the separate pool before this component.
            foreach(var v in _pool)
            {
                if(v==null)continue;
                v.live=false;
                if(v.renderer!=null)v.renderer.enabled=false;
            }
            foreach(var number in _numbers)if(number!=null)number.live=false;
        }
        private void OnDestroy() { if(_root!=null)Destroy(_root); }
        private void Update()
        {
            if(_controller.IsDashing && !ReducedMotion && Time.time>=_ghostAt && _hero!=null)
            {
                _ghostAt=Time.time+.045f;
                Spawn(null,_hero.transform.position,0,_hero.transform.lossyScale,.24f,new Color(.58f,.73f,.74f,.6f),_hero.sprite,_hero.flipX,-2);
            }
            foreach(var v in _pool)
            {
                if(!v.live)continue;
                v.age+=Time.deltaTime;
                if(v.age>=v.duration){v.live=false;v.renderer.enabled=false;continue;}
                float progress=v.age/v.duration;
                if(v.moving)
                {
                    var end=v.destination!=null?v.destination.position+v.destinationOffset:v.end;
                    var p=Vector3.Lerp(v.start,end,1f-(1f-progress)*(1f-progress));
                    p.x=Mathf.Round(p.x*48)/48; p.y=Mathf.Round(p.y*48)/48; v.renderer.transform.position=p;
                }
                if(v.frames!=null && v.frames.Length>0)v.renderer.sprite=v.frames[Mathf.Min(v.frames.Length-1,(int)(progress*v.frames.Length))];
                var color=v.renderer.color;color.a=v.alpha*(1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1f,progress)));v.renderer.color=color;
            }
            foreach(var number in _numbers)if(number.live){number.age+=Time.deltaTime;if(number.age>=.7f)number.live=false;}
            if(_shadow!=null && _hero!=null)_shadow.sortingOrder=_hero.sortingOrder-4;
        }
        private void OnSwing()
        {
            var direction=_attack.AttackDirection;
            float angle=Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg;
            if(_attack.IsSkill)
            {
                var scale=Mathf.Lerp(1.35f,1.8f,_attack.ReleasedCharge);
                Spawn(_skill??Profile.skillFrames,(Vector2)transform.position+direction*_attack.CurrentMove.reach+Vector2.up*.25f,0,Vector3.one*scale,.44f,new Color(1,.84f,.6f),order:18);
                Spawn(FreeVfxLibrary.Load("dust")??Profile.dustFrames,(Vector2)transform.position+direction*_attack.CurrentMove.reach,0,Vector3.one*scale,.3f,new Color(.63f,.75f,.74f),order:2);
                Play(Profile.skillSound,Mathf.Lerp(.95f,.75f,_attack.ReleasedCharge));
            }
            else
            {
                var center=(Vector2)transform.position+Vector2.up*.8f+direction*.55f;
                var returning=_attack.ComboIndex==1;
                var heavy=_attack.ComboIndex==2;
                float size=heavy?1.65f:returning?1.25f:1.4f;
                Spawn(_slash??Profile.slashFrames,center,angle+(heavy?65:0),new Vector3(size,returning?-size:size,1),heavy?.32f:.24f,returning?new Color(.7f,.88f,.86f):new Color(1,.88f,.67f),order:18);
                if(heavy)Spawn(FreeVfxLibrary.Load("dust")??Profile.dustFrames,(Vector2)transform.position+direction*_attack.CurrentMove.reach,0,Vector3.one*1.2f,.28f,new Color(.7f,.75f,.72f),order:2);
                Play(Profile.swingSound,heavy?.8f:returning?1.15f:1f);
            }
        }
        private void OnHit(Health target,Vector2 point,float amount)
        {
            Spawn(_impact??Profile.impactFrames,point+Vector2.up*.65f,0,Vector3.one*(amount>=4?1.65f:1.35f),.27f,Color.white,
                order:20+(_hero!=null?Mathf.RoundToInt((_hero.transform.position.y-point.y)*100):0));
            ShowDamageNumber(point,amount);
            Shake(amount>=4?.09f:.045f);
            if(Time.time-_lastHitSound>.035f){Play(Profile.impactSound,amount>=4?.8f:1.1f);_lastHitSound=Time.time;}
        }
        private void OnDash()
        {
            _ghostAt=Time.time;
            Spawn(FreeVfxLibrary.Load("dust")??Profile.dustFrames,transform.position,Mathf.Atan2(_controller.Facing.y,_controller.Facing.x)*Mathf.Rad2Deg,Vector3.one,.25f,Color.white);
            Play(Profile.dashSound,1);
        }
        private void OnHurt(int amount)
        {
            Spawn(_impact??Profile.impactFrames,(Vector2)transform.position+Vector2.up,0,Vector3.one*1.25f,.24f,new Color(.9f,.55f,.38f));
            Shake(.065f);
            Play(Profile.impactSound,.65f);
        }
        private void Play(AudioClip clip,float pitch)
        {
            if(clip==null || _audio==null)return;
            _audio.pitch=pitch;_audio.PlayOneShot(clip, PresentationSettings.EffectsVolume);
        }
        private static Sprite[] LoadFrames(string name,int count)
        {
            var frames=new Sprite[count];
            for(int i=0;i<count;i++){frames[i]=Resources.Load<Sprite>("Courtyard/"+name+"_"+i);if(frames[i]==null)return null;}
            return frames;
        }
        public bool PlayLibraryEffect(string name, Vector2 position, float scale = 1.35f, float duration = .65f)
        {
            var frames = FreeVfxLibrary.Load(name);
            if (frames == null) return false;
            Spawn(frames, position, 0, Vector3.one * scale, duration, new Color(1, 1, 1, .85f), order:24);
            return true;
        }
        public void ShowDamageNumber(Vector2 point,float amount)
        {
            var number=_numbers[_nextNumber++%_numbers.Length]; number.position=point+Vector2.up*1.55f;
            number.amount=amount; number.age=0; number.live=true;
        }
        public bool PlayLibraryEffectTrail(string name,Vector2 from,Vector2 to,float scale,float duration,Transform destination=null)
        {
            var frames=FreeVfxLibrary.Load(name); if(frames==null)return false;
            var visual=Spawn(frames,from,0,Vector3.one*scale,duration,new Color(1,1,1,.85f),order:24);
            visual.moving=true; visual.start=from; visual.end=to; visual.destination=destination;
            visual.destinationOffset=destination!=null?(Vector3)to-destination.position:Vector3.zero; return true;
        }
        private void Shake(float strength)
        {
            if(ReducedMotion)return;
            if(_camera!=null)_camera.AddImpact(strength);
            else if(_cameraImpulse!=null)_cameraImpulse.AddImpact(strength);
        }
        private void OnGUI()
        {
            if(_viewCamera==null)return;
            if(_numberStyle==null)_numberStyle=new GUIStyle(GUI.skin.label){font=CrispHud.Font,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
            var oldMatrix=GUI.matrix;GUI.matrix=Matrix4x4.identity;
            if(_attack.IsCharging)
            {
                var p=_viewCamera.WorldToScreenPoint(transform.position+Vector3.up*2.5f);
                if(p.z>0)
                {
                    var bar=new Rect(Mathf.Round(p.x)-32,Mathf.Round(Screen.height-p.y),64,6);
                    var old=GUI.color;
                    GUI.color=new Color(.07f,.09f,.11f);GUI.DrawTexture(bar,Texture2D.whiteTexture);
                    GUI.color=new Color(.94f,.73f,.35f);GUI.DrawTexture(new Rect(bar.x+1,bar.y+1,62*_attack.ChargeProgress,4),Texture2D.whiteTexture);
                    GUI.color=old;
                }
            }
            foreach(var number in _numbers)
            {
                if(!number.live)continue;
                var p=_viewCamera.WorldToScreenPoint(number.position+Vector3.up*(number.age*.8f));
                if(p.z<=0)continue;
                _numberStyle.fontSize=Mathf.Clamp(Mathf.RoundToInt(Screen.height/900f*(number.amount>=4?28:23)),20,42);
                var alpha=1f-Mathf.SmoothStep(.35f,.7f,number.age);
                var rect=new Rect(Mathf.Round(p.x)-40,Mathf.Round(Screen.height-p.y)-18,80,36);
                _numberStyle.normal.textColor=new Color(.055f,.078f,.125f,alpha);
                GUI.Label(new Rect(rect.x+1,rect.y+1,rect.width,rect.height),number.amount.ToString("0.#"),_numberStyle);
                _numberStyle.normal.textColor=number.amount>=4?new Color(.95f,.78f,.47f,alpha):new Color(.85f,.82f,.75f,alpha);
                GUI.Label(rect,number.amount.ToString("0.#"),_numberStyle);
            }
            GUI.matrix=oldMatrix;
        }
        private Visual Spawn(Sprite[] frames,Vector3 position,float angle,Vector3 scale,float duration,Color color,Sprite sprite=null,bool flip=false,int order=2)
        {
            if(sprite==null && (frames==null || frames.Length==0))return null;
            var v=_pool[_next++%_pool.Length];
            v.frames=frames;v.age=0;v.duration=duration;v.alpha=color.a;v.live=true;v.moving=false;v.destination=null;
            var t=v.renderer.transform;
            position.x=Mathf.Round(position.x*48)/48;position.y=Mathf.Round(position.y*48)/48;
            t.position=position;t.rotation=Quaternion.Euler(0,0,angle);t.localScale=scale;
            v.renderer.sprite=sprite!=null?sprite:frames[0];v.renderer.flipX=flip;v.renderer.color=color;
            v.renderer.sortingOrder=(_hero!=null?_hero.sortingOrder:1000)+order;v.renderer.enabled=true;
            return v;
        }
    }
}
