using UnityEngine;

namespace Whisper.Combat
{
    // Optional overrides. Existing enemies already participate through the Enemy layer + Health.
    public sealed class AutoLockTarget : MonoBehaviour
    {
        [SerializeField] private bool ignoreAutoLock;
        [SerializeField] private bool homingEligible = true;
        [SerializeField] private string unitType;

        public bool IgnoreAutoLock { get => ignoreAutoLock; set => ignoreAutoLock = value; }
        public bool HomingEligible { get => homingEligible; set => homingEligible = value; }
        public string UnitType { get => unitType; set => unitType = value; }
    }
}
