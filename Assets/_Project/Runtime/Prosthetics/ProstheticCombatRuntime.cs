using UnityEngine;
using Whisper.Combat;
using Whisper.Core;
using Whisper.Player;
using Whisper.Presentation;

namespace Whisper.Prosthetics
{
    /// <summary>Equipped loadout only. Persistent unlocks and San maximum costs belong to the campaign.</summary>
    [RequireComponent(typeof(Health), typeof(SanState), typeof(PlayerAttack))]
    public sealed class ProstheticCombatRuntime : MonoBehaviour
    {
        public const float RendCooldown = 6f;
        private Health _health;
        private SanState _san;
        private PlayerAttack _attack;
        private PlayerController _controller;
        public int ArmLevel { get; private set; }
        public int LegLevel { get; private set; }
        public int HeartLevel { get; private set; }
        public float NormalDamageMultiplier => ArmLevel >= 1 ? 1.15f : 1f;
        public float DashCooldownMultiplier => LegLevel >= 1 ? .85f : 1f;
        public float AdditionalDashInvulnerability => LegLevel >= 2 ? .2f : 0f;
        public bool FasterSecondDash => LegLevel >= 3;
        public bool HasRend => ArmLevel >= 2;
        public bool HasWhirlFinisher => ArmLevel >= 3;
        // The frozen threshold is an absolute 25 San, independent of the equipped maximum.
        public float NormalAttackSpeedMultiplier => HeartLevel >= 3 && _san != null && _san.Current < 25 ? 1.15f : 1f;

        private void Awake()
        {
            _health = GetComponent<Health>(); _san = GetComponent<SanState>();
            _attack = GetComponent<PlayerAttack>(); _controller = GetComponent<PlayerController>();
            _attack.SetProstheticRuntime(this); _controller.SetProstheticRuntime(this);
            if (GetComponent<ProstheticStrikeEffects>() == null) gameObject.AddComponent<ProstheticStrikeEffects>();
        }

        public void Bind(int armLevel, int legLevel, int heartLevel)
        {
            ArmLevel = Mathf.Clamp(armLevel, 0, 3);
            LegLevel = Mathf.Clamp(legLevel, 0, 3);
            HeartLevel = Mathf.Clamp(heartLevel, 0, 3);
            _health.SetMaximumMultiplier(HeartLevel >= 1 ? 1.2f : 1f);
            _san.SetEnvironmentLossMultiplier(HeartLevel >= 2 ? .8f : 1f);
        }

        public void Unbind()
        {
            ArmLevel = LegLevel = HeartLevel = 0;
            if (_attack != null) _attack.CancelAttack();
            if (_health != null) _health.SetMaximumMultiplier(1f);
            if (_san != null) _san.SetEnvironmentLossMultiplier(1f);
        }

        private void OnDisable() => Unbind();

        public CombatMove CreateRendMove(CombatProfile profile)
        {
            // GDD freezes the forward fan and 6 s cooldown, but not damage/timing/range.
            // This first implementation borrows the third normal strike's values and a 110-degree fan.
            // It is an additional C / LB skill; the approved Q charge retains its own move and 3 s cooldown.
            var basis = profile.combo[profile.combo.Length - 1];
            return new CombatMove
            {
                label = "Prosthetic Rend", aim = basis.aim, damage = basis.damage,
                windup = basis.windup, active = basis.active, recovery = basis.recovery,
                reach = basis.reach, radius = basis.radius, shape = MeleeShape.Arc, arcDegrees = 110,
                knockback = basis.knockback, stagger = basis.stagger, pull = false,
                dashCancelAfter = basis.dashCancelAfter, chainAfter = basis.chainAfter,
                moveMultiplier = basis.moveMultiplier, lungeDistance = basis.lungeDistance, hitStop = basis.hitStop
            };
        }
    }
}
