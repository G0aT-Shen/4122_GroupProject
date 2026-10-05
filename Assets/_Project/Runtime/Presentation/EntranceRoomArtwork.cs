using UnityEngine;

namespace Whisper.Presentation
{
    /// <summary>Visual bounds are independent of padded tiles and authored logical collision.</summary>
    public sealed class EntranceRoomArtwork : MonoBehaviour
    {
        public const int WidthPixels = 1648;
        public const int HeightPixels = 1056;
        public const int PixelsPerUnit = 48;
        public Bounds ArtworkBounds => new Bounds(transform.position,
            new Vector3(WidthPixels / (float)PixelsPerUnit, HeightPixels / (float)PixelsPerUnit, 0));

        public void BindPlayer(Transform player)
        {
            foreach (var part in GetComponentsInChildren<EntranceLayerOccluder>()) part.BindPlayer(player);
        }
    }
}
