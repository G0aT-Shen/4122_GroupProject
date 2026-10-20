using System;
using UnityEngine;
using Whisper.Blessings;
using Whisper.Levels;

namespace Whisper.Presentation
{
    /// <summary>Bounded ambience/voice buses for the campaign. Never consumes gameplay randomness.</summary>
    public sealed class HarborSoundscape : MonoBehaviour
    {
        public const string ResourceRoot = "Audio/Harbor/";
        private DrownedPortCampaign _campaign;
        private BlessingService _service;
        private AudioSource _sea, _creak, _bell, _voice;
        private readonly AudioClip[] _whispers = new AudioClip[3];
        private readonly System.Random _random = new System.Random(412218);
        private string _node;
        private float _bellIn, _creakIn, _whisperIn, _subtitleRemaining, _impactDuck;
        private float _ambienceDb = -60f;
        private bool _voicePaused, _bound;
        private int _lastWhisper = -1;

        public string Subtitle { get; private set; } = "";
        public AudioSource SeaSource => _sea;
        public AudioSource VoiceSource => _voice;
        public float AmbienceGain => _sea != null ? _sea.volume : 0f;

        public static HarborSoundscape Install(DrownedPortCampaign campaign)
        {
            var existing = campaign.GetComponentInChildren<HarborSoundscape>(true);
            if (existing != null) return existing;
            var owner = new GameObject("Harbor soundscape");
            owner.SetActive(false);
            owner.transform.SetParent(campaign.transform, false);
            var soundscape = owner.AddComponent<HarborSoundscape>();
            soundscape._campaign = campaign;
            owner.SetActive(true);
            return soundscape;
        }

        private AudioSource Source(string label, int priority, bool loop = false)
        {
            var owner = new GameObject(label);
            owner.transform.SetParent(transform, false);
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.priority = priority;
            source.loop = loop;
            source.volume = 0;
            return source;
        }

        private void EnsureSources()
        {
            if (_sea != null) return;
            _sea = Source("Ambience - sea", 200, true);
            _creak = Source("Ambience - timber and rope", 210);
            _bell = Source("Ambience - distant bell", 190);
            _voice = Source("Voice - gods", 80);
            _sea.clip = Resources.Load<AudioClip>(ResourceRoot + "sea_loop");
            _creak.clip = Resources.Load<AudioClip>(ResourceRoot + "harbor_creak");
            _bell.clip = Resources.Load<AudioClip>(ResourceRoot + "distant_bell");
            _whispers[0] = Resources.Load<AudioClip>(ResourceRoot + "whisper_sun");
            _whispers[1] = Resources.Load<AudioClip>(ResourceRoot + "whisper_night");
            _whispers[2] = Resources.Load<AudioClip>(ResourceRoot + "whisper_maw");
        }

        private void OnEnable()
        {
            if (_campaign == null) return;
            EnsureSources();
            _campaign.RunStarted += ResetRun;
            _campaign.PlayerHealth.Damaged += OnDamaged;
            PresentationSettings.Changed += ApplyVolumes;
            _bound = true;
            ResetRun();
        }

        private void Bind(BlessingService service)
        {
            if (_service != null) _service.SelectionConfirmed -= Acquired;
            _service = service;
            if (_service != null) _service.SelectionConfirmed += Acquired;
        }

        private void ResetRun()
        {
            Bind(_campaign.Blessings);
            _node = null;
            _lastWhisper = -1;
            _bellIn = 8f;
            _creakIn = 5f;
            _whisperIn = 42f;
            _impactDuck = 0;
            _ambienceDb = -60f;
            ClearVoice();
            _bell.Stop();
            _creak.Stop();
            ApplyVolumes();
            if (_sea.clip != null && !_sea.isPlaying) _sea.Play();
        }

        private void Acquired(BlessingSelection selection) => PlayWhisper(selection.Definition.God);
        private void OnDamaged(int amount) => _impactDuck = .45f;
        private float Between(float low, float high) => Mathf.Lerp(low, high, (float)_random.NextDouble());
        private static float Gain(float db) => Mathf.Pow(10f, db / 20f);

        public static string WhisperText(BlessingGod god) => god switch
        {
            BlessingGod.KindledSun => "燧日：余火未熄，向光而行。",
            BlessingGod.MutedNight => "缄夜：别出声，它在听。",
            BlessingGod.DevouringMaw => "噬渊：献出理智，换取力量。",
            _ => ""
        };

        private void PlayWhisper(BlessingGod god)
        {
            if (!isActiveAndEnabled || _campaign.InHome || _campaign.PlayerHealth.IsDead || _campaign.Victory ||
                (_campaign.Narrative?.StoryOccupiesVoice ?? false)) return;
            if (_campaign.Narrative != null && !_campaign.Narrative.Progress.IsGodKnown(god)) return;
            var index = (int)god;
            if (index < 0 || index >= _whispers.Length) return;
            var clip = _whispers[index];
            _voice.Stop();
            _voicePaused = false;
            _voice.clip = clip;
            _voice.pitch = 1;
            _voice.panStereo = 0;
            _lastWhisper = index;
            _subtitleRemaining = clip != null ? Mathf.Max(3.5f, clip.length + .35f) : 4f;
            var text = WhisperText(god);
            var separator = text.IndexOf('：');
            Subtitle = separator >= 0 ? _campaign.DisplayGodName(god) + text.Substring(separator) : text;
            _whisperIn = Between(42f, 58f);
            ApplyVolumes();
            if (clip != null && PresentationSettings.VoiceVolume > 0) _voice.Play();
        }

        private void ClearVoice()
        {
            _voice.Stop();
            _voicePaused = false;
            _subtitleRemaining = 0;
            Subtitle = "";
        }

        private void Update()
        {
            if (_campaign == null || !_bound) return;
            var delta = Time.unscaledDeltaTime;
            var ended = !_campaign.InHome && (_campaign.PlayerHealth.IsDead || _campaign.Victory);
            var story = _campaign.Narrative?.StoryOccupiesVoice ?? false;
            var menu = _campaign.PresentationMenuOpen || _campaign.DebugPanelOpen || (_campaign.Narrative?.Presenter?.MenuOpen ?? false);
            var choice = _campaign.BlessingChoiceOpen || _campaign.RoomChoiceOpen;
            var fighting = _campaign.ActiveEnemyCount > 0 && !_campaign.RoomCleared;

            if (_node != _campaign.CurrentNodeId)
            {
                _node = _campaign.CurrentNodeId;
                // Continue the sea across room loads; discard distant tails from the old room.
                _bell.Stop();
                _creak.Stop();
                _bellIn = Between(8f, 15f);
                _creakIn = Between(4f, 9f);
            }
            if (ended || story)
            {
                if (_subtitleRemaining > 0 || _voice.isPlaying || _voicePaused) ClearVoice();
                if (ended) { _bell.Stop(); _creak.Stop(); }
                if (story) _whisperIn = Mathf.Max(8f, _whisperIn);
            }
            else
            {
                if (menu && !_voicePaused && _voice.isPlaying) { _voice.Pause(); _voicePaused = true; }
                else if (!menu && _voicePaused) { _voice.UnPause(); _voicePaused = false; }
                if (!menu)
                {
                    _subtitleRemaining = Mathf.Max(0, _subtitleRemaining - delta);
                    if (_subtitleRemaining <= 0) Subtitle = "";
                }
            }

            _impactDuck = Mathf.Max(0, _impactDuck - delta);
            var roomDb = _campaign.CurrentRoom == "entrance" ? -10f :
                _campaign.CurrentRoom == "rest" ? -15f : _campaign.CurrentRoom == "boss" ? -20f : -13f;
            var targetDb = ended ? -42f : roomDb - (fighting ? 4f : 0f) - (menu || choice ? 7f : 0f);
            if (_voice.isPlaying || _voicePaused || (story && !_campaign.InHome)) targetDb -= 6f;
            if (_impactDuck > 0) targetDb -= 5f;
            _ambienceDb = Mathf.MoveTowards(_ambienceDb, targetDb, delta * (targetDb < _ambienceDb ? 42f : 12f));
            ApplyVolumes();
            if (_sea.clip != null && !_sea.isPlaying) _sea.Play();

            // Event clocks stop in modal screens. No burst of queued sounds on resume.
            if (ended || menu || choice || Time.timeScale <= 0) return;
            _bellIn -= delta;
            _creakIn -= delta;
            if (!story) _whisperIn -= delta;
            if (_bellIn <= 0)
            {
                _bellIn = Between(22f, 36f);
                if (PresentationSettings.AmbienceVolume > 0 && !_voice.isPlaying && _bell.clip != null)
                {
                    _bell.panStereo = Between(-.35f, .35f);
                    _bell.pitch = _campaign.PlayerSan.Current < 50 ? .88f : 1f;
                    _bell.Play();
                }
            }
            if (_creakIn <= 0)
            {
                _creakIn = Between(10f, 19f);
                if (PresentationSettings.AmbienceVolume > 0 && !fighting && _creak.clip != null)
                {
                    _creak.panStereo = Between(-.55f, .55f);
                    _creak.pitch = Between(.94f, 1.05f);
                    _creak.Play();
                }
            }
            if (!story && _whisperIn <= 0 && _campaign.PlayerSan.Current < 50 && !fighting &&
                _service != null && _service.HeldGods.Count > 0 && !_voice.isPlaying)
            {
                var index = _random.Next(_service.HeldGods.Count);
                if (_service.HeldGods.Count > 1 && (int)_service.HeldGods[index] == _lastWhisper)
                    index = (index + 1) % _service.HeldGods.Count;
                PlayWhisper(_service.HeldGods[index]);
            }
        }

        private void ApplyVolumes()
        {
            if (_sea == null) return;
            var ambient = PresentationSettings.AmbienceVolume;
            _sea.volume = Gain(_ambienceDb) * ambient;
            _creak.volume = Gain(_ambienceDb - 1f) * ambient;
            _bell.volume = Gain(_ambienceDb + 2f) * ambient;
            _voice.volume = Gain(_impactDuck > 0 ? -9f : -3f) * PresentationSettings.VoiceVolume;
        }

        private void OnDisable()
        {
            if (_bound)
            {
                _campaign.RunStarted -= ResetRun;
                if (_campaign.PlayerHealth != null) _campaign.PlayerHealth.Damaged -= OnDamaged;
                PresentationSettings.Changed -= ApplyVolumes;
            }
            _bound = false;
            Bind(null);
            if (_sea == null) return;
            ClearVoice();
            _sea.Stop(); _bell.Stop(); _creak.Stop();
        }
    }
}
