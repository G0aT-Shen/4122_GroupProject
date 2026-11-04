using UnityEngine;
using Whisper.Levels;

namespace Whisper.Presentation
{
    /// <summary>High-density combat visuals keep the original room's physical size.</summary>
    public sealed class CombatRoomArtwork : MonoBehaviour
    {
        public const int WidthPixels = 1920;
        public const int HeightPixels = 1344;
        public const int PixelsPerUnit = 48;
        [SerializeField] private SpriteRenderer exitGate;
        [SerializeField] private Sprite gateClosed, gateOpen;
        private DrownedPortCampaign _campaign;
        private SpriteRenderer _openingGate;
        private Color _gateTint = Color.white;
        public bool ExitOpen => _campaign != null && _campaign.ExitReady;
        public Bounds ArtworkBounds => new Bounds(transform.position,
            new Vector3(WidthPixels / (float)PixelsPerUnit, HeightPixels / (float)PixelsPerUnit, 0));

        public void BindPlayer(Transform player, DrownedPortCampaign campaign)
        {
            _campaign = campaign;
            foreach (var part in GetComponentsInChildren<EntranceLayerOccluder>()) part.BindPlayer(player);
        }

        public void ConfigureGate(SpriteRenderer renderer, Sprite closed, Sprite open)
        {
            exitGate = renderer; gateClosed = closed; gateOpen = open;
            _gateTint = exitGate.color;
            exitGate.sprite = gateClosed;
        }

        private void LateUpdate()
        {
            if (exitGate == null || _campaign == null) return;
            if (_campaign.RoomCleared && !ExitOpen)
            {
                if (_openingGate == null)
                {
                    var owner = new GameObject("Exit opening layer");
                    owner.transform.SetParent(exitGate.transform, false);
                    _openingGate = owner.AddComponent<SpriteRenderer>();
                    _openingGate.sprite = gateOpen;
                    _openingGate.sortingLayerID = exitGate.sortingLayerID;
                    _openingGate.sortingOrder = exitGate.sortingOrder + 1;
                }
                float progress = CombatEffects.ReducedMotion ? 1 : _campaign.EncounterTransition?.UnlockProgress ?? 1;
                exitGate.sprite = gateClosed;
                exitGate.color = new Color(_gateTint.r, _gateTint.g, _gateTint.b, _gateTint.a * (1-progress));
                _openingGate.color = new Color(_gateTint.r, _gateTint.g, _gateTint.b, _gateTint.a * progress);
                _openingGate.enabled = true;
                return;
            }
            if (_openingGate != null) _openingGate.enabled = false;
            exitGate.color = _gateTint;
            var next = ExitOpen ? gateOpen : gateClosed;
            if (exitGate.sprite != next) exitGate.sprite = next;
        }
    }
}
