using System;
using UnityEngine;

namespace Whisper.Combat
{
    public enum MeleeShape { Circle, Arc }
    [Serializable]
    public sealed class CombatMove
    {
        public string label;
        public WeaponAimProfile aim = new();
        [Min(1)] public int damage = 2;
        [Min(.01f)] public float windup = .085f;
        [Min(.01f)] public float active = .085f;
        [Min(.01f)] public float recovery = .15f;
        [Min(.1f)] public float reach = 1.05f;
        [Min(.1f)] public float radius = .85f;
        [Min(0)] public float knockback = 4f;
        [Min(0)] public float stagger = .2f;
        public MeleeShape shape = MeleeShape.Arc;
        [Range(20, 180)] public float arcDegrees = 140;
        public bool pull;
        [Min(0)] public float dashCancelAfter = .045f;
        [Min(0)] public float chainAfter = .225f;
        [Range(0, 1)] public float moveMultiplier = .65f;
        [Min(0)] public float lungeDistance = .16f;
        [Range(0, .1f)] public float hitStop = .025f;
        public float Duration => windup + active + recovery;
    }

    [CreateAssetMenu(menuName = "Whisper/Combat Profile")]
    public sealed class CombatProfile : ScriptableObject
    {
        public AimAssistSettings aimAssist = new();
        public CombatMove[] combo = {
            new CombatMove { label="Tide Sweep", damage=2 },
            new CombatMove { label="Hook Return", aim=new WeaponAimProfile { range=2.2f }, damage=2, windup=.10f, active=.095f, recovery=.155f, reach=1.1f, radius=.95f, pull=true, knockback=3f, stagger=.3f, arcDegrees=110, dashCancelAfter=.055f, chainAfter=.245f, lungeDistance=.10f, hitStop=.032f },
            new CombatMove { label="Anchor Fall", aim=new WeaponAimProfile { range=3f, arc=135 }, damage=4, windup=.16f, active=.11f, recovery=.20f, reach=1.2f, radius=1.05f, knockback=7f, stagger=.38f, arcDegrees=85, dashCancelAfter=.11f, chainAfter=.47f, moveMultiplier=.35f, lungeDistance=.24f, hitStop=.05f }
        };
        public CombatMove dashAttack = new CombatMove { label="Rushing Hook", aim=new WeaponAimProfile { range=3.5f, arc=150 }, damage=2, windup=.055f, active=.095f, recovery=.13f, reach=1.1f, radius=.9f, arcDegrees=110, dashCancelAfter=.045f, chainAfter=.22f, lungeDistance=0, hitStop=.025f };
        public CombatMove skill = new CombatMove { label="Tide Anchor", aim=new WeaponAimProfile { range=3.4f, arc=100 }, damage=6, windup=.16f, active=.12f, recovery=.24f, reach=.65f, radius=2.1f, knockback=9f, stagger=.5f, shape=MeleeShape.Circle, dashCancelAfter=.10f, moveMultiplier=.25f, lungeDistance=.12f, hitStop=.055f };
        [Min(.1f)] public float chargeDuration = .65f;
        [Min(1)] public int chargedSkillDamage = 9;
        [Min(1)] public float chargedRadiusMultiplier = 1.25f;
        [Range(0,1)] public float chargeMoveMultiplier = .25f;
        [Min(.05f)] public float inputBuffer = .22f;
        [Min(0)] public float comboGrace = .20f;
        [Min(0)] public float skillCooldown = 3f;
        [Min(1)] public int dashCharges = 2;
        [Min(.05f)] public float dashDuration = .21f;
        [Min(0)] public float dashDistance = 2.8f;
        [Min(0)] public float dashCooldown = .74f;
        [Min(0)] public float dashInvulnerability = .24f;
        [Min(0)] public float hurtInvulnerability = .45f;
        [Min(0)] public float hurtStun = .18f;
        public AudioClip swingSound, impactSound, dashSound, skillSound;
    }
}
