using UnityEngine;
using Whisper.Blessings;
using Whisper.Levels;

namespace Whisper.Presentation
{
    /// <summary>Authored divine emblem for a prepared reward; never opens or claims it by itself.</summary>
    public sealed class WorldBlessingPickup : MonoBehaviour
    {
        private DrownedPortCampaign _campaign;
        private SpriteRenderer _icon;
        private Sprite _placeholder;
        private Texture2D _texture;
        private Color _tint;
        private float _createdAt;
        public const float AppearanceSeconds = .55f;
        public bool AppearanceComplete => CombatEffects.ReducedMotion || Time.unscaledTime - _createdAt >= AppearanceSeconds;

        public BlessingOffer Offer { get; private set; }
        public BlessingGod God => Offer.God;
        public bool IsVisible => _icon != null && _icon.enabled && gameObject.activeInHierarchy;
        public SpriteRenderer IconRenderer => _icon;

        public static WorldBlessingPickup Create(DrownedPortCampaign campaign, Transform room,
            BlessingOffer offer, Vector3 position)
        {
            var owner = new GameObject("World blessing pickup");
            owner.transform.SetParent(room, false);
            owner.transform.position = position;
            var pickup = owner.AddComponent<WorldBlessingPickup>();
            pickup._campaign = campaign;
            pickup.Offer = offer;
            pickup._createdAt = Time.unscaledTime;
            pickup._tint = GodColor(offer.God);
            var visual = new GameObject("Replaceable deity icon");
            visual.transform.SetParent(owner.transform, false);
            visual.transform.localPosition = Vector3.up * .85f;
            visual.transform.localScale = Vector3.one * .75f;
            pickup._icon = visual.AddComponent<SpriteRenderer>();
            pickup._texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            { name = "Blessing placeholder square", filterMode = FilterMode.Point };
            pickup._texture.SetPixel(0, 0, Color.white);
            pickup._texture.Apply();
            pickup._placeholder = Sprite.Create(pickup._texture, new Rect(0, 0, 1, 1), Vector2.one * .5f, 1);
            pickup.SetIcon(ContentIconCatalog.Deity(offer.God));
            pickup.Refresh();
            return pickup;
        }

        public static Color GodColor(BlessingGod god) => god switch
        {
            BlessingGod.KindledSun => new Color32(232, 166, 77, 255),
            BlessingGod.MutedNight => new Color32(141, 188, 222, 255),
            _ => new Color32(194, 83, 132, 255)
        };

        /// <summary>Change artwork without changing the reward or interaction.</summary>
        public void SetIcon(Sprite icon)
        {
            if (_icon == null) return;
            _icon.sprite = icon != null ? icon : _placeholder;
            _tint = icon != null ? Color.white : GodColor(Offer.God);
            // Keep the authored square canvas at the existing 0.75 world-unit footprint.
            _icon.transform.localScale = icon != null
                ? Vector3.one * (.75f / Mathf.Max(icon.bounds.size.x, icon.bounds.size.y))
                : Vector3.one * .75f;
            Refresh();
        }

        private void LateUpdate() => Refresh();

        private void Refresh()
        {
            if (_icon == null || _campaign == null) return;
            _icon.enabled = _campaign.isActiveAndEnabled && _campaign.BlessingRewardReady &&
                ReferenceEquals(_campaign.PreparedBlessingReward, Offer) && !_campaign.InHome &&
                !_campaign.PlayerHealth.IsDead && !_campaign.Victory && !_campaign.BlessingChoiceOpen &&
                !_campaign.BlessingPresentationActive && !_campaign.RoomChoiceOpen && !_campaign.RoomSupplyOpen &&
                !_campaign.PresentationMenuOpen && !_campaign.DebugPanelOpen &&
                !(_campaign.Narrative?.MenuOpen ?? false) && !(_campaign.Narrative?.Travelling ?? false);
            if (!_icon.enabled) return;
            var age = Time.unscaledTime - _createdAt;
            var color = _tint;
            float progress = CombatEffects.ReducedMotion ? 1 : Mathf.Clamp01(age / AppearanceSeconds);
            color.a *= Mathf.Clamp01(progress * 2);
            _icon.color = color;
            // One rise and settle, with a stable final anchor. No perpetual bob or flashing.
            _icon.transform.localPosition = Vector3.up * (Mathf.Lerp(.5f, .85f, Mathf.SmoothStep(0,1,progress)) +
                (CombatEffects.ReducedMotion ? 0 : Mathf.Sin(progress * Mathf.PI) * .08f));
            _icon.sortingOrder = YSortRenderer.CalculateSortingOrder(transform.position.y, 1000, 100) + 12;
        }

        private void OnDestroy()
        {
            if (_placeholder != null) Destroy(_placeholder);
            if (_texture != null) Destroy(_texture);
        }
    }
}
