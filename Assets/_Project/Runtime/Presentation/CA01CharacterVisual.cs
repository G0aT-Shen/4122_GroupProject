using UnityEngine;
using Whisper.Core;
using Whisper.Player;

namespace Whisper.Presentation
{
    [RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
    public sealed class CA01CharacterVisual : MonoBehaviour
    {
        private Animator _animator;
        private SpriteRenderer _renderer;
        private PlayerController _player;
        private PlayerAttack _attack;
        private Health _health;
        private Rigidbody2D _body;
        private Whisper.Blessings.BlessingCombatRuntime _blessings;
        public void SetBlessingRuntime(Whisper.Blessings.BlessingCombatRuntime runtime) => _blessings=runtime;
        private bool _dead;
        private float _playbackSpeed=1;
        private float _attackStart;
        private string _attackState;
        private Vector3 _restPosition;
        private Vector2 _strikeOffset;
        private float _hurtTintUntil;
        private static readonly int FacingId=Animator.StringToHash("Facing");
        private static readonly int SpeedId=Animator.StringToHash("Speed");
        private static readonly int DeadId=Animator.StringToHash("Dead");
        private const float ChargePoseTime=.375f;
        private static readonly string[] Actions={"Attack","Attack2","Attack3","Dash","Hit","Death","Interact"};
        private void Awake()
        {
            _animator=GetComponent<Animator>(); _renderer=GetComponent<SpriteRenderer>(); _restPosition=transform.localPosition;
            var readableMaterial=Resources.Load<Material>("Presentation/player_readable");
            if(readableMaterial!=null) _renderer.sharedMaterial=readableMaterial;
            if(GetComponent<CA01VideoMotionTrial>()==null) gameObject.AddComponent<CA01VideoMotionTrial>();
        }
        private void OnEnable()
        {
            _player=GetComponentInParent<PlayerController>();
            _attack=GetComponentInParent<PlayerAttack>();
            _health=GetComponentInParent<Health>();
            _body=GetComponentInParent<Rigidbody2D>();
            if(_attack!=null) { _attack.Attacked+=OnAttack; _attack.AttackEnded+=Recover; _attack.ActiveWindowOpened+=OnStrike; _attack.ChargeStarted+=OnCharge; }
            if(_player!=null) { _player.DashStarted+=OnDash; _player.DashEnded+=Recover; }
            if(_health!=null) { _health.Damaged+=OnDamaged; _health.Died+=PlayDeath; }
        }
        private void OnDisable()
        {
            if(_attack!=null) { _attack.Attacked-=OnAttack; _attack.AttackEnded-=Recover; _attack.ActiveWindowOpened-=OnStrike; _attack.ChargeStarted-=OnCharge; }
            if(_player!=null) { _player.DashStarted-=OnDash; _player.DashEnded-=Recover; }
            if(_health!=null) { _health.Damaged-=OnDamaged; _health.Died-=PlayDeath; }
            transform.localPosition=_restPosition; _renderer.color=Color.white; _strikeOffset=Vector2.zero;
        }
        private void LateUpdate()
        {
            if(_player!=null && !_dead)
            {
                var speed=_body!=null ? _body.linearVelocity.magnitude : 0;
                // The authored controller switches to run at six; gameplay top speed is five.
                SetLocomotion(_player.Facing,speed>=_player.MoveSpeed*.72f ? speed*1.45f : speed);
                if (_attack != null && _attack.IsAttacking)
                {
                    _animator.speed=0;
                    if (_attack.IsCharging)
                    {
                        _animator.Play("attack3_" + DirectionSuffix(), 0, ChargePoseTime);
                        _animator.Update(0);
                    }
                    else if (!_player.IsImpactPaused) SampleAttack();
                }
                else _animator.speed=_player.IsImpactPaused ? 0 : _playbackSpeed;
            }
            if(_player==null || !_player.IsImpactPaused)
                _strikeOffset=Vector2.MoveTowards(_strikeOffset,Vector2.zero,Time.deltaTime*1.5f);
            var offset=CombatEffects.ReducedMotion ? Vector2.zero : _strikeOffset;
            transform.localPosition=_restPosition+new Vector3(Mathf.Round(offset.x*48)/48,Mathf.Round(offset.y*48)/48,0);
            var color=Time.time<_hurtTintUntil ? new Color(1,.62f,.48f) : Color.white;
            if(_blessings!=null && _blessings.IsHidden)
            { color.r*=.65f; color.g*=.88f; color.a=.42f; }
            _renderer.color=color;
            if(_health!=null && _health.IsDead && !_dead) PlayDeath();
        }
        public void SetLocomotion(Vector2 facing,float speed)
        {
            if(_dead)return;
            int direction=Mathf.Abs(facing.x)>Mathf.Abs(facing.y)?2:facing.y>0?1:0;
            _animator.SetInteger(FacingId,direction); _animator.SetFloat(SpeedId,Mathf.Max(0,speed));
            _renderer.flipX=direction==2 && facing.x<0;
        }
        private string DirectionSuffix() => _animator.GetInteger(FacingId)==2 ? "s" : _animator.GetInteger(FacingId)==1 ? "b" : "f";
        private void ClearTriggers() { foreach(var action in Actions)_animator.ResetTrigger(action); }
        private void OnCharge()
        {
            SetLocomotion(_player.Facing,0);
            ClearTriggers(); _playbackSpeed=0; _animator.speed=0;
            _animator.Play("attack3_"+DirectionSuffix(),0,ChargePoseTime);
            _animator.Update(0);
        }
        private void OnAttack()
        {
            SetLocomotion(_attack.CurrentMove.aim.snapOnFire ? _attack.AttackDirection : _player.Facing,0);
            int step=_attack.IsSkill?2:_attack.ComboIndex;
            string action=step==0?"attack":step==1?"attack2":"attack3";
            // Tide-hook frame seven (index six) lands halfway through each clip.
            _attackStart=_attack.IsSkill && _attack.ReleasedCharge>0 ? ChargePoseTime : 0;
            _attackState=action+"_"+DirectionSuffix();
            _strikeOffset=-_attack.AttackDirection*.10f;
            ClearTriggers(); _animator.speed=0;
            _animator.Play(_attackState,0,_attackStart);
            _animator.Update(0);
        }
        private void OnStrike()
        {
            if(string.IsNullOrEmpty(_attackState))return;
            _strikeOffset=_attack.AttackDirection*(_attack.IsSkill || _attack.ComboIndex==2 ? .26f : .18f);
            _animator.speed=0;
            _animator.Play(_attackState,0,.5f);
            _animator.Update(0);
        }
        private void SampleAttack()
        {
            var move=_attack.CurrentMove;
            if (!move.aim.snapOnFire)
            {
                int step = _attack.IsSkill ? 2 : _attack.ComboIndex;
                _attackState = (step == 0 ? "attack" : step == 1 ? "attack2" : "attack3") + "_" + DirectionSuffix();
            }
            var t=_attack.Elapsed;
            var normalized=t<move.windup ? Mathf.Lerp(_attackStart,.5f,t/move.windup) :
                t<move.windup+move.active ? Mathf.Lerp(.5f,.67f,(t-move.windup)/move.active) :
                Mathf.Lerp(.67f,.99f,(t-move.windup-move.active)/move.recovery);
            _animator.Play(_attackState,0,normalized);
            _animator.Update(0);
        }
        private void OnDash()
        {
            SetLocomotion(_player.Facing,0);
            _playbackSpeed=.3f/_attack.Profile.dashDuration;
            ClearTriggers(); _animator.speed=_playbackSpeed;
            _animator.Play("dash_"+DirectionSuffix(),0,0);
        }
        private void Recover()
        {
            if(_dead || (_health!=null && _health.IsDead) || (_attack!=null && _attack.IsAttacking) || (_player!=null && _player.IsDashing)) return;
            _playbackSpeed=1; _animator.speed=1; ClearTriggers();
            _strikeOffset=Vector2.zero;
            _animator.Play("idle_"+DirectionSuffix(),0,0);
        }
        private void OnDamaged(int amount)
        {
            _hurtTintUntil=Time.time+.16f;
            if(_health!=null && !_health.IsDead && _health.Current>0)
            { _playbackSpeed=1; _animator.speed=1; ClearTriggers(); _animator.Play("hit_"+DirectionSuffix(),0,0); }
        }
        public void PlayAttack(int comboIndex=0) { Trigger(comboIndex==1?"Attack2":comboIndex==2?"Attack3":"Attack"); }
        public void PlayDash() { Trigger("Dash"); }
        public void PlayHit() { Trigger("Hit"); }
        public void PlayInteract() { Trigger("Interact"); GetComponent<CA01VideoMotionTrial>()?.PlayInteract(); }
        public void PlayDeath()
        {
            if(_dead)return; _dead=true; _playbackSpeed=1; _animator.speed=1;
            ClearTriggers(); _animator.SetBool(DeadId,true); _animator.SetTrigger("Death");
        }
        private void Trigger(string name) { if(!_dead)_animator.SetTrigger(name); }
        public void ResetPreview()
        {
            GetComponent<CA01VideoMotionTrial>()?.ResetPreview();
            _dead=false; _playbackSpeed=1; _animator.speed=1;
            _strikeOffset=Vector2.zero; _hurtTintUntil=0; transform.localPosition=_restPosition; _renderer.color=Color.white;
            _animator.Rebind(); _animator.Update(0); _renderer.flipX=false;
        }
    }
}
