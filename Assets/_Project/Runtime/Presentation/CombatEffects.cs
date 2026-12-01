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
            public float age, duration, frameRate;
            public bool nativeLifeSteal;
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
        private CA01WeaponTrail _weaponTrail;
        private CA01DashTrail _dashTrail;
        private CameraFollow2D _camera;
        private CombatCameraImpulse _cameraImpulse;
        private Camera _viewCamera;
        private SpriteRenderer _shadow;
        private sealed class Number { public Vector3 position; public float age, amount; public bool live; }
        private readonly Number[] _numbers = new Number[12];
        private int _nextNumber;
        private GUIStyle _numberStyle;
        private const int AudioVoiceCount = 4;
        private readonly AudioSource[] _audioVoices = new AudioSource[AudioVoiceCount];
        private readonly long[] _audioVoiceOrder = new long[AudioVoiceCount];
        private readonly int[] _audioVoiceStartedFrame = new int[AudioVoiceCount];
        private long _audioSequence;
        private TidehookAudio _tidehookAudio;
        private float _ghostAt;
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
            if(_hero!=null)
            {
                _weaponTrail=_hero.GetComponent<CA01WeaponTrail>();
                if(_weaponTrail==null)_weaponTrail=_hero.gameObject.AddComponent<CA01WeaponTrail>();
                _dashTrail=_hero.GetComponent<CA01DashTrail>();
                if(_dashTrail==null)_dashTrail=_hero.gameObject.AddComponent<CA01DashTrail>();
            }
            if(Camera.main!=null)_camera=Camera.main.GetComponent<CameraFollow2D>();
            _viewCamera=Camera.main;
            if(_viewCamera!=null && _camera==null)
            {
                _cameraImpulse=_viewCamera.GetComponent<CombatCameraImpulse>();
                if(_cameraImpulse==null)_cameraImpulse=_viewCamera.gameObject.AddComponent<CombatCameraImpulse>();
            }
            for (int i=0;i<AudioVoiceCount;i++)
            {
                var source=gameObject.AddComponent<AudioSource>();
                source.playOnAwake=false; source.spatialBlend=0; source.volume=.48f;
                _audioVoices[i]=source; _audioVoiceStartedFrame[i]=-1;
            }
            _tidehookAudio=GetComponent<TidehookAudio>();
            if(_tidehookAudio==null)_tidehookAudio=gameObject.AddComponent<TidehookAudio>();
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
            _attack.ImpactConfirmed+=OnImpact;
            _controller.DashStarted+=OnDash;_health.Damaged+=OnHurt;
        }
        private void OnDisable()
        {
            StopAudioVoices();
            _tidehookAudio?.StopAll();
            _weaponTrail?.Clear();
            _dashTrail?.Clear();
            if(_attack!=null){_attack.ActiveWindowOpened-=OnSwing;_attack.DamageConfirmed-=OnHit;_attack.ImpactConfirmed-=OnImpact;}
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
        private void OnDestroy()
        {
            foreach(var source in _audioVoices) if(source!=null) Destroy(source);
            if(_root!=null)Destroy(_root);
        }
        private void Update()
        {
            if(_controller.IsDashing && !ReducedMotion && Time.time>=_ghostAt && _hero!=null)
            {
                _ghostAt=Time.time+.075f;
                SpawnPixel("dash_dust",transform.position,.18f,-2);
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
                    var travel = 1f - (1f-progress)*(1f-progress);
                    if (v.nativeLifeSteal)
                    {
                        // The upstream orbs already travel 103 pixels from wound to caster.
                        // Register that baked trip to the two live anchors without resizing the art.
                        end += new Vector3((v.renderer.flipX ? -103f : 103f) / 48f, 4f / 48f);
                        travel = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.36f, 1.3f, v.age));
                    }
                    var p=Vector3.Lerp(v.start,end,travel);
                    p.x=Mathf.Round(p.x*48)/48; p.y=Mathf.Round(p.y*48)/48; v.renderer.transform.position=p;
                }
                if(v.frames!=null && v.frames.Length>0)v.renderer.sprite=v.frames[Mathf.Min(v.frames.Length-1,(int)(v.age*v.frameRate))];
            }
            foreach(var number in _numbers)if(number.live){number.age+=Time.deltaTime;if(number.age>=.7f)number.live=false;}
            if(_shadow!=null && _hero!=null)_shadow.sortingOrder=_hero.sortingOrder-4;
        }
        private void OnHit(Health target,Vector2 point,float amount)
        {
            int order=20+(_hero!=null?Mathf.RoundToInt((_hero.transform.position.y-point.y)*100):0);
            SpawnPixel("impact",point+Vector2.up*.65f,.22f,order);
            if(amount>=4)
            {
                var blood=SpawnPixel("blood_hit",point+Vector2.up*.55f,.24f,order-1);
                if(blood!=null) blood.renderer.flipX=_attack.AttackDirection.x<0;
            }
            ShowDamageNumber(point,amount);
        }
        private void OnImpact(float weight)
        {
            Shake(Mathf.Lerp(.025f,.095f,weight));
            Play(Profile.impactSound,Mathf.Lerp(1.15f,.82f,weight));
        }
        private void OnDash()
        {
            _ghostAt=Time.time;
            Spawn(PixelVfxLibrary.Directional("dash",_controller.Facing),transform.position+Vector3.up*.35f,.21f);
            Play(Profile.dashSound,1);
        }
        private void OnHurt(int amount)
        {
            SpawnPixel("hurt",transform.position+Vector3.up,.22f);
            Shake(.065f);
            Play(Profile.impactSound,.65f);
        }
        private void Play(AudioClip clip,float pitch)
        {
            if(clip==null || !isActiveAndEnabled)return;
            int index=-1;
            for(int i=0;i<AudioVoiceCount;i++)
            {
                var candidate=_audioVoices[i];
                // Reserve new voices for the entire frame: swing and impact can
                // arrive before the audio device starts rendering either clip.
                if(candidate!=null && !candidate.isPlaying && _audioVoiceStartedFrame[i]!=Time.frameCount)
                { index=i; break; }
            }
            if(index<0)
            {
                // Bounded overload policy: only replace the oldest owned voice.
                for(int i=0;i<AudioVoiceCount;i++)
                    if(_audioVoices[i]!=null && (index<0 || _audioVoiceOrder[i]<_audioVoiceOrder[index])) index=i;
            }
            if(index<0)return;
            var source=_audioVoices[index]; source.Stop();
            source.clip=clip; source.pitch=pitch; source.volume=.48f*PresentationSettings.EffectsVolume;
            _audioVoiceOrder[index]=++_audioSequence; _audioVoiceStartedFrame[index]=Time.frameCount;
            source.Play();
        }
        private void StopAudioVoices()
        {
            for(int i=0;i<AudioVoiceCount;i++)
            {
                if(_audioVoices[i]!=null) { _audioVoices[i].Stop(); _audioVoices[i].clip=null; }
                _audioVoiceStartedFrame[i]=-1;
            }
        }
        public bool PlayLibraryEffect(string name, Vector2 position, float duration = .65f)
        {
            var frames = PixelVfxLibrary.Load(name);
            if (frames == null) return false;
            var visual = Spawn(frames, position, duration, 24);
            var reviewed = ReviewedBlessingClips.Get(name);
            if (reviewed != null) visual.frameRate = reviewed.fps * reviewed.duration / duration;
            return true;
        }
        public void ShowDamageNumber(Vector2 point,float amount)
        {
            var number=_numbers[_nextNumber++%_numbers.Length]; number.position=point+Vector2.up*1.55f;
            number.amount=amount; number.age=0; number.live=true;
        }
        public bool PlayLibraryEffectTrail(string name,Vector2 from,Vector2 to,float duration,Transform destination=null)
        {
            var frames=PixelVfxLibrary.Load(name); if(frames==null)return false;
            var visual=Spawn(frames,from,duration,24);
            var reviewed = ReviewedBlessingClips.Get(name);
            if (reviewed != null)
            {
                visual.frameRate = reviewed.fps * reviewed.duration / duration;
                visual.nativeLifeSteal = reviewed.name == "life-steal";
                if (visual.nativeLifeSteal) visual.renderer.flipX = from.x < to.x;
            }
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
                var text = GameLocalization.Present(number.amount.ToString("0.#"));
                GUI.Label(new Rect(rect.x+1,rect.y+1,rect.width,rect.height),text,_numberStyle);
                _numberStyle.normal.textColor=number.amount>=4?new Color(.95f,.78f,.47f,alpha):new Color(.85f,.82f,.75f,alpha);
                GUI.Label(rect,text,_numberStyle);
            }
            GUI.matrix=oldMatrix;
        }
        private void OnSwing()
        {
            _tidehookAudio?.PlayAttack(_attack.ComboIndex,_attack.IsSkill,_attack.ReleasedCharge);
            var direction=_attack.AttackDirection;
            bool tracked=_weaponTrail!=null && _weaponTrail.isActiveAndEnabled && _weaponTrail.CanTrackCurrentSprite;
            // Rend has a forward fan and three short ground cuts, supplied by ProstheticStrikeEffects.
            // Do not give it Q's circular ground explosion, which promises the wrong hit shape.
            if (_attack.IsProstheticSkill)
            {
                Play(Profile.swingSound,1.1f);
                return;
            }
            if (_attack.IsSkill)
            {
                if(tracked)_weaponTrail.QueueGroundImpact(SpawnTrackedSkillImpact);
                else SpawnTrackedSkillImpact((Vector2)transform.position+direction*_attack.CurrentMove.reach);
                Play(Profile.skillSound,Mathf.Lerp(.95f,.75f,_attack.ReleasedCharge));
                return;
            }
            int combo=_attack.ComboIndex;
            bool heavy=combo==2;
            if(!tracked && !_attack.IsWhirlFinisher)
            {
                var center=(Vector2)transform.position+Vector2.up*.8f+direction*.55f;
                Spawn(PixelVfxLibrary.Directional("slash_"+(combo+1),direction),center,heavy?.29f:.23f,18);
            }
            if(heavy)
            {
                if(tracked)_weaponTrail.QueueGroundImpact(point=>SpawnPixel("dust",point+Vector3.up*.25f,.26f,2));
                else SpawnPixel("dust",(Vector2)transform.position+direction*_attack.CurrentMove.reach,.26f,2);
            }
            Play(Profile.swingSound,heavy?.8f:combo==1?1.15f:1f);
        }
        private void SpawnTrackedSkillImpact(Vector3 point)
        {
            SpawnPixel("skill",point+Vector3.up*(13f/48),.4f,18);
            SpawnPixel("dust",point+Vector3.up*.25f,.28f,2);
        }
        private Visual SpawnPixel(string name,Vector3 position,float duration,int order=2)
            => Spawn(PixelVfxLibrary.Load(name),position,duration,order);
        private Visual Spawn(Sprite[] frames,Vector3 position,float duration,int order=2)
        {
            if(frames==null || frames.Length==0)return null;
            var v=_pool[_next++%_pool.Length];
            v.nativeLifeSteal=false;v.frameRate=frames.Length/duration;
            v.frames=frames;v.age=0;v.duration=duration;v.live=true;v.moving=false;v.destination=null;
            var t=v.renderer.transform;
            position.x=Mathf.Round(position.x*48)/48;position.y=Mathf.Round(position.y*48)/48;
            t.position=position;t.rotation=Quaternion.identity;t.localScale=Vector3.one;
            v.renderer.sprite=frames[0];v.renderer.flipX=false;v.renderer.color=Color.white;
            v.renderer.sortingOrder=(_hero!=null?_hero.sortingOrder:1000)+order;v.renderer.enabled=true;
            return v;
        }
    }
}
