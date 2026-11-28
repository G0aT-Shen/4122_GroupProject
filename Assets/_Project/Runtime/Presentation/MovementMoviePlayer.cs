using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Whisper.Presentation
{
    /// <summary>Local silent movie presentation. Gameplay commits only behind the opaque cover.</summary>
    public sealed class MovementMoviePlayer : MonoBehaviour
    {
        public const string MovieRoot = "MovementFerry/Movies/";
        private GameObject _root;
        private Image _background, _cover;
        private RawImage _picture;
        private TextMeshProUGUI _caption, _skipHint;
        private VideoPlayer _video;
        private RenderTexture _texture;
        private RenderTexture _heldTexture;
        private Material _keyMaterial;
        private bool _skip, _failed, _frameReady;
        private int _generation;
        public bool Busy { get; private set; }
        public float CoverOpacity => _root != null && _root.activeSelf ? _cover.color.a : 0;
        public bool Opaque => _root != null && _root.activeSelf && _cover.color.a >= .999f;
        public string CurrentMovie { get; private set; }
        public int CompletedCount { get; private set; }
        public int CoveredCommitCount { get; private set; }
        public bool LastPlaybackSucceeded { get; private set; }
        public bool LastPlaybackSkipped { get; private set; }
        public bool LastPlaybackTimedOut { get; private set; }
        public static bool Available(string id, string resourceRoot = MovieRoot) => Resources.Load<VideoClip>(resourceRoot + id) != null;
        public static MovementMoviePlayer Install(GameObject owner) => owner.AddComponent<MovementMoviePlayer>();
        private void Awake()
        {
            _root = new GameObject("Movement movie canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _root.transform.SetParent(transform, false);
            var canvas = _root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 900;
            var scaler = _root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
            _background = CanvasUi.Image("Movie background", _root.transform, Color.black);
            _background.raycastTarget = true;
            _picture = CanvasUi.Rect("Silent movie", _root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<RawImage>();
            _picture.raycastTarget = false;
            var fit = _picture.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            _cover = CanvasUi.Image("Opaque scene commit cover", _root.transform, Color.clear);
            _caption = CanvasUi.Text("Movie dialogue", _root.transform, "", 25, CanvasUi.Paper);
            CanvasUi.Place(_caption.rectTransform, new Vector2(.1f,.035f), new Vector2(.9f,.17f), Vector2.zero, Vector2.zero);
            _caption.alignment = TextAlignmentOptions.Center;
            _skipHint = CanvasUi.Text("Movie skip", _root.transform, "Esc / B · 跳过", 17, CanvasUi.Muted);
            CanvasUi.Place(_skipHint.rectTransform, new Vector2(.72f,.92f), new Vector2(.97f,.98f), Vector2.zero, Vector2.zero);
            _skipHint.alignment = TextAlignmentOptions.MidlineRight;
            _video = gameObject.AddComponent<VideoPlayer>(); _video.playOnAwake = false; _video.isLooping = false;
            _video.audioOutputMode = VideoAudioOutputMode.None; _video.renderMode = VideoRenderMode.RenderTexture;
            _video.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            _video.errorReceived += OnVideoError;
            _video.sendFrameReadyEvents = true;
            _video.frameReady += OnFrameReady;
            _root.SetActive(false);
        }
        private void OnVideoError(VideoPlayer player, string message)
        { _failed = true; Debug.LogWarning("[Movement movie] " + CurrentMovie + ": " + message); }
        private void OnFrameReady(VideoPlayer player, long frame) => _frameReady = true;
        private void Update()
        {
            if (Busy && ((Keyboard.current?.escapeKey.wasPressedThisFrame ?? false) || (Gamepad.current?.buttonEast.wasPressedThisFrame ?? false))) Skip();
        }
        public void Skip() { if (Busy) _skip = true; }
        public void SetCaption(string speaker, string text)
        { _caption.text = string.IsNullOrEmpty(text) ? "" : GameLocalization.Translate(speaker) + "\n" + GameLocalization.Translate(text); }
        public void Cover(bool covered)
        { _root.SetActive(true); _cover.color = covered ? new Color(.015f,.025f,.035f,1) : Color.clear; }
        public IEnumerator FadeCover(float opacity, float seconds)
        {
            int token = _generation;
            float from = CoverOpacity;
            _root.SetActive(true);
            for (float t = 0; t < seconds && token == _generation; t += Time.unscaledDeltaTime)
            {
                _cover.color = new Color(.015f,.025f,.035f,Mathf.Lerp(from, opacity, Mathf.SmoothStep(0, 1, t / seconds)));
                yield return null;
            }
            if (token != _generation) yield break;
            _cover.color = new Color(.015f,.025f,.035f,opacity);
            // A fully covered cut must be rendered before its source is replaced.
            yield return null;
        }
        public IEnumerator RevealCoveredWorld(float seconds)
        {
            int token = _generation;
            _picture.enabled = false; _background.color = Color.clear;
            yield return FadeCover(0, seconds);
            if (token == _generation) Hide();
        }
        public void HoldForConversation()
        {
            if (Busy) return;
            if (!_root.activeSelf || !_picture.enabled || _picture.texture == null) { Hide(); return; }
            // Keep the authored seated pose under the interactive home Canvas (order 250).
            _root.GetComponent<Canvas>().sortingOrder = 200;
            Cover(false); _caption.text = ""; _skipHint.gameObject.SetActive(false);
        }
        public IEnumerator RevealWorld(float seconds)
        {
            int token = _generation;
            float from = _cover.color.a;
            for (float t = 0; t < seconds && token == _generation; t += Time.unscaledDeltaTime)
            { _cover.color = new Color(.015f,.025f,.035f,Mathf.Lerp(from,1,t/seconds)); yield return null; }
            if (token != _generation) yield break;
            Cover(true); yield return null;
            if (token != _generation) yield break;
            _picture.enabled = false; _background.color = Color.clear;
            for (float t = 0; t < seconds && token == _generation; t += Time.unscaledDeltaTime)
            { _cover.color = new Color(.015f,.025f,.035f,1-t/seconds); yield return null; }
            if (token == _generation) { Cover(false); Hide(); }
        }
        public IEnumerator ChangeWorld(Action coveredCommit)
        {
            if (Busy) yield break;
            int token = ++_generation;
            Busy = true; CurrentMovie = "map_homecoming";
            _root.GetComponent<Canvas>().sortingOrder = 900;
            _root.SetActive(true); _picture.enabled = false; _background.color = Color.clear;
            _caption.text = ""; _skipHint.gameObject.SetActive(false);
            try
            {
                for (float t = 0; t < .16f && token == _generation; t += Time.unscaledDeltaTime)
                { _cover.color = new Color(.015f,.025f,.035f,t/.16f); yield return null; }
                if (token != _generation) yield break;
                Cover(true); yield return null;
                if (token != _generation) yield break;
                coveredCommit?.Invoke(); CoveredCommitCount++;
                // Let the newly created map and its actor poses render under the cover.
                yield return null;
                for (float t = 0; t < .18f && token == _generation; t += Time.unscaledDeltaTime)
                { _cover.color = new Color(.015f,.025f,.035f,1-t/.18f); yield return null; }
            }
            finally
            { if (token == _generation) { Busy = false; CurrentMovie = null; Cover(false); Hide(); } }
        }
        public IEnumerator Play(string id, Action coveredCommit = null, bool holdLast = false, float duration = 0, string speaker = "", string dialogue = "", float minimumDuration = 0, string resourceRoot = MovieRoot, float edgeFadeSeconds = 0)
        {
            if (Busy) yield break;
            int token = ++_generation;
            Busy = true; CurrentMovie = id; _skip = false; _failed = false; LastPlaybackSucceeded = false;
            LastPlaybackSkipped = false; LastPlaybackTimedOut = false;
            bool committed = false;
            float presentationStarted = Time.unscaledTime;
            bool preserveLast = _root.activeSelf && _picture.enabled && _picture.texture != null && !Opaque;
            var previousTexture = _texture;
            _heldTexture = previousTexture;
            var clip = Resources.Load<VideoClip>(resourceRoot + id);
            _root.GetComponent<Canvas>().sortingOrder = 900;
            _root.SetActive(true); SetCaption(speaker, dialogue); _skipHint.gameObject.SetActive(true);
            _background.color = id == "t02_room_tide" ? Color.clear : Color.black;
            _picture.enabled = preserveLast;
            Cover(!preserveLast && id != "t02_room_tide");
            try
            {
                if (clip != null)
                {
                    _video.Stop(); _video.clip = clip;
                    _video.targetTexture = null;
                    _texture = new RenderTexture((int)clip.width, (int)clip.height, 0, RenderTextureFormat.ARGB32) { name = "Movement movie texture " + id };
                    _texture.Create(); _video.targetTexture = _texture;
                    _picture.GetComponent<AspectRatioFitter>().aspectRatio = (float)clip.width / clip.height;
                    if (id == "t02_room_tide" && _keyMaterial == null)
                    {
                        var shader = Resources.Load<Shader>("Presentation/MovieChromaKey");
                        if (shader != null) _keyMaterial = new Material(shader);
                    }
                    _picture.material = id == "t02_room_tide" ? _keyMaterial : null;
                    _video.Prepare();
                    float prepareDeadline = Time.unscaledTime + 8;
                    while (token == _generation && !_video.isPrepared && !_failed && !_skip && Time.unscaledTime < prepareDeadline) yield return null;
                    if (token != _generation) yield break;
                    if (!_video.isPrepared && !_skip && !_failed) LastPlaybackTimedOut = true;
                    if (_video.isPrepared && !_failed && !_skip)
                    {
                        _video.playbackSpeed = duration > 0 ? (float)clip.length / duration : 1;
                        _frameReady = false;
                        _video.Play();
                        // Keep the previous world hidden until an actual movie frame is ready.
                        float frameDeadline = Time.unscaledTime + 3;
                        while (!_frameReady && !_failed && !_skip && Time.unscaledTime < frameDeadline && token == _generation) yield return null;
                        if (token != _generation) yield break;
                        if (!_frameReady && !_skip && !_failed) LastPlaybackTimedOut = true;
                        _picture.texture = _texture; _picture.enabled = _frameReady;
                        Cover(edgeFadeSeconds > 0);
                        float deadline = Time.unscaledTime + (duration > 0 ? duration : (float)clip.length) + 5;
                        bool reachedEnd = false;
                        while (!_skip && !_failed && token == _generation && Time.unscaledTime < deadline)
                        {
                            float movieTime = (float)_video.time;
                            var progress = clip.length > 0 ? (float)(movieTime / clip.length) : 0;
                            // C10 now contains death, a short black join and the complete C01 rise.
                            // Its scene transaction belongs to the authored black join, not 49% of the combined film.
                            float coverStart = id == "c10_death_home" ? 1.30f : (float)clip.length * .43f;
                            float commitTime = id == "c10_death_home" ? 1.50f : (float)clip.length * .49f;
                            float coverEnd = id == "c10_death_home" ? 1.75f : (float)clip.length * .60f;
                            if (coveredCommit != null && movieTime >= coverStart && movieTime <= coverEnd) Cover(true);
                            if (coveredCommit != null && !committed && movieTime >= commitTime)
                            {
                                Cover(true); yield return null;
                                if (token != _generation) yield break;
                                committed = true; CoveredCommitCount++; coveredCommit();
                            }
                            if (movieTime > coverEnd) Cover(false);
                            if (edgeFadeSeconds > 0 && coveredCommit == null)
                            {
                                var edge = Mathf.Min(Mathf.Clamp01(movieTime / edgeFadeSeconds),
                                    Mathf.Clamp01(((float)clip.length - movieTime) / edgeFadeSeconds));
                                _cover.color = new Color(.015f,.025f,.035f,1 - Mathf.SmoothStep(0, 1, edge));
                            }
                            if (_video.frame >= (long)clip.frameCount - 1)
                            {
                                reachedEnd = true;
                                if (edgeFadeSeconds > 0) Cover(true);
                                // Present the final decoded sample before Pause/Stop prepares the next movie.
                                yield return null; yield return null;
                                break;
                            }
                            if (progress > .5f && !_video.isPlaying) break;
                            yield return null;
                        }
                        if (token != _generation) yield break;
                        LastPlaybackTimedOut |= !reachedEnd && !_skip && !_failed;
                        LastPlaybackSucceeded = reachedEnd && !_skip && !_failed && !LastPlaybackTimedOut && token == _generation;
                        // Keep the seated image and its caption for the actual recorded line.
                        // Busy remains true, so Esc/B can end this hold immediately.
                        _video.Pause();
                        while (LastPlaybackSucceeded && !_skip && token == _generation && Time.unscaledTime < presentationStarted + minimumDuration)
                            yield return null;
                        if (_skip) LastPlaybackSucceeded = false;
                    }
                }
                if (token != _generation) yield break;
                LastPlaybackSkipped = _skip;
                // Skip and decoder failure still commit exactly once, under a rendered opaque frame.
                if (coveredCommit != null && !committed)
                {
                    Cover(true); yield return null;
                    if (token != _generation) yield break;
                    committed = true; CoveredCommitCount++; coveredCommit();
                    yield return null;
                }
                CompletedCount++;
            }
            finally
            {
                if (_heldTexture != null && ReferenceEquals(_heldTexture, previousTexture))
                { if (ReferenceEquals(_heldTexture, _texture)) _heldTexture = null; else ReleaseTexture(ref _heldTexture); }
                if (token == _generation)
                {
                    _video.Pause(); Busy = false; CurrentMovie = null;
                    _caption.text = ""; _skipHint.gameObject.SetActive(false);
                    if (!holdLast) Hide();
                }
            }
        }
        public void Hide() { if (_root != null) _root.SetActive(false); }
        public void Cancel()
        {
            ++_generation; Busy = false; CurrentMovie = null; _skip = false;
            if (_video != null) { _video.Stop(); _video.targetTexture = null; }
            if (_picture != null) _picture.texture = null;
            if (ReferenceEquals(_heldTexture, _texture)) _heldTexture = null;
            ReleaseTexture(ref _heldTexture); ReleaseTexture(ref _texture); Hide();
        }
        private static void ReleaseTexture(ref RenderTexture texture)
        { var released = texture; texture = null; if (released != null) { released.Release(); Destroy(released); } }
        private void OnDisable() => Cancel();
        private void OnDestroy()
        {
            if (_video != null) _video.errorReceived -= OnVideoError;
            if (_video != null) _video.frameReady -= OnFrameReady;
            ReleaseTexture(ref _heldTexture); ReleaseTexture(ref _texture);
            if (_keyMaterial != null) Destroy(_keyMaterial);
        }
    }
}
