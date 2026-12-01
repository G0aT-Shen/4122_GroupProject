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
        // Sun's restrained delivery needs extra presence in the shared dialogue mix.
        private const float SunVoiceBoostDb = 3f;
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
        private bool _divineEncounter;
        private string _encounterRewardId;
        private enum VoiceContext { Whisper, Divine, Story, Npc }
        private VoiceContext _voiceContext;
        private DialogueVoiceCatalog _dialogueCatalog;
        private bool _storyPaused;
        private AudioClip _storyClip;
        private int _storySample;
        private float _storyAudioRemaining;
        private bool _storySuspended;
        private string _activeSpeaker, _activeText, _storySpeaker, _storyText;
        private bool _ambientLine;

        public string Subtitle { get; private set; } = "";
        public AudioSource SeaSource => _sea;
        public AudioSource VoiceSource => _voice;
        public float AmbienceGain => _sea != null ? _sea.volume : 0f;
        public bool DivineEncounterSpeaking => _divineEncounter;
        public float StoryDialogueRemainingSeconds => Mathf.Max(0, _storyAudioRemaining);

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
            _voice.gameObject.AddComponent<CharacterVoiceGain>();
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
            // Locale changes while disabled are not delivered through the event subscription.
            _dialogueCatalog = DialogueVoiceCatalog.LoadDefault();
            _campaign.RunStarted += ResetRun;
            _campaign.PlayerHealth.Damaged += OnDamaged;
            PresentationSettings.Changed += ApplyVolumes;
            GameLocalization.Changed += RefreshLanguage;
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
            _encounterRewardId = null;
            _bellIn = 8f;
            _creakIn = 5f;
            _whisperIn = 42f;
            _impactDuck = 0;
            _ambienceDb = -60f;
            EndStoryDialogue();
            ClearVoice();
            _bell.Stop();
            _creak.Stop();
            ApplyVolumes();
            if (_sea.clip != null && !_sea.isPlaying) _sea.Play();
        }

        private void Acquired(BlessingSelection selection)
        {
            // The encounter already delivered this line. Do not repeat it over the receipt.
            if (selection.RewardId != _encounterRewardId) PlayWhisper(selection.Definition.God);
        }

        public void BeginDivineEncounter(BlessingGod god, string rewardId)
        {
            if (!isActiveAndEnabled || _campaign.InHome || _campaign.PlayerHealth.IsDead || _campaign.Victory) return;
            _encounterRewardId = rewardId;
            SuspendStoryDialogue();
            PlayWhisper(god, true);
        }

        // Only explicitly matched recordings accompany dialogue. New lines stay silent until voiced.
        public void BeginDivineEncounter(BlessingGod god, string rewardId, string voiceResource, string text)
            => BeginDivineEncounter(god, rewardId, voiceResource, text, false);

        public void BeginDivineEncounter(BlessingGod god, string rewardId, string voiceResource, string text, bool player)
        {
            if (!isActiveAndEnabled || _campaign.InHome || _campaign.PlayerHealth.IsDead || _campaign.Victory) return;
            _encounterRewardId = rewardId;
            SuspendStoryDialogue();
            ClearVoice();
            _divineEncounter = true;
            _voiceContext = VoiceContext.Divine;
            var speaker = player ? DialogueVoiceCatalog.PlayerSpeaker : Whisper.Narrative.NarrativeCatalog.GodName(god);
            _activeSpeaker = speaker; _activeText = text;
            _voice.clip = _dialogueCatalog.Resolve(speaker, text);
            if (_voice.clip == null && !GameLocalization.IsEnglish && !player && !string.IsNullOrEmpty(voiceResource))
                _voice.clip = Resources.Load<AudioClip>(voiceResource);
            _voice.pitch = 1;
            _voice.panStereo = 0;
            _lastWhisper = (int)god;
            _subtitleRemaining = _voice.clip != null ? Mathf.Max(3.5f, _voice.clip.length + .35f) : 0;
            Subtitle = string.IsNullOrEmpty(text) ? "" : (player ? speaker : _campaign.DisplayGodName(god)) + "：" + text;
            _whisperIn = Between(42f, 58f);
            ApplyVolumes();
            if (_voice.clip != null) _voice.Play();
        }

        /// <returns>The exact recording's duration, or zero when this line has no recording.</returns>
        public float PlayStoryDialogue(string speaker, string text, string voiceResource = "")
            => PlayDialogue(speaker, text, voiceResource);

        /// <summary>The home portrait owns this turn; retain any interrupted investigation sentence.</summary>
        public float BeginNpcDialogue(string speaker, string text)
        {
            if (!isActiveAndEnabled || _campaign == null || !_campaign.InHome) return 0;
            EnsureSources();
            SuspendStoryDialogue();
            ClearVoice();
            _voiceContext = VoiceContext.Npc;
            _activeSpeaker = speaker; _activeText = text;
            _voice.clip = _dialogueCatalog.Resolve(speaker, text);
            _voice.pitch = 1;
            _voice.panStereo = 0;
            _subtitleRemaining = _voice.clip != null ? _voice.clip.length + .35f : 0;
            ApplyVolumes();
            if (_voice.clip != null) _voice.Play();
            return _voice.clip != null ? _voice.clip.length : 0;
        }

        public void EndNpcDialogue()
        {
            if (_voiceContext != VoiceContext.Npc) return;
            ClearVoice();
            ResumeStoryDialogue();
        }

        private float PlayDialogue(string speaker, string text, string voiceResource)
        {
            if (!isActiveAndEnabled || _campaign == null) return 0;
            EnsureSources();
            EndStoryDialogue();
            ClearVoice();
            var clip = _dialogueCatalog.Resolve(speaker, text);
            if (clip == null && !GameLocalization.IsEnglish && !string.IsNullOrEmpty(voiceResource)) clip = Resources.Load<AudioClip>(voiceResource);
            _activeSpeaker = _storySpeaker = speaker; _activeText = _storyText = text;
            _voiceContext = VoiceContext.Story;
            if (clip == null) return 0;
            _voice.clip = clip;
            _storyClip = clip;
            _storyAudioRemaining = clip.length;
            _voice.pitch = 1;
            _voice.panStereo = 0;
            _subtitleRemaining = clip.length + .35f;
            _whisperIn = Mathf.Max(8f, _whisperIn);
            ApplyVolumes();
            // Muting changes gain, not the speech clock; unmuting never restarts a sentence.
            _voice.Play();
            return clip.length;
        }

        public void SetStoryDialoguePaused(bool paused) => _storyPaused = paused;
        public void EndStoryDialogue()
        {
            _storyClip = null;
            _storySpeaker = _storyText = null;
            _storySample = 0;
            _storyAudioRemaining = 0;
            _storySuspended = false;
            _storyPaused = false;
            if (_voiceContext == VoiceContext.Story) ClearVoice();
        }

        private void SuspendStoryDialogue()
        {
            if (_voiceContext != VoiceContext.Story || string.IsNullOrEmpty(_storyText)) return;
            _storySuspended = true;
            if (_storyClip == null) { _storySample = 0; return; }
            _storySample = _voice.timeSamples;
            // Audio backends without a device may not advance timeSamples; the story clock still advances.
            if (_storySample == 0 && _storyAudioRemaining < _storyClip.length)
                _storySample = Mathf.Clamp(Mathf.RoundToInt((_storyClip.length - _storyAudioRemaining) * _storyClip.frequency),
                    0, _storyClip.samples - 1);
            _storySuspended = true;
        }

        private void ResumeStoryDialogue()
        {
            if (!_storySuspended || string.IsNullOrEmpty(_storyText)) return;
            _storySuspended = false;
            _voiceContext = VoiceContext.Story;
            _activeSpeaker = _storySpeaker; _activeText = _storyText;
            if (_storyClip == null) return;
            _voice.clip = _storyClip;
            _voice.pitch = 1;
            _voice.panStereo = 0;
            _subtitleRemaining = _storyAudioRemaining + .35f;
            if (_storyAudioRemaining <= 0) return;
            _voice.timeSamples = Mathf.Clamp(_storySample, 0, _storyClip.samples - 1);
            ApplyVolumes();
            _voice.Play();
            if (_storyPaused || _campaign.PresentationMenuOpen || _campaign.DebugPanelOpen || _campaign.SanCollapseActive)
            { _voice.Pause(); _voicePaused = true; }
        }

        public void EndDivineEncounter()
        {
            if (!_divineEncounter) return;
            ClearVoice();
            ResumeStoryDialogue();
        }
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

        private void PlayWhisper(BlessingGod god, bool encounter = false)
        {
            if (!isActiveAndEnabled || _campaign.InHome || _campaign.PlayerHealth.IsDead || _campaign.Victory ||
                (!encounter && (_campaign.Narrative?.StoryOccupiesVoice ?? false))) return;
            if (!encounter && _campaign.Narrative != null && !_campaign.Narrative.Progress.IsGodKnown(god)) return;
            var index = (int)god;
            if (index < 0 || index >= _whispers.Length) return;
            var sourceText = WhisperText(god);
            var sourceSeparator = sourceText.IndexOf('：');
            _activeSpeaker = Whisper.Narrative.NarrativeCatalog.GodName(god);
            _activeText = sourceSeparator >= 0 ? sourceText.Substring(sourceSeparator + 1) : sourceText;
            _ambientLine = true;
            var clip = LocalizedWhisper(god);
            _voice.Stop();
            _divineEncounter = encounter;
            _voiceContext = encounter ? VoiceContext.Divine : VoiceContext.Whisper;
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
            if (clip != null) _voice.Play();
        }

        private void ClearVoice()
        {
            _voice.Stop();
            _activeSpeaker = _activeText = null;
            _ambientLine = false;
            _divineEncounter = false;
            _voiceContext = VoiceContext.Whisper;
            _voicePaused = false;
            _subtitleRemaining = 0;
            Subtitle = "";
        }

        private AudioClip LocalizedWhisper(BlessingGod god)
        {
            if (!GameLocalization.IsEnglish || god == BlessingGod.DevouringMaw) return _whispers[(int)god];
            // These are the recorded ambient lines; the night subtitle historically adds a final period.
            var source = god == BlessingGod.KindledSun ? "余火未熄，向光而行。" : "别出声，它在听";
            return _dialogueCatalog.Resolve(Whisper.Narrative.NarrativeCatalog.GodName(god), source) ??
                _dialogueCatalog.Resolve(Whisper.Narrative.NarrativeCatalog.GodName(god), source + "。");
        }

        private void RefreshLanguage()
        {
            _dialogueCatalog = DialogueVoiceCatalog.LoadDefault();
            if (_voice == null) return;
            var wasActive = !string.IsNullOrEmpty(_activeSpeaker) && !string.IsNullOrEmpty(_activeText);
            var wasPaused = _voicePaused;
            if (!string.IsNullOrEmpty(_storyText))
            {
                _storyClip = _dialogueCatalog.Resolve(_storySpeaker, _storyText);
                _storySample = 0;
                _storyAudioRemaining = _storyClip != null ? _storyClip.length : 0;
            }
            if (!wasActive) return;
            _voice.Stop();
            _voice.clip = _ambientLine && _lastWhisper >= 0
                ? LocalizedWhisper((BlessingGod)_lastWhisper)
                : _dialogueCatalog.Resolve(_activeSpeaker, _activeText);
            _subtitleRemaining = _voice.clip != null ? _voice.clip.length + .35f : 0;
            _voicePaused = false;
            if (_voice.clip == null) return;
            _voice.Play();
            if (wasPaused || _campaign.PresentationMenuOpen || _campaign.DebugPanelOpen || _storyPaused)
            { _voice.Pause(); _voicePaused = true; }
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
            if (_voiceContext == VoiceContext.Npc && !_campaign.InHome) EndNpcDialogue();
            var explicitDialogue = _voiceContext == VoiceContext.Story || _voiceContext == VoiceContext.Npc;
            if ((ended && _voiceContext != VoiceContext.Story) || (_campaign.InHome && !explicitDialogue) ||
                (story && !explicitDialogue && !_divineEncounter))
            {
                if (_subtitleRemaining > 0 || _voice.isPlaying || _voicePaused) ClearVoice();
                if (ended) { _bell.Stop(); _creak.Stop(); }
                if (story) _whisperIn = Mathf.Max(8f, _whisperIn);
            }
            else
            {
                var paused = menu || _campaign.SanCollapseActive || (_voiceContext == VoiceContext.Story && _storyPaused);
                if (paused && !_voicePaused && _voice.isPlaying) { _voice.Pause(); _voicePaused = true; }
                else if (!paused && _voicePaused) { _voice.UnPause(); _voicePaused = false; }
                if (!paused)
                {
                    if (_voiceContext == VoiceContext.Story)
                        _storyAudioRemaining = Mathf.Max(0, _storyAudioRemaining - delta);
                    _subtitleRemaining = Mathf.Max(0, _subtitleRemaining - delta);
                    if (_subtitleRemaining <= 0)
                    {
                        Subtitle = "";
                        // Ambient captions expire on their own. They must not restart invisibly
                        // on a later locale change; modal and story owners end their own lines.
                        if (_voiceContext == VoiceContext.Whisper)
                        {
                            _activeSpeaker = _activeText = null;
                            _ambientLine = false;
                        }
                    }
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
            var cinematicGain = _campaign?.StartMenu?.Opening?.OwnsPresentation == true ? 0f : 1f;
            var ambient = PresentationSettings.AmbienceVolume * cinematicGain;
            _sea.volume = Gain(_ambienceDb) * ambient;
            _creak.volume = Gain(_ambienceDb - 1f) * ambient;
            _bell.volume = Gain(_ambienceDb + 2f) * ambient;
            var speakerDb = _activeSpeaker is "燧日" or "遂日" ? SunVoiceBoostDb : 0f;
            _voice.volume = Gain((_impactDuck > 0 ? -9f : -3f) + speakerDb) * PresentationSettings.VoiceVolume * cinematicGain;
        }

        private void OnDisable()
        {
            if (_bound)
            {
                _campaign.RunStarted -= ResetRun;
                if (_campaign.PlayerHealth != null) _campaign.PlayerHealth.Damaged -= OnDamaged;
                PresentationSettings.Changed -= ApplyVolumes;
                GameLocalization.Changed -= RefreshLanguage;
            }
            _bound = false;
            Bind(null);
            if (_sea == null) return;
            EndStoryDialogue();
            ClearVoice();
            _sea.Stop(); _bell.Stop(); _creak.Stop();
        }
    }
}
