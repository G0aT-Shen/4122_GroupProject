using System;
using UnityEngine;
using Whisper.Narrative;

namespace Whisper.Presentation
{
    /// <summary>C12 layered staging only. The furniture transaction is saved before Play.</summary>
    [DefaultExecutionOrder(250)]
    public sealed class HomeAssemblySequence : MonoBehaviour
    {
        [Serializable] public sealed class Settings
        {
            public int version, heroCount, doctorCount;
            public string heroResource, doctorResource;
            public Vector2 doctorOffsetPx, cameraCenterPx;
            public float cameraStartHalfHeight, cameraEndHalfHeight;
        }
        private CampaignNarrativeBridge _bridge;
        private CanvasTransition _motion;
        private Settings _settings;
        private HomeWhitebox _home;
        private bool _interactions;
        private SpriteRenderer _doctor;
        private Sprite _doctorRest;
        private Vector3 _doctorPosition;
        private Sprite[] _doctorFrames, _heroFrames;
        private CA01VideoMotionTrial[] _playerViews;
        private Transform _playerRoot;
        private Rigidbody2D _body;
        private bool _simulated;
        private Vector2 _velocity;
        private float _angularVelocity;
        private Vector3 _playerRest;
        private Camera _camera;
        private Vector3 _cameraPosition;
        private float _cameraSize;
        private Rect _cameraRect;
        private CameraFollow2D _follow;
        private CombatCameraImpulse _impulse;
        private bool _followEnabled, _impulseEnabled;
        private Action _completed;
        public bool Busy { get; private set; }
        public bool ControlsCamera => Busy;
        public bool FirstPlayback { get; private set; }
        public bool DoctorAnimationAvailable => _doctorFrames != null && _doctorFrames.Length == 121;
        public bool HeroAnimationAvailable => _heroFrames != null && _heroFrames.Length == 8;

        public void Initialize(CampaignNarrativeBridge bridge)
        {
            _bridge = bridge; _motion = gameObject.AddComponent<CanvasTransition>();
            var json = Resources.Load<TextAsset>("ActionPack04/C12/sequence");
            if (json == null) return;
            _settings = JsonUtility.FromJson<Settings>(json.text);
            if (_settings == null || _settings.version != 1 || _settings.heroCount != 8 ||
                _settings.doctorCount != 121 || _settings.cameraStartHalfHeight < _settings.cameraEndHalfHeight ||
                _settings.cameraEndHalfHeight < 2) { _settings = null; return; }
            _heroFrames = Load(_settings.heroResource);
            _doctorFrames = Load(_settings.doctorResource);
        }
        private static Sprite[] Load(string path)
        {
            if (string.IsNullOrEmpty(path) || !path.StartsWith("ActionPack04/C12/", StringComparison.Ordinal)) return null;
            var frames = Resources.LoadAll<Sprite>(path);
            Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name)); return frames;
        }
        private bool SameContext => _bridge != null && _bridge.Campaign != null && _bridge.InHome &&
            _home != null && _bridge.Home == _home && _playerRoot != null &&
            _bridge.Campaign.PlayerObject != null && _bridge.Campaign.PlayerObject.transform == _playerRoot;
        private bool PlaybackContextValid => SameContext && !_bridge.Travelling && _doctor != null &&
            _camera != null && _bridge.Campaign.RoomCamera == _camera &&
            _bridge.Facilities != null && _bridge.Facilities.MenuOpen && !_bridge.Campaign.PlayerHealth.IsDead;

        public bool Play(Action completed)
        {
            if (!isActiveAndEnabled || Busy || _bridge == null || !_bridge.InHome || _bridge.Travelling ||
                _bridge.Home == null || _bridge.Facilities == null || !_bridge.Facilities.MenuOpen ||
                _bridge.Campaign.PlayerObject == null || _bridge.Campaign.PlayerHealth.IsDead ||
                _settings == null || !HeroAnimationAvailable || !DoctorAnimationAvailable) return false;
            var doctor = _bridge.Home.Doctor;
            var views = _bridge.Campaign.PlayerObject.GetComponentsInChildren<CA01VideoMotionTrial>(true);
            if (doctor == null || doctor.GetComponent<SpriteRenderer>() == null || views.Length == 0) return false;
            _home = _bridge.Home; _interactions = _home.InteractionsEnabled;
            _home.InteractionsEnabled = false;
            _doctor = doctor.GetComponent<SpriteRenderer>(); _doctorRest = _doctor.sprite;
            _doctorPosition = doctor.position; _playerViews = views;
            _playerRoot = _bridge.Campaign.PlayerObject.transform; _playerRest = _playerRoot.position;
            _body = _playerRoot.GetComponent<Rigidbody2D>();
            if (_body != null)
            {
                _simulated = _body.simulated; _velocity = _body.linearVelocity; _angularVelocity = _body.angularVelocity;
                _body.linearVelocity = Vector2.zero; _body.angularVelocity = 0; _body.simulated = false;
            }
            var chair = _home.FindStation("surgery_chair"); _playerRoot.position = chair;
            doctor.position = chair + _home.transform.TransformVector(new Vector3(
                _settings.doctorOffsetPx.x, -_settings.doctorOffsetPx.y, 0) / 48f);
            _camera = _bridge.Campaign.RoomCamera;
            _cameraPosition = _camera.transform.position; _cameraSize = _camera.orthographicSize; _cameraRect = _camera.rect;
            _follow = _camera.GetComponent<CameraFollow2D>(); _impulse = _camera.GetComponent<CombatCameraImpulse>();
            _followEnabled = _follow != null && _follow.enabled; _impulseEnabled = _impulse != null && _impulse.enabled;
            if (_follow != null) _follow.enabled = false;
            if (_impulse != null) _impulse.enabled = false;
            _completed = completed; FirstPlayback = !_bridge.Progress.State.AssemblySeen; Busy = true;
            _bridge.Facilities.View.SetAssemblyPlayback(true, Skip); _bridge.Campaign.ConsumePresentationInput();
            _motion.Play(FirstPlayback ? AssemblyTimeline.FirstDuration : AssemblyTimeline.RepeatDuration,
                Sample, Finish, completeForReducedMotion: false);
            return true;
        }
        private void Sample(float progress)
        {
            if (!PlaybackContextValid) { Cancel(); return; }
            _doctor.sprite = _doctorFrames[AssemblyTimeline.DoctorFrame(progress, _doctorFrames.Length)];
            var frame = AssemblyTimeline.HeroFrame(progress);
            foreach (var view in _playerViews) if (view != null) view.SetAssemblySprite(_heroFrames[frame], frame);
            PoseCamera(progress);
        }
        private void PoseCamera(float progress)
        {
            if (_camera == null || _home == null) return;
            var center = _home.ToWorld(_settings.cameraCenterPx); center.z = _cameraPosition.z;
            _camera.rect = new Rect(0, 0, 1, 1); _camera.transform.position = center;
            // Establish the clinic shot once; only a small push occurs within this single shot.
            var amount = CombatEffects.ReducedMotion ? 1 : AssemblyTimeline.CameraPush(progress);
            var size = Mathf.Lerp(_settings.cameraStartHalfHeight, _settings.cameraEndHalfHeight, amount);
            _camera.orthographicSize = size * Mathf.Max(1, (16f / 9f) / Mathf.Max(.1f, _camera.aspect));
        }
        private void Finish()
        {
            if (!Busy || !PlaybackContextValid) { Cancel(); return; }
            var done = _completed; _completed = null;
            var saved = _bridge.Progress.State.AssemblySeen || _bridge.Progress.MarkAssemblySeen();
            Restore(); done?.Invoke();
            if (!saved) _bridge.Campaign.ShowNotice("装配已保存，演出观看记录未能写入；下次会再次播放完整演出。", 5);
        }
        public void Skip() { if (Busy) _motion.Complete(); }
        public void Cancel() { _motion?.Cancel(); _completed = null; Restore(); }
        private void Restore()
        {
            if (!Busy) return;
            var same = SameContext; Busy = false;
            if (_bridge != null && _bridge.Facilities != null) _bridge.Facilities.View.SetAssemblyPlayback(false, null);
            if (_doctor != null) { _doctor.sprite = _doctorRest; _doctor.transform.position = _doctorPosition; }
            if (_playerViews != null)
                foreach (var view in _playerViews) if (view != null) view.ClearAssemblySprite();
            if (_body != null)
            {
                _body.simulated = _simulated;
                // Never apply stale home motion to a replacement scene or to a dead actor.
                if (same && !_bridge.Campaign.PlayerHealth.IsDead)
                { _body.linearVelocity = _velocity; _body.angularVelocity = _angularVelocity; }
            }
            if (same)
            {
                _playerRoot.position = _playerRest; _home.InteractionsEnabled = _interactions;
                if (_camera != null)
                {
                    _camera.transform.position = _cameraPosition; _camera.orthographicSize = _cameraSize; _camera.rect = _cameraRect;
                }
            }
            if (_follow != null) _follow.enabled = _followEnabled;
            if (_impulse != null) _impulse.enabled = _impulseEnabled;
            _playerRoot = null; _body = null; _home = null; _camera = null;
            if (_bridge != null && _bridge.Campaign != null) _bridge.Campaign.ConsumePresentationInput();
        }
        private void OnDisable() => Cancel();
        private void Update()
        {
            if (Busy && !PlaybackContextValid) Cancel();
        }
        private void LateUpdate() { if (Busy && PlaybackContextValid) PoseCamera(_motion.Progress); }
    }
}
