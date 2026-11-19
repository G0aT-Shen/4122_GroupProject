using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using Whisper.Narrative;

namespace Whisper.Presentation
{
    public sealed partial class HomeFacilityController
    {
        private NpcConversationCanvasView _conversation;
        private Sprite _doctorPortrait, _ferrymanPortrait;
        private string _conversationNpc;
        private DoctorRecordConversationCatalog _recordConversations;
        private IReadOnlyList<DoctorRecordConversationCatalog.Line> _recordLines;
        private int _recordLineIndex;
        private Sprite _natePortrait;
        private Coroutine _npcVoiceRoutine;
        public bool ConversationOpen => _conversation != null && _conversation.IsOpen;
        public NpcConversationCanvasView ConversationView => _conversation;

        /// <summary>Only actual NPC world interactions use this gate; furniture opens its information page directly.</summary>
        public void OpenNpc(string npcId)
        {
            if (_bridge == null || !_bridge.InHome || MenuOpen) return;
            var doctor = npcId == "doctor" || npcId == "clinic";
            if (!doctor && npcId != "ferryman" && npcId != "pier") return;
            _conversationNpc = doctor ? "doctor" : "ferryman";
            var portrait = doctor ? _doctorPortrait : _ferrymanPortrait;
            if (portrait == null)
            {
                portrait = Resources.Load<Sprite>(doctor ? "UI/Npcs/doctor-portrait" : "UI/Npcs/ferryman-portrait");
                if (doctor) _doctorPortrait = portrait; else _ferrymanPortrait = portrait;
            }
            if (portrait == null)
            {
                Debug.LogError("NPC portrait is unavailable: " + _conversationNpc, this);
                return;
            }
            if (_conversation == null) _conversation = NpcConversationCanvasView.Create(transform);
            _view.Close();
            ShowNpcGreeting();
            _bridge.Campaign.ConsumePresentationInput();
            MenuChanged?.Invoke();
        }

        private void ShowNpcGreeting()
        {
            _recordLines = null;
            var doctor = _conversationNpc == "doctor";
            var portrait = doctor ? _doctorPortrait : _ferrymanPortrait;
            _conversation.Show(portrait, doctor ? "骸 · 鸟嘴医师" : "鸦 · 摆渡人", NpcDialogue(doctor),
                doctor ? "义体改造" : "查看出发准备", ContinueNpc, CancelNpc,
                doctor && Progress.HasArchive(NarrativeCatalog.MedicalNotes) ? AskAboutMedicalRecords : null);
            QueueVisibleNpcVoice(doctor ? "骸" : "鸦", _conversation.DialogueText.text);
        }

        private void AskAboutMedicalRecords()
        {
            if (_bridge == null || !_bridge.InHome || _conversationNpc != "doctor" || !Progress.HasArchive(NarrativeCatalog.MedicalNotes))
            { Close(); return; }
            _recordConversations ??= DoctorRecordConversationCatalog.LoadDefault();
            _recordLines = _recordConversations.AvailableLines(Progress.State);
            _recordLineIndex = 0;
            ShowRecordLine();
        }

        private void ShowRecordLine()
        {
            if (_recordLines == null || _recordLineIndex >= _recordLines.Count) { ShowNpcGreeting(); return; }
            var line = _recordLines[_recordLineIndex];
            var player = line.speaker == DialogueVoiceCatalog.PlayerSpeaker;
            if (player && _natePortrait == null)
            {
                var texture = Resources.Load<Texture2D>(DivineBlessingCanvasView.PlayerPortraitResource);
                if (texture != null) _natePortrait = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f));
            }
            _conversation.Show(player ? _natePortrait : _doctorPortrait, player ? "奈特·沃德" : "骸 · 鸟嘴医师", line.text,
                _recordLineIndex + 1 < _recordLines.Count ? "继续" : "返回交谈", ContinueRecordLine, CancelRecordConversation);
            QueueVisibleNpcVoice(line.speaker, line.text);
            _bridge.Campaign.ConsumePresentationInput();
        }

        private void ContinueRecordLine()
        {
            if (_bridge == null || !_bridge.InHome) { Close(); return; }
            _recordLineIndex++;
            ShowRecordLine();
        }

        private void CancelRecordConversation()
        {
            if (_bridge == null || !_bridge.InHome) { Close(); return; }
            ShowNpcGreeting();
            _bridge.Campaign.ConsumePresentationInput();
        }

        private string NpcDialogue(bool doctor)
        {
            var state = Progress.State;
            if (state.StoryStage == NarrativeStoryStage.Sealed)
                return doctor ? "铜屑卡在指缝里。先把手摊开。" : "岸上那根铜管不响了。雾还在。";
            if (state.StoryStage == NarrativeStoryStage.FatherDeath)
                return doctor ? "验视纸放远些。你一直攥着它。" : "这一趟，船上少了一个等着回来的人。";
            if (doctor) return state.BossDefeated ? "袖口全是盐。脉还稳着。" :
                state.DeathCount > 0 ? "眼底全是血丝。脉倒很稳。" : "肉还是热的。铁已经凉了。";
            return state.BossDefeated ? "水退了。底下好像还有钟声。" :
                _bridge.Departure?.AwaitingDeparture == true ? "缆绳绷得紧。船头倒一直朝雾里晃。" :
                "绳还系着。雾里像有人等你。";
        }

        private void ContinueNpc()
        {
            var page = _conversationNpc == "doctor" ? "clinic" : "pier";
            _conversationNpc = null;
            if (_bridge == null || !_bridge.InHome) { Close(); return; }
            // A second mouse click cannot activate a facility action under the dialogue button.
            _nextCommandTime = Time.unscaledTime + NpcConversationCanvasView.InputHandoffDuration;
            OpenPage(page);
        }

        private void CancelNpc()
        {
            EndNpcVoice();
            _recordLines = null;
            _conversationNpc = null;
            _bridge?.Campaign?.ConsumePresentationInput();
            MenuChanged?.Invoke();
        }

        private void EndNpcVoice()
        {
            if (_npcVoiceRoutine != null) StopCoroutine(_npcVoiceRoutine);
            _npcVoiceRoutine = null;
            if (_bridge != null && _bridge.Campaign != null) _bridge.Campaign.Soundscape?.EndNpcDialogue();
        }

        private void QueueVisibleNpcVoice(string speaker, string text)
        {
            EndNpcVoice();
            _npcVoiceRoutine = StartCoroutine(VoiceAfterWindow(speaker, text));
        }

        private IEnumerator VoiceAfterWindow(string speaker, string text)
        {
            // Allow the portrait/dialogue Canvas to render before starting the recording.
            yield return null;
            _npcVoiceRoutine = null;
            if (ConversationOpen && _conversation.DialogueText.text == text && _bridge.InHome)
                _bridge.Campaign.Soundscape?.BeginNpcDialogue(speaker, text);
        }

        private void ReleaseConversationPortrait()
        { if (_natePortrait != null) { Destroy(_natePortrait); _natePortrait = null; } }
    }
}
