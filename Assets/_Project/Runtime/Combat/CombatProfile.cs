using System;
using UnityEngine;

namespace Whisper.Combat
{
    [Serializable]
    public sealed class CombatMove
    {
        public string label;
        [Min(1)] public int damage = 2;
        [Min(.01f)] public float windup = .16f;
        [Min(.01f)] public float active = .12f;
        [Min(.01f)] public float recovery = .22f;
        [Min(.1f)] public float reach = 1.05f;
        [Min(.1f)] public float radius = .85f;
        [Min(0)] public float knockback = 4f;
        [Min(0)] public float stagger = .2f;
        public float Duration => windup + active + recovery;
    }

    [CreateAssetMenu(menuName = "Whisper/Combat Profile")]
    public sealed class CombatProfile : ScriptableObject
    {
        public CombatMove[] combo = {
            new CombatMove { label="Hook", damage=2 },
            new CombatMove { label="Backhand", damage=2, windup=.17f, active=.13f, recovery=.2f, reach=1.1f, radius=.95f },
            new CombatMove { label="Breaker", damage=4, windup=.24f, active=.14f, recovery=.24f, reach=1.2f, radius=1.05f, knockback=7f, stagger=.38f }
        };
        public CombatMove skill = new CombatMove { label="Brass Breaker", damage=6, windup=.23f, active=.16f, recovery=.3f, reach=.65f, radius=2.1f, knockback=9f, stagger=.5f };
        [Min(.05f)] public float inputBuffer = .3f;
        [Min(0)] public float comboGrace = .18f;
        [Min(0)] public float skillCooldown = 3f;
        [Min(.05f)] public float dashDuration = .22f;
        [Min(0)] public float dashDistance = 2.8f;
        [Min(0)] public float dashCooldown = .75f;
        [Min(0)] public float dashInvulnerability = .18f;
        [Min(0)] public float hurtInvulnerability = .45f;
        [Min(0)] public float hurtStun = .18f;
        [Range(0,1)] public float attackMoveMultiplier = .2f;
        public Sprite[] slashFrames;
        public Sprite[] impactFrames;
        public Sprite[] skillFrames;
        public Sprite[] dustFrames;
        public AudioClip swingSound, impactSound, dashSound, skillSound;
    }
}
