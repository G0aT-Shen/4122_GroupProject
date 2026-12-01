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
        private SpriteRenderer _sparkles;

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
            pickup._icon = visual.AddComponent<SpriteRenderer>();
            pickup._texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            { name = "Blessing placeholder square", filterMode = FilterMode.Point };
            pickup._texture.SetPixel(0, 0, Color.white);
            pickup._texture.Apply();
            pickup._placeholder = Sprite.Create(pickup._texture, new Rect(0, 0, 1, 1), Vector2.one * .5f, 1);
            pickup.SetIcon(ContentIconCatalog.Deity(offer.God));
            var sparks = new GameObject("PixelFX reward motes");
            sparks.transform.SetParent(owner.transform,false); sparks.transform.localPosition=Vector3.up*.85f;
            pickup._sparkles=sparks.AddComponent<SpriteRenderer>();
            sparks.AddComponent<PixelFxSprite>().Bind("world_pickup",16);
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
            if (_sparkles != null)
            {
                _sparkles.enabled = _icon.enabled;
                _sparkles.sortingOrder = YSortRenderer.CalculateSortingOrder(transform.position.y,1000,100)+11;
            }
            if (!_icon.enabled) return;
            var age = Time.unscaledTime - _createdAt;
            var color = _tint;
            color.a *= Mathf.Clamp01(age / .22f);
            _icon.color = color;
            _icon.transform.localPosition = Vector3.up * (.85f + Mathf.Sin(age * 2f) * .045f);
            _icon.sortingOrder = YSortRenderer.CalculateSortingOrder(transform.position.y, 1000, 100) + 12;
        }

        private void OnDestroy()
        {
            if (_placeholder != null) Destroy(_placeholder);
            if (_texture != null) Destroy(_texture);
        }
    }
}
