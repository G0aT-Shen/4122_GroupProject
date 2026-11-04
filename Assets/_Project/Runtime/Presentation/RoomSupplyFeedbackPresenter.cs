using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Whisper.Levels;

namespace Whisper.Presentation
{
    /// <summary>Validates presentation receipts, never changes or repeats a transaction.</summary>
    public sealed class RoomSupplyFeedbackLedger
    {
        private readonly HashSet<string> _shownNodes = new(StringComparer.Ordinal);
        public int Count => _shownNodes.Count;
        public void Clear() => _shownNodes.Clear();
        public bool TryRecord(RoomSupplyCommit receipt)
        {
            if (string.IsNullOrEmpty(receipt.NodeId) || string.IsNullOrEmpty(receipt.OfferId) ||
                receipt.OfferId == "leave" || !Finite(receipt.HealthBefore) || !Finite(receipt.HealthAfter))
                return false;
            bool recovered = receipt.HealthAfter > receipt.HealthBefore || receipt.SanAfter > receipt.SanBefore;
            bool benefit = recovered || receipt.CoinsAfter > receipt.CoinsBefore;
            if (receipt.Kind == RoomKind.Rest ? !recovered :
                (receipt.Kind != RoomKind.Shop && receipt.Kind != RoomKind.Treasure) || !benefit) return false;
            return _shownNodes.Add(receipt.NodeId);
        }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }

    /// <summary>
    /// A short receipt for actual committed supply results. Dedicated chest, ticket and basin
    /// character artwork is intentionally not simulated by moving a static room image.
    /// </summary>
    public sealed class RoomSupplyFeedbackPresenter : MonoBehaviour
    {
        public const float ReceiptDuration = .65f;
        private DrownedPortCampaign _campaign;
        private RectTransform _root, _receipt;
        private CanvasGroup _group;
        private TextMeshProUGUI _title, _delta;
        private readonly RoomSupplyFeedbackLedger _ledger = new();
        private RoomSupplyCommit _visible;
        private float _started;
        public int ReceiptCount => _ledger.Count;
        public bool IsShowing => _receipt != null && _receipt.gameObject.activeSelf;
        public RoomSupplyCommit LastReceipt { get; private set; }

        public static RoomSupplyFeedbackPresenter Install(DrownedPortCampaign campaign)
        {
            if (campaign == null) return null;
            var existing = campaign.GetComponentInChildren<RoomSupplyFeedbackPresenter>(true);
            if (existing != null) return existing;
            var owner = new GameObject("Room Supply Receipt Canvas", typeof(RectTransform));
            owner.SetActive(false);
            owner.transform.SetParent(campaign.transform, false);
            var view = owner.AddComponent<RoomSupplyFeedbackPresenter>();
            view._campaign = campaign;
            view.BuildView();
            owner.SetActive(true);
            return view;
        }

        private void BuildView()
        {
            _root = (RectTransform)transform;
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 240;
            var scaler = gameObject.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            var panel = CanvasUi.Image("CommittedSupplyReceipt", _root, CanvasUi.Ink);
            _receipt = panel.rectTransform;
            CanvasUi.Place(_receipt, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Vector2(-190, -46), new Vector2(190, 46));
            _group = panel.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = _group.interactable = false;
            var rule = CanvasUi.Image("ReceiptRule", _receipt, CanvasUi.Brass);
            CanvasUi.Place(rule.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -2), Vector2.zero);
            _title = CanvasUi.Text("ReceiptTitle", _receipt, "", 23, CanvasUi.Paper, true);
            CanvasUi.Place(_title.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(16, -39), new Vector2(-16, -8));
            _delta = CanvasUi.Text("ReceiptDelta", _receipt, "", 21, CanvasUi.Brass);
            CanvasUi.Place(_delta.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(16, -82), new Vector2(-16, -40));
            Hide();
        }

        private void OnEnable()
        {
            if (_campaign == null) return;
            _campaign.SupplyCommitted += Received;
            _campaign.RunStarted += ResetReceipts;
        }
        private void OnDisable()
        {
            if (_campaign != null)
            {
                _campaign.SupplyCommitted -= Received;
                _campaign.RunStarted -= ResetReceipts;
            }
            Hide();
        }
        private void ResetReceipts() { _ledger.Clear(); LastReceipt = default; Hide(); }

        private void Received(RoomSupplyCommit receipt)
        {
            if (!_ledger.TryRecord(receipt)) return;
            LastReceipt = receipt;
            // San collapse can synchronously replace the room during a valid purchase.
            // The receipt remains true, but must never appear over a different room.
            if (!CanDisplay(receipt)) { Hide(); return; }
            _visible = receipt;
            _started = Time.unscaledTime;
            _title.text = receipt.Kind switch
            {
                RoomKind.Shop => GameLocalization.IsEnglish ? "Purchase complete" : "交易完成",
                RoomKind.Treasure => GameLocalization.IsEnglish ? "Supplies collected" : "遗箱物资已领取",
                _ => GameLocalization.IsEnglish ? "Rest complete" : "休整完成"
            };
            var parts = new List<string>();
            float health = receipt.HealthAfter - receipt.HealthBefore;
            int san = receipt.SanAfter - receipt.SanBefore, coins = receipt.CoinsAfter - receipt.CoinsBefore;
            if (!Mathf.Approximately(health, 0)) parts.Add("HP " + Signed(health));
            if (san != 0) parts.Add("San " + Signed(san));
            if (coins != 0) parts.Add((GameLocalization.IsEnglish ? "Coins " : "铜币 ") + Signed(coins));
            _delta.text = string.Join("   ·   ", parts);
            _group.alpha = CombatEffects.ReducedMotion ? 1 : 0;
            _receipt.gameObject.SetActive(true);
            PlaceReceipt(0);
        }

        private bool CanDisplay(RoomSupplyCommit receipt) => _campaign != null &&
            _campaign.CurrentNodeId == receipt.NodeId && !_campaign.InHome &&
            !_campaign.SanCollapseActive && !_campaign.SanRecoveryVisit &&
            _campaign.PlayerHealth != null && !_campaign.PlayerHealth.IsDead;

        private void LateUpdate()
        {
            if (!IsShowing) return;
            float age = Time.unscaledTime - _started;
            if (!CanDisplay(_visible) || age >= ReceiptDuration) { Hide(); return; }
            _group.alpha = CombatEffects.ReducedMotion ? 1 :
                Mathf.Min(Mathf.Clamp01(age / .12f), Mathf.Clamp01((ReceiptDuration - age) / .12f));
            PlaceReceipt(CombatEffects.ReducedMotion ? 0 : Mathf.Clamp01(age / ReceiptDuration) * 4);
        }

        private void PlaceReceipt(float rise)
        {
            if (_root == null || _receipt == null) return;
            Vector2 screen = new Vector2(Screen.width * .5f, Screen.height * .24f);
            var camera = _campaign.RoomCamera;
            if (camera != null)
            {
                var world = camera.WorldToScreenPoint(_visible.WorldPosition);
                if (world.z > 0) screen = new Vector2(world.x, world.y + Screen.height * .12f);
            }
            var safe = Screen.safeArea;
            screen.x = Mathf.Clamp(screen.x, safe.xMin + safe.width * .16f, safe.xMax - safe.width * .16f);
            screen.y = Mathf.Clamp(screen.y, safe.yMin + safe.height * .16f, safe.yMax - safe.height * .16f);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, null, out var local))
                _receipt.anchoredPosition = local + new Vector2(0, rise);
        }

        private void Hide()
        {
            if (_receipt != null) _receipt.gameObject.SetActive(false);
            if (_group != null) _group.alpha = 0;
        }
        private static string Signed(float value) => value > 0 ? "+" + value.ToString("0.#") : value.ToString("0.#");
    }
}
