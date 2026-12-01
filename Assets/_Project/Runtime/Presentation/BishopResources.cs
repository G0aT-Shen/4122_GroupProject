using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Whisper.Levels;

namespace Whisper.Presentation
{
    /// <summary>Keep frames while an encounter exists, including a room parked during San recovery.</summary>
    public static class BishopResources
    {
        private static readonly HashSet<DrownedPortBoss> Owners = new();
        private static bool _needsUnload;
        public static int OwnerCount => Owners.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { Owners.Clear(); _needsUnload = false; }

        public static void Retain(DrownedPortBoss boss) => Owners.Add(boss);

        public static void Release(DrownedPortBoss boss)
        {
            if (!Owners.Remove(boss) || Owners.Count != 0) return;
            BishopAttackFrames.Release();
            BishopP2AttackFrames.Release();
            BishopP3AttackFrames.Release();
            BishopMovementFrames.Release();
            _needsUnload = true;
        }

        public static IEnumerator UnloadAfterRoomChange()
        {
            // Destroy is deferred; let renderers/effects and their owner references disappear first.
            yield return null;
            yield return null;
            if (!_needsUnload || Owners.Count != 0) yield break;
            _needsUnload = false;
            yield return Resources.UnloadUnusedAssets();
        }
    }
}
