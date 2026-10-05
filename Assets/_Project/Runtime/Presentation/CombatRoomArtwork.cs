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
        public bool ExitOpen => _campaign != null && _campaign.RoomCleared;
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
            exitGate.sprite = gateClosed;
        }

        private void LateUpdate()
        {
            if (exitGate == null || _campaign == null) return;
            var next = ExitOpen ? gateOpen : gateClosed;
            if (exitGate.sprite != next) exitGate.sprite = next;
        }
    }
}
