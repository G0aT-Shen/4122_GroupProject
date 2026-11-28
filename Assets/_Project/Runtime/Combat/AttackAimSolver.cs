using System;
using System.Collections.Generic;
using UnityEngine;
using Whisper.Core;

namespace Whisper.Combat
{
    public readonly struct AttackAim
    {
        public readonly Vector2 Direction;
        public readonly Health Target;
        public AttackAim(Vector2 direction, Health target) { Direction = direction; Target = target; }
    }

    public sealed class AttackAimSolver
    {
        private readonly List<Collider2D> _candidates = new(32);
        private readonly HashSet<Health> _seen = new();
        private readonly Func<Vector2, bool> _blocked;

        public AttackAimSolver(Func<Vector2, bool> blocked) => _blocked = blocked;

        public AttackAim Resolve(Vector2 origin, Vector2 baseline, Health owner, LayerMask enemies,
            WeaponAimProfile profile, AimAssistSettings settings, Health current, bool cursorOverride = false,
            bool cursorSoftLock = false)
        {
            baseline = baseline.sqrMagnitude > .0001f ? baseline.normalized : Vector2.right;
            if (profile == null || settings == null || !settings.enabled || !profile.autoLock ||
                profile.manualAiming || cursorOverride || profile.range <= 0)
                return new AttackAim(baseline, null);

            _seen.Clear();
            var arc = cursorSoftLock ? Mathf.Min(profile.arc, settings.mouseArc) : profile.arc;
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = enemies, useTriggers = false };
            Physics2D.OverlapCircle(origin, profile.range, filter, _candidates);
            Health best = null;
            float bestScore = float.NegativeInfinity, currentScore = float.NegativeInfinity;
            foreach (var collider in _candidates)
            {
                var target = collider.GetComponentInParent<Health>();
                if (target == null || target == owner || !target.isActiveAndEnabled || target.IsDead || !_seen.Add(target)) continue;
                var flags = target.GetComponent<AutoLockTarget>();
                if (flags != null && (flags.IgnoreAutoLock || !flags.HomingEligible ||
                    (profile.ignoreUnitTypes != null && Array.IndexOf(profile.ignoreUnitTypes, flags.UnitType) >= 0))) continue;
                var offset = (Vector2)target.transform.position - origin;
                var distance = offset.magnitude;
                var angle = distance > .0001f ? Vector2.Angle(baseline, offset) : 0;
                if (distance > profile.range || angle > arc || (_blocked != null && _blocked(target.transform.position))) continue;
                var score = settings.distanceWeight * (1 - Mathf.Clamp01(distance / profile.range)) +
                    settings.angleWeight * (1 - Mathf.Clamp01(angle / Mathf.Max(1, arc))) +
                    (target == current ? settings.currentTargetBonus : 0) -
                    (target.IsInvulnerable ? settings.invulnerablePenalty : 0);
                if (target == current) currentScore = score;
                if (score > bestScore || (score == bestScore && (best == null ||
                    target.GetEntityId().GetHashCode() < best.GetEntityId().GetHashCode())))
                { best = target; bestScore = score; }
            }

            // Only a current target encountered in the valid candidate set can be retained.
            if (best != null && best != current && !float.IsNegativeInfinity(currentScore) &&
                bestScore <= currentScore + settings.hysteresisMargin) best = current;
            if (best == null) return new AttackAim(baseline, null);
            var direction = (Vector2)best.transform.position - origin;
            return new AttackAim(direction.sqrMagnitude > .0001f ? direction.normalized : baseline, best);
        }
    }
}
