using UnityEngine;
using UnityEngine.UIElements;
using Whisper.Combat;
using Whisper.Core;
using Whisper.Player;

namespace Whisper.Presentation
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class Week2CombatHudController : MonoBehaviour
    {
        [SerializeField] private CombatRoomFlow flow;
        [SerializeField] private Health playerHealth;
        [SerializeField] private SanState playerSan;

        private SanDisplayModel _sanModel;
        private Label _healthLabel;
        private Label _sanLabel;
        private Label _roomLabel;
        private Label _rewardLabel;
        private Label _choiceTitle;
        private Label _choiceDetail;
        private ProgressBar _healthBar;
        private ProgressBar _sanBar;
        private VisualElement _choiceScreen;
        private Button _choiceButton;
        private Button _bossChoiceButton;
        private PlayerAttack _attack;
        private PlayerController _controller;
        private Label _combatStatus;
        private Toggle _reducedMotion;

        private void OnEnable()
        {
            if (flow == null || playerHealth == null || playerSan == null)
            {
                Debug.LogError("Week2CombatHudController needs flow, health, and San references.", this);
                enabled = false;
                return;
            }

            var root = GetComponent<UIDocument>().rootVisualElement;
            _attack=playerHealth.GetComponent<PlayerAttack>(); _controller=playerHealth.GetComponent<PlayerController>();
            _combatStatus=root.Q<Label>("combatStatus");
            _reducedMotion=root.Q<Toggle>("reducedMotion");
            if(_reducedMotion!=null) { _reducedMotion.SetValueWithoutNotify(PlayerPrefs.GetInt("Whisper.ReducedCombatMotion",0)!=0); _reducedMotion.RegisterValueChangedCallback(OnMotionChanged); }
            _healthLabel = root.Q<Label>("healthValue");
            _sanLabel = root.Q<Label>("sanValue");
            _roomLabel = root.Q<Label>("roomStatus");
            _rewardLabel = root.Q<Label>("rewardStatus");
            _choiceTitle = root.Q<Label>("choiceTitle");
            _choiceDetail = root.Q<Label>("choiceDetail");
            _healthBar = root.Q<ProgressBar>("healthBar");
            _sanBar = root.Q<ProgressBar>("sanBar");
            _choiceScreen = root.Q<VisualElement>("choiceScreen");
            _choiceButton = root.Q<Button>("choiceButton");
            _bossChoiceButton = root.Q<Button>("bossChoiceButton");
            if (_healthLabel == null || _sanLabel == null || _roomLabel == null ||
                _rewardLabel == null || _choiceTitle == null || _choiceDetail == null ||
                _healthBar == null || _sanBar == null || _choiceScreen == null ||
                _choiceButton == null || _bossChoiceButton == null)
            {
                Debug.LogError("Week 2 combat HUD UXML is missing required elements.", this);
                enabled = false;
                return;
            }

            _sanModel = new SanDisplayModel(playerSan);
            playerHealth.Changed += RefreshHealth;
            _sanModel.Changed += RefreshSan;
            flow.Changed += RefreshFlow;
            _choiceButton.clicked += flow.PrimaryAction;
            _bossChoiceButton.clicked += flow.EnterBossRoom;
            RefreshHealth(playerHealth.Current, playerHealth.Max);
            RefreshSan();
            RefreshFlow();
        }

        private void OnDisable()
        {
            if(_reducedMotion!=null)_reducedMotion.UnregisterValueChangedCallback(OnMotionChanged);
            if (playerHealth != null)
            {
                playerHealth.Changed -= RefreshHealth;
            }

            if (_sanModel != null)
            {
                _sanModel.Changed -= RefreshSan;
                _sanModel.Dispose();
                _sanModel = null;
            }

            if (flow != null)
            {
                flow.Changed -= RefreshFlow;
            }

            if (_choiceButton != null && flow != null)
            {
                _choiceButton.clicked -= flow.PrimaryAction;
            }

            if (_bossChoiceButton != null && flow != null)
            {
                _bossChoiceButton.clicked -= flow.EnterBossRoom;
            }
        }

        private void OnMotionChanged(ChangeEvent<bool> evt) { CombatEffects.SetReducedMotion(evt.newValue); }
        private void Update()
        {
            if(_combatStatus==null || _attack==null || _controller==null)return;
            var combo=_attack.IsAttacking ? (_attack.IsSkill?"BREAKER":_attack.IsDashAttack?"RUSH":$"{_attack.ComboIndex+1}/3")+" "+_attack.Phase : "READY";
            var dash=$"{_controller.DashCharges}/{_controller.MaxDashCharges}"+(_controller.DashRechargeRemaining>0?$"  {_controller.DashRechargeRemaining:0.0}s":" READY");
            var skill=_attack.IsCharging?$"CHARGE {_attack.ChargeProgress:P0}":_attack.SkillCooldownRemaining>0?$"{_attack.SkillCooldownRemaining:0.0}s":"READY";
            _combatStatus.text=$"COMBO  {combo}     DODGE  {dash}     TIDE ANCHOR  {skill}";
        }

        private void RefreshHealth(int current, int maximum)
        {
            _healthLabel.text = $"HP {current}/{maximum}";
            _healthBar.value = maximum > 0 ? 100f * current / maximum : 0f;
            _healthLabel.EnableInClassList("stat-critical", current <= maximum * 0.3f);
        }

        private void RefreshSan()
        {
            _sanLabel.text = $"SAN {_sanModel.Current}/{_sanModel.Maximum}";
            _sanBar.value = _sanModel.Percent;
            _sanLabel.EnableInClassList("stat-critical", _sanModel.Current < BossSanGate.RequiredSan);
        }

        private void RefreshFlow()
        {
            var progress = flow.Progress;
            if (progress == null)
            {
                _choiceScreen.AddToClassList("is-hidden");
                _bossChoiceButton.AddToClassList("is-hidden");
                return;
            }

            _roomLabel.text = $"ROOM {progress.RoomNumber}   WAVE {progress.WaveNumber}/{progress.WaveCount}   ENEMIES {progress.EnemiesRemaining}";
            _rewardLabel.text = $"ROOMS CLEARED {progress.ClearedRooms}   REWARDS CLAIMED {progress.RewardsClaimed}";
            _choiceScreen.EnableInClassList("is-hidden", progress.Phase == CombatRoomPhase.Fighting);
            _bossChoiceButton.EnableInClassList("is-hidden",
                progress.Phase != CombatRoomPhase.AdvanceChoice || !flow.BossChoice.CanEnter);

            switch (progress.Phase)
            {
                case CombatRoomPhase.Reward:
                    _choiceTitle.text = "ROOM CLEARED";
                    _choiceDetail.text = "Both waves defeated. Claim the room reward once.";
                    _choiceButton.text = "CLAIM REWARD  [R]";
                    break;
                case CombatRoomPhase.AdvanceChoice:
                    _choiceTitle.text = "CHOOSE THE NEXT ROOM";
                    _choiceDetail.text = "The next combat room uses the same prototype template.";
                    _choiceButton.text = "ENTER NEXT ROOM  [R]";
                    break;
                case CombatRoomPhase.Defeat:
                    _choiceTitle.text = "THE FOG CLAIMS YOU";
                    _choiceDetail.text = "The run has ended.";
                    _choiceButton.text = "RESTART  [R]";
                    break;
                case CombatRoomPhase.BossRoom:
                    _roomLabel.text = "BOSS ROOM";
                    _choiceTitle.text = "BOSS ROOM";
                    _choiceDetail.text = "The final chamber has been reached.";
                    _choiceButton.text = "RESTART  [R]";
                    break;
            }
        }
    }
}
