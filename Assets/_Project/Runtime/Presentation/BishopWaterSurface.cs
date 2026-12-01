using UnityEngine;
using UnityEngine.Rendering;

namespace Whisper.Presentation
{
    /// <summary>Draws water at its gameplay footprint, with animation driven by the attack's paused clock.</summary>
    [DisallowMultipleComponent]
    public sealed class BishopWaterSurface : MonoBehaviour
    {
        private static readonly int SizeId = Shader.PropertyToID("_Size");
        private static readonly int DirectionId = Shader.PropertyToID("_FlowDirection");
        private static readonly int AgeId = Shader.PropertyToID("_Age");
        private static readonly int DurationId = Shader.PropertyToID("_Duration");
        private static readonly int BellId = Shader.PropertyToID("_Bell");
        private MeshRenderer _renderer;
        private GameObject _surface;
        private Mesh _mesh;
        private Material _material;
        private bool _attempted;
        private readonly Vector3[] _vertices = new Vector3[4];

        public bool IsVisible => _renderer != null && _renderer.enabled;
        public float Age { get; private set; }
        public Rect Footprint { get; private set; }

        public bool ShowTide(Rect footprint, Vector2 direction, int sortingLayer, int sortingOrder)
            => Show(footprint, direction, 5, false, sortingLayer, sortingOrder);

        public bool ShowBell(Vector2 center, float radius, float duration, int sortingLayer, int sortingOrder)
            => Show(new Rect(center - Vector2.one * radius, Vector2.one * (radius * 2)),
                Vector2.up, duration, true, sortingLayer, sortingOrder);

        private bool Show(Rect footprint, Vector2 direction, float duration, bool bell, int sortingLayer, int sortingOrder)
        {
            if (!Prepare()) return false;
            Footprint = footprint;
            transform.position = new Vector3(footprint.center.x, footprint.center.y, transform.position.z);
            // Build from world corners so a scaled parent cannot stretch the advertised danger area.
            float z = transform.position.z;
            _vertices[0] = transform.InverseTransformPoint(new Vector3(footprint.xMin, footprint.yMin, z));
            _vertices[1] = transform.InverseTransformPoint(new Vector3(footprint.xMax, footprint.yMin, z));
            _vertices[2] = transform.InverseTransformPoint(new Vector3(footprint.xMax, footprint.yMax, z));
            _vertices[3] = transform.InverseTransformPoint(new Vector3(footprint.xMin, footprint.yMax, z));
            _mesh.vertices = _vertices;
            _mesh.RecalculateBounds();
            _material.SetVector(SizeId, new Vector4(footprint.width, footprint.height, 0, 0));
            direction = direction.sqrMagnitude > .001f ? direction.normalized : Vector2.up;
            _material.SetVector(DirectionId, new Vector4(direction.x, direction.y, 0, 0));
            _material.SetFloat(DurationId, duration);
            _material.SetFloat(BellId, bell ? 1 : 0);
            _renderer.sortingLayerID = sortingLayer;
            _renderer.sortingOrder = sortingOrder;
            SetAge(0);
            _renderer.enabled = true;
            return true;
        }

        private bool Prepare()
        {
            if (_attempted) return _material != null;
            _attempted = true;
            var shader = Resources.Load<Shader>("Presentation/BishopWater");
            // The caller retains the authored sprite sequence on unsupported graphics devices.
            if (shader == null || !shader.isSupported) return false;
            _material = new Material(shader) { name = "Bishop water surface", hideFlags = HideFlags.DontSave };
            _mesh = new Mesh { name = "Bishop water footprint", hideFlags = HideFlags.DontSave };
            _mesh.vertices = _vertices;
            _mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            _mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            // Keep the mesh on its own child; the parent retains a SpriteRenderer for fallback.
            _surface = new GameObject("Water surface");
            _surface.transform.SetParent(transform, false);
            var filter = _surface.AddComponent<MeshFilter>();
            filter.sharedMesh = _mesh;
            _renderer = _surface.AddComponent<MeshRenderer>();
            _renderer.enabled = false;
            _renderer.sharedMaterial = _material;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.lightProbeUsage = LightProbeUsage.Off;
            _renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return true;
        }

        public void SetAge(float age)
        {
            Age = Mathf.Max(0, age);
            if (_material != null) _material.SetFloat(AgeId, Age);
        }

        public void Hide()
        {
            if (_renderer != null) _renderer.enabled = false;
        }

        private void OnDisable() => Hide();
        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
            if (_mesh != null) Destroy(_mesh);
            if (_surface != null) Destroy(_surface);
        }
    }
}
