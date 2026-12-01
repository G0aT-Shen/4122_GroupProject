using System;
using System.Collections.Generic;
using UnityEngine;
using Whisper.Core;
using Whisper.Enemy;
using Whisper.Player;
using Whisper.Presentation;

namespace Whisper.Blessings
{
    public readonly struct BlessingTrigger
    {
        public readonly string Id;
        public readonly Vector2 Position;
        public readonly Health Target;
        public BlessingTrigger(string id, Vector2 position, Health target = null)
        { Id = id; Position = position; Target = target; }
    }

    public readonly struct BlessedHit
    {
        public readonly float Damage;
        public readonly bool Critical, DashCritical, BackCritical, LowHealth, HighSan, LowSan, Echo;
        public readonly string BurnId;
        public BlessedHit(float damage, bool critical, bool dashCritical, bool backCritical,
            bool lowHealth, bool highSan, bool lowSan, bool echo, string burnId)
        { Damage=damage; Critical=critical; DashCritical=dashCritical; BackCritical=backCritical;
          LowHealth=lowHealth; HighSan=highSan; LowSan=lowSan; Echo=echo; BurnId=burnId; }
    }

    /// <summary>Confirms description-based effects before emitting their presentation events.</summary>
    [RequireComponent(typeof(Health), typeof(SanState), typeof(PlayerController))]
    public sealed class BlessingCombatRuntime : MonoBehaviour
    {
        private sealed class RoomState
        {
            public bool DeathPrevented, ShellUsed, Revealed;
            public int SacrificeStacks;
        }
        [SerializeField, Min(.1f)] private float emberSplashRadius = 2.2f;
        [SerializeField, Min(.1f)] private float stealthThreatRadius = 5f;
        private readonly Dictionary<string, RoomState> _rooms = new(StringComparer.Ordinal);
        private readonly HashSet<string> _owned = new(StringComparer.Ordinal);
        private readonly List<Health> _enemies = new();
        private BlessingService _service;
        private Health _health;
        private SanState _san;
        private PlayerController _player;
        private PlayerAttack _attack;
        private CombatEffects _feedback;
        private RoomState _room;
        private Transform _roomRoot;
        private Health _streakTarget;
        private System.Random _random;
        private int _streak, _kills;
        private float _lastCombat, _forcedHiddenUntil, _defenseUntil, _sunShieldReadyAt;
        private bool _outOfCombatHidden, _criticalStrike, _dashCriticalStrike, _echoStrike, _attackHit;
        public event Action<BlessingTrigger> Triggered;
        public float SunShield { get; private set; }
        public float MawShield { get; private set; }
        public float Shield => SunShield + MawShield;
        public bool NextCriticalReady { get; private set; }
        public bool IsHidden => !_health.IsDead && (_outOfCombatHidden || Time.time < _forcedHiddenUntil);
        public bool DashDefenseActive => Time.time < _defenseUntil;
        public float MovementMultiplier => _outOfCombatHidden ? 1.1f : 1f;
        public int SacrificeStacks => _room?.SacrificeStacks ?? 0;
        public bool RoomRevealed => _room != null && _room.Revealed;
        public bool Has(string id) => _owned.Contains(id);

        private void Awake()
        {
            _health=GetComponent<Health>(); _san=GetComponent<SanState>();
            _player=GetComponent<PlayerController>(); _attack=GetComponent<PlayerAttack>();
            _feedback=GetComponent<CombatEffects>();
            _player.SetBlessingRuntime(this); _attack.SetBlessingRuntime(this);
            foreach(var visual in GetComponentsInChildren<CA01CharacterVisual>()) visual.SetBlessingRuntime(this);
        }
        private void OnEnable()
        {
            _health.DamageResolving+=BeforeDamage; _health.Damaged+=OnHurt;
            _health.Changed+=HealthChanged; _health.DamageDealt+=DamageDealt;
            _player.DashStarted+=Dashed; _attack.AttackEnded+=AttackEnded;
        }
        private void OnDisable()
        {
            _health.DamageResolving-=BeforeDamage; _health.Damaged-=OnHurt;
            _health.Changed-=HealthChanged; _health.DamageDealt-=DamageDealt;
            _player.DashStarted-=Dashed; _attack.AttackEnded-=AttackEnded;
            Unbind();
        }
        public void Bind(BlessingService service, int seed)
        {
            Unbind(); _service=service; _rooms.Clear(); _owned.Clear(); _enemies.Clear();
            _room=null; _roomRoot=null; _random=new System.Random(seed ^ 0x426C6573);
            SunShield=MawShield=0; NextCriticalReady=false; _outOfCombatHidden=false;
            _forcedHiddenUntil=_defenseUntil=_sunShieldReadyAt=0; _streak=_kills=0;
            _streakTarget=null; _lastCombat=Time.time;
            if (_service==null) return;
            foreach(var card in _service.Owned) _owned.Add(card.Id);
            _service.SelectionConfirmed+=Acquired;
        }
        public void Unbind()
        {
            if(_service!=null) _service.SelectionConfirmed-=Acquired;
            _service=null; _owned.Clear(); _room=null; _roomRoot=null; _enemies.Clear();
            SunShield=MawShield=0; NextCriticalReady=false; _outOfCombatHidden=false;
            _forcedHiddenUntil=_defenseUntil=0;
        }
        public void BeginRoom(string nodeId, Transform roomRoot)
        {
            if(!_rooms.TryGetValue(nodeId,out _room)) _rooms.Add(nodeId,_room=new RoomState());
            _roomRoot=roomRoot; _enemies.Clear();
            _streak=0; _streakTarget=null; NextCriticalReady=false;
            _outOfCombatHidden=false; _forcedHiddenUntil=_defenseUntil=0; _lastCombat=Time.time;
            TryShell();
            if(_room.Revealed) RevealRoom();
        }
        public void RegisterEnemy(Health enemy)
        {
            if(enemy==null || _enemies.Contains(enemy)) return;
            _enemies.Add(enemy);
            if(_room!=null && _room.Revealed && enemy.TryGetComponent<BlessingRevealable>(out var revealable))
                revealable.Reveal();
        }
        public void UnregisterEnemy(Health enemy)
        {
            _enemies.Remove(enemy);
            if (_streakTarget == enemy) { _streakTarget = null; _streak = 0; }
        }
        private void Acquired(BlessingSelection selection)
        { _owned.Add(selection.Definition.Id); TryShell(); }
        private void Emit(string id, Vector2 position, Health target=null)
        { Triggered?.Invoke(new BlessingTrigger(id,position,target)); }
        private Vector2 Center => (Vector2)transform.position+Vector2.up*.85f;
        private void MarkCombat()
        {
            _lastCombat=Time.time; _outOfCombatHidden=false; _forcedHiddenUntil=0;
        }
        private void Update()
        {
            if(_service==null || _room==null || _health.IsDead || Time.deltaTime<=0) return;
            if(!Has("night_veil")) return;
            if(!_outOfCombatHidden)
                foreach(var enemy in _enemies)
                    if(enemy!=null && enemy.isActiveAndEnabled && !enemy.IsDead &&
                        Vector2.Distance(enemy.transform.position,transform.position)<=stealthThreatRadius)
                    { _lastCombat=Time.time; break; }
            if(!_outOfCombatHidden && Time.time-_lastCombat>=3f && !_attack.IsAttacking && !_player.IsDashing)
            { _outOfCombatHidden=true; Emit("night_veil",Center); }
        }
        public void BeginAttack()
        {
            MarkCombat(); _attackHit=false;
            _dashCriticalStrike=Has("night_shadow") && NextCriticalReady;
            NextCriticalReady=false;
            _criticalStrike=_dashCriticalStrike || (Has("night_curtain") && _random.NextDouble()<.08);
            _echoStrike=Has("maw_hunger") && _streak>=3;
            if(_echoStrike) _streak=0;
        }
        private void AttackEnded()
        { if(!_attackHit) { _streak=0; _streakTarget=null; } }
        public BlessedHit ResolveHit(Health target, int baseDamage, bool skill)
        {
            bool lowHealth=Has("sun_reverse_candle") && _health.ExactCurrent<_health.Max*.3f;
            bool highSan=Has("sun_warmth") && _san.Current>=_san.Maximum*.75f;
            bool lowSan=Has("maw_echo") && (long)_san.Current*10<(long)_san.Maximum*3;
            bool behind=false;
            if(_criticalStrike && Has("night_hunter") && target.TryGetComponent<EnemyChaser>(out var chaser))
            {
                var direction=((Vector2)transform.position-(Vector2)target.transform.position).normalized;
                behind=Vector2.Dot(chaser.Facing,direction)<-.5f;
            }
            float bonus=(lowHealth?.5f:0)+(highSan?.1f:0)+(lowSan?.8f:0)+SacrificeStacks*.3f+(_echoStrike?.35f:0);
            float damage=baseDamage*(1+bonus)*(_criticalStrike?2f:1f)*(behind?1.25f:1f);
            string burnId=lowHealth?"sun_reverse_candle":!skill && Has("sun_brand")?"sun_brand":null;
            return new BlessedHit(damage,_criticalStrike,_dashCriticalStrike,behind,lowHealth,highSan,lowSan,_echoStrike,burnId);
        }
        public void ConfirmHit(Health target, Vector2 point, BlessedHit hit)
        {
            _attackHit=true;
            if(Has("maw_hunger"))
            {
                _streak=_streakTarget==target?_streak+1:1; _streakTarget=target;
            }
            point+=Vector2.up*.65f;
            if(hit.BurnId!=null && !target.IsDead && target.isActiveAndEnabled)
            {
                var burn=target.GetComponent<BlessingBurn>();
                if(burn==null) burn=target.gameObject.AddComponent<BlessingBurn>();
                burn.Ignite(_health,hit.BurnId); Emit(hit.BurnId,point,target);
            }
            else if (hit.BurnId == "sun_brand" && target.IsDead) Emit("sun_brand", point, target);
            if(hit.Critical && Has("night_curtain")) Emit("night_curtain",point,target);
            if(hit.DashCritical) Emit("night_shadow",point,target);
            if(hit.BackCritical) Emit("night_hunter",point,target);
            if(hit.LowHealth && target.IsDead) Emit("sun_reverse_candle",point,target);
            if(hit.HighSan) Emit("sun_warmth",point,target);
            if(hit.LowSan) Emit("maw_echo",point,target);
            if(hit.Echo) Emit("maw_hunger",point,target);
            // Sacrifice's persistent weapon sigil represents its confirmed room stacks.
        }
        private void Dashed()
        {
            if(Has("night_shadow")) { NextCriticalReady=true; Emit("night_shadow",Center); }
            if(Has("night_shroud")) { _defenseUntil=Time.time+1.5f; Emit("night_shroud",Center); }
        }
        private void BeforeDamage(DamageRequest request)
        {
            if(_service==null || _room==null) return;
            float amount=request.Amount*(Has("night_shroud") && DashDefenseActive?.6f:1f);
            float sun=Mathf.Min(SunShield,amount); SunShield-=sun; amount-=sun;
            float maw=Mathf.Min(MawShield,amount); MawShield-=maw; amount-=maw;
            request.Absorbed=sun+maw; request.Amount=amount;
            if(amount>=_health.ExactCurrent && Has("night_slumber") && !_room.DeathPrevented)
            {
                _room.DeathPrevented=true; request.Prevented=true;
                _health.GrantInvulnerability(2f); _forcedHiddenUntil=Time.time+2f;
                _outOfCombatHidden=false; _lastCombat=Time.time;
                Emit("night_slumber",Center);
            }
        }
        private void OnHurt(int amount)
        {
            MarkCombat();
            if(_health.IsDead || !Has("sun_ember_shield") || Time.time<_sunShieldReadyAt) return;
            SunShield=10; _sunShieldReadyAt=Time.time+8f; Emit("sun_ember_shield",Center);
        }
        private void HealthChanged(int current, int maximum) => TryShell();
        private void TryShell()
        {
            if(_room==null || _room.ShellUsed || _health.IsDead || !Has("maw_shell") || _health.ExactCurrent>=_health.Max*.5f) return;
            _room.ShellUsed=true; MawShield=15; Emit("maw_shell",Center);
        }
        private void DamageDealt(DamageReport report)
        {
            if(_service==null || report.Target==null) return;
            _lastCombat=Time.time;
            bool grantsRecovery = !report.Target.TryGetComponent<SummonedEnemy>(out _);
            if(grantsRecovery && Has("maw_feast") && _health.HealExact(report.Amount*.05f)>0)
                Emit("maw_feast",(Vector2)report.Target.transform.position+Vector2.up*.65f,report.Target);
            if(!report.Killed) return;
            if(grantsRecovery && Has("maw_tide") && ++_kills%5==0)
            {
                int before=_san.Current; new SanTransactions(_san).BlessingRecovery(3);
                if(_san.Current>before) Emit("maw_tide",Center);
            }
            if(Has("sun_embers") && report.Target.TryGetComponent<BlessingBurn>(out var burning) && burning.IsBurning)
                Splash(report.Target);
        }
        private void Splash(Health dead)
        {
            var position=(Vector2)dead.transform.position;
            Emit("sun_embers",position+Vector2.up*.5f,dead);
            // Snapshot prevents chained deaths/new waves from mutating this iteration.
            var victims=_enemies.ToArray();
            foreach(var target in victims)
            {
                if(target==null || target==dead || target.IsDead || !target.isActiveAndEnabled ||
                    Vector2.Distance(position,target.transform.position)>emberSplashRadius) continue;
                bool blocked=false;
                foreach(var hit in Physics2D.LinecastAll(position,target.transform.position))
                    if(hit.collider!=null && !hit.collider.isTrigger && hit.collider.attachedRigidbody==null)
                    { blocked=true; break; }
                if(blocked) continue;
                var point=(Vector2)target.transform.position;
                if(target.TryApplyDamage(8f,_health,DamageKind.Splash)) _feedback?.ShowDamageNumber(point,8);
            }
        }
        public bool TryActivate(string id)
        {
            if(_service==null || _room==null || _health.IsDead || !_player.ControlsEnabled || _service.PendingOffer!=null) return false;
            return _service.TryActivate(id,ExecuteActive);
        }
        private bool ExecuteActive(BlessingDefinition card)
        {
            switch(card.EffectType)
            {
                case "RevealAndRecover":
                    if(_room.Revealed) return false;
                    _room.Revealed=true; RevealRoom(); new SanTransactions(_san).BlessingRecovery(6); return true;
                case "RoomAttackSacrifice":
                    if(_room.SacrificeStacks>=3) return false;
                    _room.SacrificeStacks++; return true;
                default: return false;
            }
        }
        private void RevealRoom()
        {
            if(_roomRoot==null) return;
            foreach(var marker in _roomRoot.GetComponentsInChildren<BlessingRevealable>(true)) marker.Reveal();
        }
    }
}
