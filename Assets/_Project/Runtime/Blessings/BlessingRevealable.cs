using UnityEngine;

namespace Whisper.Blessings
{
    /// <summary>Explicit room-art hook; never guesses at or hides arbitrary environment sprites.</summary>
    public sealed class BlessingRevealable : MonoBehaviour
    {
        public enum RevealKind { FogLayer, HiddenEnemy }
        [SerializeField] private RevealKind kind;
        public void Reveal()
        {
            if(kind==RevealKind.FogLayer) { gameObject.SetActive(false); return; }
            gameObject.SetActive(true);
            foreach(var sprite in GetComponentsInChildren<SpriteRenderer>(true)) sprite.enabled=true;
        }
    }
}
