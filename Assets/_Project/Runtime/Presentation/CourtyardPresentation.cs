using System;
using System.Collections.Generic;
using UnityEngine;
using Whisper.Levels;
using Whisper.Player;

namespace Whisper.Presentation
{
    public sealed class CourtyardPresentation : MonoBehaviour
    {
        [Serializable] private sealed class Cutout { public string asset; public float[] pixel; public float footY; public bool @fixed; }
        [Serializable] private sealed class Layout { public Cutout[] occluders; public Vector2[] lamps, water; }
        private sealed class Occlusion { public SpriteRenderer renderer; public ForegroundOccluder2D fade; public float footY; public bool fixedOrder; }
        private sealed class Animation { public SpriteRenderer renderer; public Sprite[] frames; public float interval, phase; }
        private sealed class Place { public string id, hint; public Vector2 point; public float radius; public bool used; }
        private readonly List<Occlusion> _occluders = new();
        private readonly List<Animation> _animations = new();
        private readonly List<Place> _places = new();
        private readonly List<SpriteRenderer> _lampPools = new();
        private DrownedPortCampaign _campaign;
        private PlayerController _controller;
        private Transform _player;
        private SpriteRenderer _exit;
        private Place _nearest;
        private float _artScale;
        private PhysicsMaterial2D _stone;
        public string InteractionHint => _nearest?.hint;
        public readonly struct InteractionPoint
        {
            public readonly string Id, Label;
            public readonly Vector2 Position;
            public readonly float Radius;
            public readonly bool Used;
            public InteractionPoint(string id, string label, Vector2 point, float radius, bool used)
            { Id = id; Label = label; Position = point; Radius = radius; Used = used; }
        }
        public IEnumerable<InteractionPoint> InteractionPoints
        {
            get
            {
                foreach (var place in _places)
                    yield return new InteractionPoint(place.id, place.hint, transform.TransformPoint(place.point), place.radius, place.used);
            }
        }

        public void Initialize(DrownedPortCampaign campaign, GameObject player, float artScale)
        {
            _campaign = campaign; _player = player.transform; _controller = player.GetComponent<PlayerController>();
            _artScale = artScale;
            var layered = GetComponent<EntranceRoomArtwork>();
            if (layered != null) layered.BindPlayer(_player);
            else
            {
                var ground = transform.Find("ground").GetComponent<SpriteRenderer>();
                var crisp = Resources.Load<Sprite>("Courtyard/ground");
                if (crisp != null) ground.sprite = crisp;
            }
            var asset = Resources.Load<TextAsset>("Courtyard/layout");
            if (asset == null) return;
            var layout = JsonUtility.FromJson<Layout>(asset.text);
            foreach (var cut in layout.occluders)
            {
                if (layered != null) break;
                var renderer = Create(cut.asset, ToWorld(new Vector2(cut.pixel[0], cut.pixel[1])), Vector3.one * artScale, Color.white, 3000);
                var foot = ToWorld(new Vector2(0, cut.footY)).y;
                renderer.sortingOrder = cut.@fixed ? 3000 : YSortRenderer.CalculateSortingOrder(foot, 1000, 100) + 1;
                var fade = renderer.gameObject.AddComponent<ForegroundOccluder2D>();
                fade.Configure(1, .42f, 6);
                _occluders.Add(new Occlusion { renderer = renderer, fade = fade, footY = foot, fixedOrder = cut.@fixed });
            }
            var flames = Frames("flame", 4);
            for (var i = 0; i < layout.lamps.Length; i++)
            {
                var point = ToWorld(layout.lamps[i]);
                _lampPools.Add(Create("lamp_pool", point, Vector3.one * 2.8f, new Color(1, 1, 1, .65f), -55));
                var flame = Create("flame_0", point, Vector3.one * .68f, Color.white, 3100);
                _animations.Add(new Animation { renderer = flame, frames = flames, interval = .18f, phase = i * .73f });
            }
            var ripples = Frames("ripple", 6);
            for (var i = 0; i < layout.water.Length; i++)
            {
                var ripple = Create("ripple_0", ToWorld(layout.water[i]), new Vector3(1.4f, .8f, 1), new Color(1, 1, 1, .38f), -65);
                _animations.Add(new Animation { renderer = ripple, frames = ripples, interval = .26f, phase = i * .43f });
            }
            AddPlace("altar", new Vector2(644, 485), 1.75f, "E · 调查潮蚀祭印");
            AddPlace("cargo", new Vector2(284, 499), 1.25f, "E · 调查搁浅货箱");
            AddPlace("lamp", new Vector2(492, 675), 1.25f, "E · 调整煤气灯芯");
            AddPlace("exit", new Vector2(873, 370), 1.4f, "E · 检查后门");
            AddPlace("harbor", new Vector2(861, 616), 1.25f, "E · 查看港口入口");
            _exit = Create("exit", ToWorld(new Vector2(873, 370)), new Vector3(1.8f, 1.8f, 1), Color.white, 800);
            _stone = new PhysicsMaterial2D("Courtyard wet stone") { friction = 0, bounciness = 0 };
            foreach (var collider in GetComponentsInChildren<Collider2D>())
            {
                if (collider.isTrigger) continue;
                collider.sharedMaterial = _stone;
                if (collider is EdgeCollider2D edge) edge.edgeRadius = .025f;
            }
        }

        private Vector2 ToWorld(Vector2 pixel) => new Vector2(pixel.x - 640, 410 - pixel.y) * (_artScale / 16f);
        private SpriteRenderer Create(string asset, Vector2 point, Vector3 scale, Color color, int order)
        {
            var child = new GameObject(asset);
            child.transform.SetParent(transform, false);
            child.transform.localPosition = point;
            child.transform.localScale = scale;
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = Resources.Load<Sprite>("Courtyard/" + asset);
            renderer.color = color; renderer.sortingOrder = order;
            return renderer;
        }
        private static Sprite[] Frames(string name, int count)
        {
            var frames = new Sprite[count];
            for (var i = 0; i < count; i++) frames[i] = Resources.Load<Sprite>("Courtyard/" + name + "_" + i);
            return frames;
        }
        private void AddPlace(string id, Vector2 pixel, float radius, string hint)
        {
            var point = ToWorld(pixel);
            _places.Add(new Place { id = id, point = point, radius = radius, hint = hint });
        }
        private void ResolveNearest()
        {
            _nearest = null;
            var distance = float.MaxValue;
            foreach (var place in _places)
            {
                var d = Vector2.Distance(_player.position, place.point);
                if (d <= place.radius && d < distance) { _nearest = place; distance = d; }
            }
        }
        private void Update()
        {
            if (_player == null || _campaign == null) return;
            ResolveNearest();
            foreach (var occlusion in _occluders)
            {
                var head = _player.position + Vector3.up * 1.4f;
                var torso = _player.position + Vector3.up * .8f;
                var behind = occlusion.fixedOrder || _player.position.y > occlusion.footY;
                occlusion.fade.SetOccluded(behind && (occlusion.renderer.bounds.Contains(head) || occlusion.renderer.bounds.Contains(torso)));
            }
            foreach (var animation in _animations)
                animation.renderer.sprite = animation.frames[(int)((Time.time + animation.phase) / animation.interval) % animation.frames.Length];
            _exit.color = _campaign.RoomCleared ? new Color(.58f, .85f, .72f, 1) : new Color(.75f, .52f, .34f, .55f);
            foreach (var place in _places)
                if (place.id == "exit") place.hint = _campaign.RoomCleared ? "E · 选择下一间房" : "后门封闭 · 先调查中央祭印";
        }
        public bool TryInteract()
        {
            if (_controller == null || !_controller.ControlsEnabled) return false;
            ResolveNearest();
            if (_nearest == null) return false;
            switch (_nearest.id)
            {
                case "altar":
                    if (!_campaign.RoomCleared) _campaign.OpenBlessingReward();
                    else _campaign.ShowNotice("祭印已回应。后门通往潮蚀教区。", 3);
                    break;
                case "cargo":
                    if (_campaign.Narrative != null) _campaign.Narrative.ExamineEvidence("evidence_catch_ledger");
                    else _campaign.ShowNotice(_nearest.used ? "货箱已调查。潮湿的封蜡上刻着同一枚祭印。" : "货箱里只剩浸透的航海日志：『听到钟声后，别回头。』", 4.5f);
                    _nearest.used = true;
                    break;
                case "lamp":
                    _nearest.used = true;
                    if (_lampPools.Count > 1) _lampPools[1].color = Color.white;
                    _campaign.ShowNotice("灯芯已调稳。暖光照亮了后门的方向。", 3.5f);
                    break;
                case "exit":
                    if (_campaign.RoomCleared) _campaign.TryOpenRoomChoice();
                    else _campaign.ShowNotice("门上的封印尚未解除，先调查庭院中央的祭印。", 3);
                    break;
                case "harbor": _campaign.ShowNotice("涨潮封住了来路。沿庭院前往上方后门。", 3); break;
            }
            var visual = _player.GetComponentInChildren<CA01CharacterVisual>();
            if (visual != null && _controller.ControlsEnabled) visual.PlayInteract();
            return true;
        }
        private void OnDestroy() { if (_stone != null) Destroy(_stone); }
    }
}
