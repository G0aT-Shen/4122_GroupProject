using UnityEngine;

namespace Whisper.Presentation
{
    /// <summary>PixelFX ripple crests on a gameplay boundary; geometry stays authoritative.</summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class PixelFxLine : MonoBehaviour
    {
        private LineRenderer _line;
        private Sprite[] _frames;
        private Material _material;
        private void Awake()
        {
            _line = GetComponent<LineRenderer>();
            _frames = PixelVfxLibrary.Load("warning_edge");
            var shader = Resources.Load<Shader>("Presentation/PixelFxLine");
            if (shader == null || _frames == null || _frames.Length == 0) { enabled=false; return; }
            _material = new Material(shader) { name="PixelFX warning crests" };
            _material.mainTexture = _frames[0].texture;
            _line.sharedMaterial = _material;
            _line.textureMode = LineTextureMode.Stretch;
            _line.startWidth=Mathf.Max(.075f,_line.startWidth);
            _line.endWidth=Mathf.Max(.075f,_line.endWidth);
        }
        private void LateUpdate()
        {
            if (!_line.enabled || _material == null) return;
            var sprite = _frames[(int)(Time.time * 16) % _frames.Length];
            var rect=sprite.rect; var texture=sprite.texture;
            _material.mainTextureScale = new Vector2(rect.width/texture.width,rect.height/texture.height);
            _material.mainTextureOffset = new Vector2(rect.x/texture.width,rect.y/texture.height);
        }
        private void OnDestroy() { if (_material != null) Destroy(_material); }
    }
}
