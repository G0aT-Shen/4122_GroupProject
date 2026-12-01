using UnityEngine;
using Whisper.Levels;

namespace Whisper.Presentation
{
    public enum CampaignMusicCue { None, Exploration, Combat, BossInitial, BossTransformed }

    /// <summary>Two streaming music decks, driven by the campaign's actual encounter state.</summary>
    public sealed class CampaignMusic : MonoBehaviour
    {
        public const string ResourceRoot = "Audio/Music/";
        private const float CrossfadeSeconds = 1.2f;
        private readonly AudioSource[] _sources = new AudioSource[2];
        private readonly AudioClip[] _clips = new AudioClip[5];
        private readonly float[] _weights = new float[2];
        private readonly float[] _from = new float[2];
        private DrownedPortCampaign _campaign;
        private int _active = -1;
        private int _combatResumeSample;
        private float _fadeElapsed, _duckDb;
        private bool _bound, _fading;
        public const float VeilLoopCrossfadeSeconds = 1.2f;
        private bool _loopScheduled;
        private int _loopDeck;
        private double _loopStart;
        public int LoopTransitions { get; private set; }

        public CampaignMusicCue CurrentCue { get; private set; }
        public AudioSource ActiveSource => _active >= 0 ? _sources[_active] : null;

        public static CampaignMusic Install(DrownedPortCampaign campaign)
        {
            var existing = campaign.GetComponentInChildren<CampaignMusic>(true);
            if (existing != null) return existing;
            var owner = new GameObject("Campaign music");
            owner.SetActive(false);
            owner.transform.SetParent(campaign.transform, false);
            var music = owner.AddComponent<CampaignMusic>();
            music._campaign = campaign;
            owner.SetActive(true);
            return music;
        }

        private void EnsureSources()
        {
            if (_sources[0] != null) return;
            var names = new[] { "", "exploration", "combat", "boss_initial", "boss_transformed" };
            for (var i = 1; i < names.Length; i++)
            {
                _clips[i] = Resources.Load<AudioClip>(ResourceRoot + names[i]);
                if (_clips[i] == null) Debug.LogError("Missing campaign music: " + ResourceRoot + names[i], this);
            }
            for (var i = 0; i < _sources.Length; i++)
            {
                var owner = new GameObject("Music - deck " + (i + 1));
                owner.transform.SetParent(transform, false);
                var source = owner.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0;
                source.priority = 96;
                source.volume = 0;
                _sources[i] = source;
            }
        }

        private void OnEnable()
        {
            if (_campaign == null) return;
            EnsureSources();
            _campaign.RunStarted += ResetRun;
            PresentationSettings.Changed += ApplyVolumes;
            _bound = true;
            ResetRun();
        }

        private void ResetRun()
        {
            StopDecks();
            _combatResumeSample = 0;
            _duckDb = 0;
            SelectCue(DesiredCue());
        }

        private CampaignMusicCue DesiredCue()
        {
            if (!_campaign.isActiveAndEnabled || _campaign.PlayerHealth == null ||
                _campaign.PlayerHealth.IsDead) return CampaignMusicCue.None;
            var fighting = _campaign.ActiveEnemyCount > 0 && !_campaign.RoomCleared;
            if (_campaign.CurrentRoom == "boss")
            {
                if (!fighting) return CampaignMusicCue.Exploration;
                // A burst can cross two phases: start Veil when the P2->P3 film begins.
                var phase = _campaign.BossTransitionActive ? _campaign.BossTransitions.MusicPhase :
                    _campaign.ActiveBoss != null ? _campaign.ActiveBoss.Phase : 1;
                return phase >= 3
                    ? CampaignMusicCue.BossTransformed : CampaignMusicCue.BossInitial;
            }
            return fighting && (_campaign.CurrentRoom == "combat" || _campaign.CurrentRoom == "elite")
                ? CampaignMusicCue.Combat : CampaignMusicCue.Exploration;
        }

        private void SelectCue(CampaignMusicCue cue)
        {
            if (cue == CurrentCue) return;
            if (_loopScheduled && AudioSettings.dspTime < _loopStart)
            { _sources[_loopDeck].Stop(); _sources[_loopDeck].clip = null; _weights[_loopDeck] = 0; }
            _loopScheduled = false;
            var next = -1;
            if (cue != CampaignMusicCue.None)
            {
                var clip = _clips[(int)cue];
                if (clip == null) cue = CampaignMusicCue.None;
                else
                {
                    // A quick A->B->A change can retain A's playback position during its fade.
                    for (var i = 0; i < _sources.Length; i++)
                        if (_sources[i].clip == clip) next = i;
                    if (next < 0)
                    {
                        // If a third cue arrives during a fade, retain the louder outgoing deck.
                        next = _sources[0].clip == null ? 0 : _sources[1].clip == null ? 1 :
                            _weights[0] <= _weights[1] ? 0 : 1;
                        RememberCombatPosition(_sources[next]);
                        _sources[next].Stop();
                        _sources[next].clip = clip;
                        _sources[next].loop = cue != CampaignMusicCue.BossTransformed;
                        _sources[next].volume = 0;
                        _weights[next] = 0;
                        if (cue == CampaignMusicCue.Combat)
                            _sources[next].timeSamples = Mathf.Clamp(_combatResumeSample, 0, clip.samples - 1);
                        _sources[next].Play();
                    }
                }
            }
            CurrentCue = cue;
            _active = next;
            for (var i = 0; i < _sources.Length; i++) _from[i] = _weights[i];
            _fadeElapsed = 0;
            _fading = true;
        }

        public void RefreshEncounterCue()
        {
            if (_bound) SelectCue(DesiredCue());
        }

        private void Update()
        {
            if (!_bound || _campaign == null) return;
            SelectCue(DesiredCue());
            var delta = Time.unscaledDeltaTime;
            UpdateVeilLoop();
            if (_fading)
            {
                _fadeElapsed += delta;
                var t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(_fadeElapsed / CrossfadeSeconds));
                for (var i = 0; i < _sources.Length; i++)
                    _weights[i] = Mathf.Lerp(_from[i], i == _active ? 1 : 0, t);
                if (_fadeElapsed >= CrossfadeSeconds)
                {
                    _fading = false;
                    for (var i = 0; i < _sources.Length; i++)
                        if (i != _active)
                        {
                            RememberCombatPosition(_sources[i]);
                            _sources[i].Stop();
                            _sources[i].clip = null;
                        }
                }
            }
            // Keep the existing dialogue/menu mix; ferry movies do not duck the music.
            var modal = _campaign.PresentationMenuOpen || _campaign.DebugPanelOpen ||
                _campaign.BlessingChoiceOpen || _campaign.RoomChoiceOpen;
            var voice = _campaign.Soundscape != null && _campaign.Soundscape.VoiceSource != null &&
                _campaign.Soundscape.VoiceSource.isPlaying;
            var targetDb = modal || voice ? -5f : 0f;
            _duckDb = Mathf.MoveTowards(_duckDb, targetDb, delta * (targetDb < _duckDb ? 24f : 8f));
            ApplyVolumes();
        }

        private void UpdateVeilLoop()
        {
            if (CurrentCue != CampaignMusicCue.BossTransformed || _active < 0 || _fading) return;
            var active = _sources[_active];
            if (active.clip == null) return;
            // Recover if the app stopped updating long enough to miss the scheduling window.
            // Streaming clips can return to Unloaded after Stop; Play requests their stream again.
            if (!_loopScheduled && !active.isPlaying) active.Play();
            if (!_loopScheduled)
            {
                double remaining = active.clip.length - active.time;
                if (remaining > VeilLoopCrossfadeSeconds + 2 || remaining <= 0) return;
                _loopDeck = 1 - _active;
                var next = _sources[_loopDeck]; next.Stop(); next.clip = active.clip; next.loop = false; next.volume = 0;
                _weights[_loopDeck] = 0;
                _loopStart = AudioSettings.dspTime + System.Math.Max(.05, remaining - VeilLoopCrossfadeSeconds);
                next.timeSamples = 0; next.PlayScheduled(_loopStart); _loopScheduled = true;
            }
            if (AudioSettings.dspTime < _loopStart) return;
            float t = Mathf.Clamp01((float)((AudioSettings.dspTime - _loopStart) / VeilLoopCrossfadeSeconds));
            // Equal-power fade keeps unrelated tail/head material from dipping through the seam.
            _weights[_active] = Mathf.Cos(t * Mathf.PI * .5f);
            _weights[_loopDeck] = Mathf.Sin(t * Mathf.PI * .5f);
            if (t < 1) return;
            active.Stop(); active.clip = null; _weights[_active] = 0;
            _active = _loopDeck; _loopScheduled = false; LoopTransitions++;
        }

        private void ApplyVolumes()
        {
            var gain = PresentationSettings.MusicVolume * Mathf.Pow(10f, _duckDb / 20f);
            if (_campaign?.StartMenu?.Opening?.OwnsPresentation == true) gain = 0;
            for (var i = 0; i < _sources.Length; i++)
                if (_sources[i] != null) _sources[i].volume = _weights[i] * gain;
        }

        private void RememberCombatPosition(AudioSource source)
        {
            if (source.clip != null && source.clip == _clips[(int)CampaignMusicCue.Combat])
                _combatResumeSample = Mathf.Clamp(source.timeSamples, 0, source.clip.samples - 1);
        }

        private void StopDecks()
        {
            for (var i = 0; i < _sources.Length; i++)
            {
                if (_sources[i] != null) { _sources[i].Stop(); _sources[i].clip = null; _sources[i].volume = 0; }
                _weights[i] = _from[i] = 0;
            }
            _active = -1;
            _loopScheduled = false;
            _fading = false;
            CurrentCue = CampaignMusicCue.None;
        }

        private void OnDisable()
        {
            if (_bound)
            {
                if (_campaign != null) _campaign.RunStarted -= ResetRun;
                PresentationSettings.Changed -= ApplyVolumes;
                _bound = false;
            }
            StopDecks();
        }
    }
}
