using System;
using UnityEngine;

namespace Whisper.Core
{
    /// <summary>Gameplay thresholds are absolute San values and do not depend on visual accessibility settings.</summary>
    public static class SanGameplayRules
    {
        public const int CollapseRecovery = 20;
        public const float CollapseSeconds = 1.6f;
        public const float AttackDeviationChance = .02f;
        public const float AttackDeviationDegrees = 8f;

        public static float AlertRadiusMultiplier(int san) => san < 75 ? 1.1f : 1f;
        public static int ResourcesAfterCollapse(int amount) => amount <= 0 ? 0 : Math.Max(1, (int)((long)amount * 7 / 10));

        public static Vector2 DeviateAttack(Vector2 direction, int san, double chance, double side)
        {
            if (san <= 0 || san >= 25 || chance >= AttackDeviationChance) return direction;
            var angle = (side < .5 ? -1 : 1) * AttackDeviationDegrees * Mathf.Deg2Rad;
            return new Vector2(direction.x * Mathf.Cos(angle) - direction.y * Mathf.Sin(angle),
                direction.x * Mathf.Sin(angle) + direction.y * Mathf.Cos(angle));
        }
    }
}
