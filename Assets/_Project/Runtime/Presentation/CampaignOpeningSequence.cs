using System;
using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Video;
using Whisper.Levels;
using Whisper.Narrative;

namespace Whisper.Presentation
{
    /// <summary>The finished film pauses before its black objective tail, which plays only after Start.</summary>
    public sealed class CampaignOpeningSequence : MonoBehaviour
    {
        public enum Stage { Preparing, Film, MenuFade, Menu, Objective, Reveal, Complete }
        public const string FilmRelativePath = "Opening/opening-film.mp4";
        public const double MenuGateSeconds = 108.45835; // First black frame, 6501 at 60000/1001 fps.
        private const float MenuBlackHoldSeconds = 1f;
        private const float MenuFadeSeconds = 3f;
        private DrownedPortCampaign _campaign;
        private CampaignStartMenu _menu;
        private GameObject _canvas;
        private UnityEngine.UI.RawImage _picture;
        private UnityEngine.UI.Image _black;
        private TextMeshProUGUI _skipHint, _fallback;
        private VideoPlayer _video;
        private AudioSource _audio;
        private RenderTexture _texture;
        private bool _skip, _failed, _ended, _firstFrame, _seekReady, _skipReleased;
        private int _stageFrame;

        public Stage Phase { get; private set; } = Stage.Preparing;
        public bool OwnsPresentation => isActiveAndEnabled && Phase != Stage.Complete;
        public VideoPlayer Player => _video;
        public AudioSource FilmAudio => _audio;
        public string LastError { get; private set; }

        public static CampaignOpeningSequence Install(DrownedPortCampaign campaign, CampaignStartMenu menu)
        {
            if (!NarrativeRuntimeOptions.ShowOpeningFilm || campaign.Narrative.Progress.State.OpeningObjectiveSeen ||
                !File.Exists(Path.Combine(Application.streamingAssetsPath, FilmRelativePath))) return null;
            var owner = new GameObject("Campaign opening sequence");
            owner.transform.SetParent(campaign.transform, false);
            var sequence = owner.AddComponent<CampaignOpeningSequence>();
            sequence._campaign = campaign;
            sequence._menu = menu;
            sequence.Build();
            menu.SetOpeningPresentation(false, 0, false);
            sequence.StartCoroutine(campaign.Narrative.Progress.State.OpeningFilmSeen
                ? sequence.PresentMenu() : sequence.PresentFilm());
            return sequence;
        }

        private void Build()
        {
            _canvas = new GameObject("Opening film canvas", typeof(RectTransform), typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            _canvas.transform.SetParent(transform, false);
            var canvas = _canvas.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 490; // Above the world, below the existing title menu.
            var scaler = _canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            CanvasUi.Image("Opening black background", _canvas.transform, Color.black).raycastTarget = true;
            _picture = CanvasUi.Rect("Opening film", _canvas.transform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero).gameObject.AddComponent<UnityEngine.UI.RawImage>();
            _picture.raycastTarget = false;
            var fit = _picture.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            fit.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 16f / 9f;
            _picture.enabled = false;
            _black = CanvasUi.Image("Opening transition cover", _canvas.transform, Color.clear);
            _fallback = CanvasUi.Text("Opening objective", _canvas.transform, "", 34, CanvasUi.Paper);
            _fallback.alignment = TextAlignmentOptions.Center;
            CanvasUi.Place(_fallback.rectTransform, new Vector2(.15f, .38f), new Vector2(.85f, .62f), Vector2.zero, Vector2.zero);
            _skipHint = CanvasUi.Text("Skip opening", _canvas.transform, "Esc / B · Skip", 19, CanvasUi.Muted);
            _skipHint.alignment = TextAlignmentOptions.MidlineRight;
            CanvasUi.Place(_skipHint.rectTransform, new Vector2(.7f, .92f), new Vector2(.97f, .98f), Vector2.zero, Vector2.zero);
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0;
            _audio.priority = 32;
            _audio.ignoreListenerPause = true;
            _video = gameObject.AddComponent<VideoPlayer>();
            _video.playOnAwake = false;
            _video.isLooping = false;
            _video.source = VideoSource.Url;
            _video.url = new Uri(Path.Combine(Application.streamingAssetsPath, FilmRelativePath)).AbsoluteUri;
            _video.renderMode = VideoRenderMode.RenderTexture;
            _video.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            _video.audioOutputMode = VideoAudioOutputMode.AudioSource;
            _video.controlledAudioTrackCount = 1;
            _video.EnableAudioTrack(0, true);
            _video.SetTargetAudioSource(0, _audio);
            _video.waitForFirstFrame = true;
            _video.sendFrameReadyEvents = true;
            _video.frameReady += OnFrame;
            _video.seekCompleted += OnSeek;
            _video.loopPointReached += OnEnd;
            _video.errorReceived += OnError;
            PresentationSettings.Changed += ApplyVolume;
            ApplyVolume();
        }

        private void ApplyVolume() { if (_audio != null) _audio.volume = PresentationSettings.VoiceVolume; }
        private void OnFrame(VideoPlayer player, long frame) => _firstFrame = true;
        private void OnSeek(VideoPlayer player) => _seekReady = true;
        private void OnEnd(VideoPlayer player) => _ended = true;
        private void OnError(VideoPlayer player, string message)
        {
            _failed = true;
            LastError = message;
            Debug.LogWarning("[Opening film] " + message, this);
        }

        private void SetStage(Stage stage)
        {
            Phase = stage;
            _stageFrame = Time.frameCount;
            _skipReleased = _skip = false;
        }

        private void Update()
        {
            if (!OwnsPresentation) return;
            _campaign.ConsumePresentationInput();
            var held = (Keyboard.current?.escapeKey.isPressed ?? false) || (Gamepad.current?.buttonEast.isPressed ?? false);
            if (!held && Time.frameCount > _stageFrame) _skipReleased = true;
            if (_skipReleased && held && Phase is Stage.Preparing or Stage.Film or Stage.Objective) _skip = true;
        }

        public void SkipToMenu()
        { if (Phase is Stage.Preparing or Stage.Film) _skip = true; }

        private IEnumerator PresentFilm()
        {
            _video.Prepare();
            var deadline = Time.realtimeSinceStartup + 12;
            while (!_video.isPrepared && !_failed && !_skip && Time.realtimeSinceStartup < deadline) yield return null;
            if (_video.isPrepared && !_failed && !_skip)
            {
                _texture = new RenderTexture((int)_video.width, (int)_video.height, 0, RenderTextureFormat.ARGB32)
                    { name = "Opening film 1080p" };
                _texture.Create();
                _video.targetTexture = _texture;
                _picture.texture = _texture;
                SetStage(Stage.Film);
                _video.Play();
                deadline = Time.realtimeSinceStartup + 5;
                while (!_firstFrame && !_failed && !_skip && Time.realtimeSinceStartup < deadline) yield return null;
                _picture.enabled = _firstFrame;
                if (_firstFrame)
                {
                    var lastTime = _video.time;
                    deadline = Time.realtimeSinceStartup + 12;
                    while (!_failed && !_skip && !_ended && _video.time < MenuGateSeconds && Time.realtimeSinceStartup < deadline)
                    {
                        if (_video.time > lastTime + .05) { lastTime = _video.time; deadline = Time.realtimeSinceStartup + 12; }
                        yield return null;
                    }
                }
            }
            _video.Pause();
            _audio.Pause();
            if (!_campaign.Narrative.Progress.State.OpeningFilmSeen && !_campaign.Narrative.Progress.MarkOpeningFilmSeen())
                Debug.LogWarning("[Opening film] Could not save the viewing receipt: " + _campaign.Narrative.Progress.LastError, this);
            yield return PresentMenu();
        }

        private IEnumerator PresentMenu()
        {
            _picture.enabled = false;
            _black.color = Color.black;
            _skipHint.gameObject.SetActive(false);
            SetStage(Stage.MenuFade);
            _menu.SetOpeningPresentation(false, 0, false);
            yield return new WaitForSecondsRealtime(MenuBlackHoldSeconds);
            for (float t = 0; t < MenuFadeSeconds; t += Time.unscaledDeltaTime)
            {
                _menu.SetOpeningPresentation(true, Mathf.SmoothStep(0, 1, t / MenuFadeSeconds), false);
                yield return null;
            }
            SetStage(Stage.Menu);
            _menu.SetOpeningPresentation(true, 1, true);
        }

        public bool TryBeginGameplay()
        {
            if (Phase == Stage.Complete) return false;
            if (Phase == Stage.Menu)
            {
                SetStage(Stage.Objective); // Guard against duplicate click/submit before starting the coroutine.
                _menu.SetOpeningPresentation(false, 0, false);
                StartCoroutine(PresentObjective());
            }
            return true;
        }

        private IEnumerator PresentObjective()
        {
            _skipHint.gameObject.SetActive(true);
            if (!_video.isPrepared && !_failed)
            {
                _video.Prepare();
                var preparedBy = Time.realtimeSinceStartup + 8;
                while (!_video.isPrepared && !_failed && !_skip && Time.realtimeSinceStartup < preparedBy) yield return null;
            }
            if (_video.isPrepared && !_failed && !_skip)
            {
                if (_texture == null)
                {
                    _texture = new RenderTexture((int)_video.width, (int)_video.height, 0, RenderTextureFormat.ARGB32);
                    _texture.Create(); _video.targetTexture = _texture; _picture.texture = _texture;
                }
                _seekReady = _ended = false;
                _video.time = MenuGateSeconds;
                var seekBy = Time.realtimeSinceStartup + 5;
                while (!_seekReady && !_failed && !_skip && Time.realtimeSinceStartup < seekBy) yield return null;
                _black.color = Color.clear;
                _picture.enabled = true;
                _video.Play();
                var finishBy = Time.realtimeSinceStartup + Mathf.Max(1, (float)(_video.length - MenuGateSeconds)) + 8;
                while (!_ended && !_failed && !_skip && Time.realtimeSinceStartup < finishBy) yield return null;
            }
            else if (!_skip)
            {
                _fallback.text = "[First, find the bell tower.\nThat is where I start looking for Father.]";
                var until = Time.realtimeSinceStartup + 6;
                while (!_skip && Time.realtimeSinceStartup < until) yield return null;
            }
            _video.Stop(); _audio.Stop();
            _picture.enabled = false;
            _fallback.text = "";
            _skipHint.gameObject.SetActive(false);
            _black.color = Color.black;
            SetStage(Stage.Reveal);
            // Fade the whole opaque canvas so the prepared home appears without a scene-loading flash.
            var group = _canvas.AddComponent<CanvasGroup>();
            for (float t = 0; t < .8f; t += Time.unscaledDeltaTime)
            { group.alpha = 1 - Mathf.SmoothStep(0, 1, t / .8f); yield return null; }
            _canvas.SetActive(false);
            if (!_campaign.Narrative.Progress.State.OpeningObjectiveSeen && !_campaign.Narrative.Progress.MarkOpeningObjectiveSeen())
                Debug.LogWarning("[Opening film] Could not save the objective receipt: " + _campaign.Narrative.Progress.LastError, this);
            SetStage(Stage.Complete);
            _menu.CompleteEnterHome();
            ReleaseVideo();
        }

        private void ReleaseVideo()
        {
            if (_video != null) { _video.Stop(); _video.targetTexture = null; }
            if (_audio != null) _audio.Stop();
            if (_picture != null) _picture.texture = null;
            if (_texture != null) { _texture.Release(); Destroy(_texture); _texture = null; }
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            ReleaseVideo();
            if (_canvas != null) _canvas.SetActive(false);
            Phase = Stage.Complete;
        }
        private void OnDestroy()
        {
            PresentationSettings.Changed -= ApplyVolume;
            if (_video != null)
            {
                _video.frameReady -= OnFrame; _video.seekCompleted -= OnSeek;
                _video.loopPointReached -= OnEnd; _video.errorReceived -= OnError;
            }
        }
    }
}
