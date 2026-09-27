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
        private bool _dead;
        private float _playbackSpeed=1;
        private float _sourceDuration;
        private string _attackState;
        private static readonly int FacingId=Animator.StringToHash("Facing");
        private static readonly int SpeedId=Animator.StringToHash("Speed");
        private static readonly int DeadId=Animator.StringToHash("Dead");
        private static readonly string[] Actions={"Attack","Attack2","Attack3","Dash","Hit","Death","Interact"};
        private void Awake() { _animator=GetComponent<Animator>(); _renderer=GetComponent<SpriteRenderer>(); }
        private void OnEnable()
        {
            _player=GetComponentInParent<PlayerController>();
            _attack=GetComponentInParent<PlayerAttack>();
            _health=GetComponentInParent<Health>();
            _body=GetComponentInParent<Rigidbody2D>();
            if(_attack!=null) { _attack.Attacked+=OnAttack; _attack.AttackEnded+=Recover; _attack.ActiveWindowOpened+=OnStrike; }
            if(_player!=null) { _player.DashStarted+=OnDash; _player.DashEnded+=Recover; }
            if(_health!=null) { _health.Damaged+=OnDamaged; _health.Died+=PlayDeath; }
        }
        private void OnDisable()
        {
            if(_attack!=null) { _attack.Attacked-=OnAttack; _attack.AttackEnded-=Recover; _attack.ActiveWindowOpened-=OnStrike; }
            if(_player!=null) { _player.DashStarted-=OnDash; _player.DashEnded-=Recover; }
            if(_health!=null) { _health.Damaged-=OnDamaged; _health.Died-=PlayDeath; }
        }
        private void LateUpdate()
        {
            if(_player!=null && !_dead)
            {
                SetLocomotion(_player.Facing,_body!=null ? _body.linearVelocity.magnitude : 0);
                _animator.speed=_player.IsImpactPaused ? 0 : _playbackSpeed;
            }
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
        private void OnAttack()
        {
            SetLocomotion(_attack.AttackDirection,0);
            int step=_attack.IsSkill?2:_attack.ComboIndex;
            string action=step==0?"attack":step==1?"attack2":"attack3";
            _sourceDuration=step==2?8f/14f:.5f;
            // Frame five is the authored strike pose in all three source clips.
            _playbackSpeed=(_sourceDuration*.5f)/Mathf.Max(.01f,_attack.CurrentMove.windup);
            _attackState=action+"_"+DirectionSuffix();
            ClearTriggers(); _animator.speed=_playbackSpeed;
            _animator.Play(_attackState,0,0);
        }
        private void OnStrike()
        {
            _playbackSpeed=(_sourceDuration*.5f)/Mathf.Max(.01f,_attack.CurrentMove.active+_attack.CurrentMove.recovery);
            _animator.speed=_playbackSpeed;
            _animator.Play(_attackState,0,.5f);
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
            if(_dead || (_health!=null && _health.IsDead)) return;
            _playbackSpeed=1; _animator.speed=1; ClearTriggers();
            _animator.Play("idle_"+DirectionSuffix(),0,0);
        }
        private void OnDamaged(int amount)
        {
            if(_health!=null && !_health.IsDead && _health.Current>0)
            { _playbackSpeed=1; _animator.speed=1; ClearTriggers(); _animator.Play("hit_"+DirectionSuffix(),0,0); }
        }
        public void PlayAttack(int comboIndex=0) { Trigger(comboIndex==1?"Attack2":comboIndex==2?"Attack3":"Attack"); }
        public void PlayDash() { Trigger("Dash"); }
        public void PlayHit() { Trigger("Hit"); }
        public void PlayInteract() { Trigger("Interact"); }
        public void PlayDeath()
        {
            if(_dead)return; _dead=true; _playbackSpeed=1; _animator.speed=1;
            ClearTriggers(); _animator.SetBool(DeadId,true); _animator.SetTrigger("Death");
        }
        private void Trigger(string name) { if(!_dead)_animator.SetTrigger(name); }
        public void ResetPreview()
        {
            _dead=false; _playbackSpeed=1; _animator.speed=1;
            _animator.Rebind(); _animator.Update(0); _renderer.flipX=false;
        }
    }
}
