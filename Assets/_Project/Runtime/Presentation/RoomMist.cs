using UnityEngine;
using Whisper.Blessings;

namespace Whisper.Presentation
{
    /// <summary>PixelFX fog above the room; reveal and UI visibility remain with their owners.</summary>
    public sealed class RoomMist : MonoBehaviour
    {
        public static void Create(Transform room, Bounds bounds)
        {
            var layer = new GameObject("Room-wide combat mist");
            layer.transform.SetParent(room,false); layer.transform.position=bounds.center;
            layer.AddComponent<BlessingRevealable>().Configure(BlessingRevealable.RevealKind.FogLayer);
            var renderer=layer.AddComponent<SpriteRenderer>(); renderer.sortingOrder=3000;
            layer.AddComponent<PixelFxSprite>().Bind("room_mist",8);
            renderer.color=new Color(1,1,1,.32f);
            if (renderer.sprite!=null) layer.transform.localScale=new Vector3(bounds.size.x/renderer.sprite.bounds.size.x,
                bounds.size.y/renderer.sprite.bounds.size.y,1);
            layer.AddComponent<RoomMist>();
        }
    }
}
