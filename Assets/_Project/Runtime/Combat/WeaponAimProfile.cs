using System;
using UnityEngine;

namespace Whisper.Combat
{
    [Serializable]
    public sealed class WeaponAimProfile
    {
        public bool autoLock = true;
        [Min(0)] public float range = 2.1f;
        // Maximum deviation on EACH side, independent of the damage fan's total width.
        [Range(0, 360)] public float arc = 90;
        public bool manualAiming;
        // Use the cursor as the center of the soft-lock cone for mouse and keyboard.
        public bool useMouseDirection;
        public string[] ignoreUnitTypes = Array.Empty<string>();
        public bool snapOnFire = true;
        public bool snapOnCharge;
        [Min(0)] public float turnSpeed = 720;
    }

    [Serializable]
    public sealed class AimAssistSettings
    {
        public bool enabled = true;
        public bool attackAtCursor;
        public bool dashAtCursor;
        [Range(0, 180)] public float mouseArc = 35;
        // INFERRED: tunable priorities, not recovered Hades engine constants.
        [Min(0)] public float distanceWeight = .6f;
        [Min(0)] public float angleWeight = .3f;
        [Min(0)] public float currentTargetBonus = .15f;
        [Min(0)] public float invulnerablePenalty = .5f;
        [Min(0)] public float hysteresisMargin = .1f;
    }
}
