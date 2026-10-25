using UnityEngine;

namespace Whisper.Presentation
{
    /// <summary>Native room bounds and per-object character occlusion for the expansion environments.</summary>
    public sealed class ExpansionRoomArtwork : MonoBehaviour
    {
        [SerializeField] private Vector2 canvasPixels;
        public Bounds ArtworkBounds => new(transform.position, new Vector3(canvasPixels.x / 48f, canvasPixels.y / 48f, 0));
        public void Configure(Vector2 pixels) => canvasPixels = pixels;
        public static bool KeepOpaque(string roomType, string piece) =>
            roomType == "rest" && (piece == "stone_basin" || piece == "lamp_table");

        public void BindPlayer(Transform player, string roomType = null)
        {
            foreach (var occluder in GetComponentsInChildren<EntranceLayerOccluder>())
            {
                occluder.SetFadeEnabled(!KeepOpaque(roomType, occluder.name));
                occluder.BindPlayer(player);
            }
        }
    }
}
