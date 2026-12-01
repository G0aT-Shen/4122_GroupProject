using UnityEngine;

namespace Whisper.Presentation
{
    /// <summary>Animate an imported PixelFX resource without taking ownership of visibility.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PixelFxSprite : MonoBehaviour
    {
        private SpriteRenderer _renderer;
        private Sprite[] _frames;
        private float _fps=12;
        public void Bind(string name,float fps=12)
        {
            _renderer=GetComponent<SpriteRenderer>(); _frames=PixelVfxLibrary.Load(name); _fps=fps;
            if (_frames!=null && _frames.Length>0) _renderer.sprite=_frames[0];
        }
        private void LateUpdate()
        {
            if (_renderer==null || !_renderer.enabled || _frames==null || _frames.Length==0) return;
            _renderer.sprite=_frames[(int)(Time.time*_fps)%_frames.Length];
        }
    }
}
