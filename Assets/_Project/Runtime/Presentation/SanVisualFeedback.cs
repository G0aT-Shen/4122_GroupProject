using UnityEngine;
using Whisper.Levels;
using Whisper.Core;
using System.Collections.Generic;

namespace Whisper.Presentation
{
    /// <summary>Sanity feedback with opaque, animated apparitions whose attacks cause no gameplay effects.</summary>
    public sealed class SanVisualFeedback : MonoBehaviour
    {
        private sealed class Vision
        {
            public SpriteRenderer Renderer;
            public SpriteRenderer Mist;
            public SanApparitionActor Actor;
            public SanApparitionAnimation Animation;
            public float Age, Lifetime, NextFacingAt;
            public int ArtIndex, Facing;
        }
        private static readonly string[] ArtNames = { "drowned_ghost", "impossible_witness" };
        // Front, left side, back, right side. Every view is its own authored sprite.
        private static readonly string[] Directions = { "s", "sw", "w", "nw", "n", "ne", "e", "se" };
        private const float FacingRefreshSeconds = .2f;
        private DrownedPortCampaign _campaign;
        private UnityEngine.UI.RawImage _vignette;
        private UnityEngine.UI.RawImage _tunnel;
        private UnityEngine.UI.Image _collapseShade;
        private Sprite[] _art;
        private readonly Sprite[,] _directionalArt = new Sprite[2, 8];
        private readonly Vision[] _visions = new Vision[2];
        private string _node;
        private float _nextVision = 1.2f;
        private int _sequence, _artSequence;
        private GameObject _placementRoom;
        private RoomNavigation2D _navigation;
        private RoomPathfinder _fallbackFloor;
        private float _nextGeometryRefresh;
        private EntranceLayerOccluder[] _foreground = System.Array.Empty<EntranceLayerOccluder>();
        private Health[] _actors = System.Array.Empty<Health>();
        private Collider2D[] _roomTriggers = System.Array.Empty<Collider2D>();
        private readonly List<Collider2D> _placementOverlaps = new();
        private static readonly Vector2[] VisionSlots = CreateVisionSlots();
        public const float ApparitionFootRadius = .55f;
        public float VignetteStrength { get; private set; }
        public float TunnelStrength { get; private set; }
        public int ActiveVisionCount
        {
            get { var count = 0; foreach (var vision in _visions) if (vision?.Renderer != null && vision.Renderer.enabled) count++; return count; }
        }

        public static SanVisualFeedback Install(DrownedPortCampaign campaign)
        {
            var existing = campaign.GetComponentInChildren<SanVisualFeedback>(true);
            if (existing != null) return existing;
            var owner = new GameObject("San peripheral vision", typeof(RectTransform));
            owner.transform.SetParent(campaign.transform, false);
            var effect = owner.AddComponent<SanVisualFeedback>();
            effect._campaign = campaign;
            effect.Build();
            return effect;
        }

        private void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50; // Room labels and every HUD control remain above this layer.
            var rect = CanvasUi.Rect("Peripheral falloff", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _vignette = rect.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            _vignette.raycastTarget = false;
            var edge = PixelVfxLibrary.Load("san_vignette");
            var tunnel = PixelVfxLibrary.Load("san_tunnel");
            _vignette.texture = edge != null && edge.Length > 0 ? edge[0].texture : null;
            if (edge != null && edge.Length > 0)
            {
                var r=edge[0].textureRect; var t=edge[0].texture;
                _vignette.uvRect=new Rect(r.x/t.width,r.y/t.height,r.width/t.width,r.height/t.height);
            }
            _vignette.color = Color.clear;
            var tunnelRect = CanvasUi.Rect("Madness narrowed field", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _tunnel = tunnelRect.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            _tunnel.raycastTarget = false; _tunnel.texture = tunnel != null && tunnel.Length > 0 ? tunnel[0].texture : null; _tunnel.color = Color.clear;
            if (tunnel != null && tunnel.Length > 0)
            {
                var r=tunnel[0].textureRect; var t=tunnel[0].texture;
                _tunnel.uvRect=new Rect(r.x/t.width,r.y/t.height,r.width/t.width,r.height/t.height);
            }
            _collapseShade = CanvasUi.Image("San loss of awareness", transform, Color.clear);
            _collapseShade.raycastTarget = false;
            var shadeRect = _collapseShade.rectTransform;
            shadeRect.anchorMin = Vector2.zero; shadeRect.anchorMax = Vector2.one;
            shadeRect.offsetMin = shadeRect.offsetMax = Vector2.zero;
            _art = new[] { Resources.Load<Sprite>("SanVisions/drowned_ghost"), Resources.Load<Sprite>("SanVisions/impossible_witness") };
            for (var type = 0; type < ArtNames.Length; type++)
                for (var direction = 0; direction < Directions.Length; direction++)
                    _directionalArt[type, direction] = Resources.Load<Sprite>("SanVisions/" + ArtNames[type] + "_" + Directions[direction]);
            // This Resources material explicitly retains the 2D unlit shader in builds. Only apparitions use it.
            var apparitionMaterial = Resources.Load<Material>("SanVisions/apparition_unlit");
            for (var i = 0; i < _visions.Length; i++)
            {
                var root = new GameObject("San apparition actor " + (i + 1));
                root.transform.SetParent(_campaign.transform, false);
                var go = new GameObject("Harmless San apparition " + (i + 1));
                go.transform.SetParent(root.transform, false);
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sharedMaterial = apparitionMaterial;
                renderer.enabled = false;
                var animation = go.AddComponent<SanApparitionAnimation>();
                var actor = root.AddComponent<SanApparitionActor>();
                var fog = new GameObject("Apparition mist veil");
                fog.transform.SetParent(root.transform, false);
                fog.transform.localPosition = Vector3.up * 1.55f;
                var mist = fog.AddComponent<SpriteRenderer>();
                mist.sharedMaterial = apparitionMaterial;
                fog.AddComponent<PixelFxSprite>().Bind("room_mist", 8);
                if (mist.sprite != null)
                {
                    var size = mist.sprite.bounds.size;
                    fog.transform.localScale = new Vector3(2.6f / size.x, 3.55f / size.y, 1f);
                }
                _visions[i] = new Vision { Renderer = renderer, Mist = mist, Actor = actor, Animation = animation };
                root.SetActive(false);
            }
        }

        public static bool AllowsApparitions(string roomType, int san, SanEffectIntensity intensity) =>
            intensity != SanEffectIntensity.Off && san < 50 &&
            (roomType == "combat" || roomType == "elite" || roomType == "boss");

        /// <summary>Returns S, SW, W, NW, N, NE, E, SE as indices 0–7 in world XY.</summary>
        public static int FacingDirection(Vector2 towardPlayer, int previous = -1)
        {
            var hasPrevious = previous >= 0 && previous < 8;
            if (towardPlayer.sqrMagnitude < .01f) return hasPrevious ? previous : 0;
            var angle = Mathf.Repeat(Mathf.Atan2(-towardPlayer.x, -towardPlayer.y) * Mathf.Rad2Deg, 360);
            // Hold a view until the player is 7.5 degrees past its sector boundary.
            if (hasPrevious && Mathf.Abs(Mathf.DeltaAngle(previous * 45f, angle)) <= 30f) return previous;
            return Mathf.FloorToInt((angle + 22.5f) / 45f) % 8;
        }

        private void Update()
        {
            GameLocalization.UpdateSanText(this, _campaign != null && _campaign.PlayerSan != null &&
                !_campaign.InHome && _campaign.StartMenu?.IsOpen != true &&
                _campaign.PlayerSan.Current < 50 && PresentationSettings.SanIntensity == SanEffectIntensity.Medium);
            if (_campaign == null || _vignette == null) return;
            var modal = _campaign.SanRecoveryVisit || _campaign.InHome || _campaign.PlayerHealth.IsDead || _campaign.Victory ||
                _campaign.PresentationMenuOpen || _campaign.RoomChoiceOpen || _campaign.RoomSupplyOpen ||
                _campaign.BlessingChoiceOpen || _campaign.BlessingPresentationActive || _campaign.DebugPanelOpen || (_campaign.Narrative?.MenuOpen ?? false) ||
                (_campaign.Narrative?.Travelling ?? false);
            var san = _campaign.SanCollapseActive ? 0 : _campaign.PlayerSan.Current;
            var intensity = PresentationSettings.SanIntensity;
            var collapse = _campaign.SanCollapseActive && intensity != SanEffectIntensity.Off;
            var progress = _campaign.SanCollapseProgress;
            var collapseEnvelope = Mathf.Min(Mathf.SmoothStep(0, 1, progress / .2f), Mathf.SmoothStep(0, 1, (1 - progress) / .35f));
            _collapseShade.color = new Color(.015f, .022f, .028f, collapse ? collapseEnvelope * (intensity == SanEffectIntensity.Low ? .18f : .38f) : 0);
            var target = modal ? 0 : SanFeedbackModel.Strength(san, intensity);
            VignetteStrength = modal || intensity == SanEffectIntensity.Off ? 0 :
                Mathf.MoveTowards(VignetteStrength, target, Time.unscaledDeltaTime * 2.7f);
            _vignette.color = new Color(1, 1, 1, VignetteStrength * .94f);
            var tunnelTarget = !modal && intensity == SanEffectIntensity.Medium && san < 25 ? .84f : 0;
            TunnelStrength = modal || intensity != SanEffectIntensity.Medium ? 0 : Mathf.MoveTowards(TunnelStrength, tunnelTarget, Time.unscaledDeltaTime * 2.7f);
            _tunnel.color = new Color(1, 1, 1, TunnelStrength);
            if (_node != _campaign.CurrentNodeId)
            {
                _node = _campaign.CurrentNodeId; HideVisions(); _sequence = _artSequence = 0;
            }
            if (modal || _campaign.SanCollapseActive || !AllowsApparitions(_campaign.CurrentRoom, san, intensity))
            { HideVisions(); return; }
            var delta = Time.deltaTime;
            PreparePlacementGeometry();
            var limit = san < 25 ? 2 : 1;
            for (var i = limit; i < _visions.Length; i++) HideVision(_visions[i]);
            foreach (var vision in _visions)
            {
                if (!vision.Renderer.enabled) continue;
                vision.Age += delta;
                if (vision.Age >= vision.Lifetime) { HideVision(vision); continue; }
                // The creature stays solid beneath a local veil; the mist follows the same depth as its body.
                vision.Actor.Tick(delta, _campaign.PlayerObject.transform.position);
                UpdateVisionSorting(vision, intensity);
                if (vision.Age >= vision.NextFacingAt)
                {
                    vision.NextFacingAt = vision.Age + FacingRefreshSeconds;
                    ApplyFacing(vision, false);
                }
                vision.Animation.Tick(delta, vision.Actor.MoveSpeed01, (int)vision.Actor.State, vision.Actor.ActionProgress);
            }
            _nextVision -= delta;
            if (_nextVision > 0) return;
            _nextVision = san < 25 ? 4.8f : 7.5f;
            for (var i = 0; i < limit; i++)
                if (!_visions[i].Renderer.enabled)
                {
                    if (!TryShow(_visions[i])) _nextVision = .45f;
                    break;
                }
        }

        private static Vector2[] CreateVisionSlots()
        {
            var slots = new List<Vector2>();
            // Search the lit play field first, rather than the outer walls/water at viewport x=.18/.82.
            foreach (var y in new[] { .38f, .46f, .3f, .54f, .62f })
                foreach (var x in new[] { .36f, .64f, .44f, .56f, .28f, .72f, .5f }) slots.Add(new Vector2(x, y));
            return slots.ToArray();
        }

        private bool TryShow(Vision vision)
        {
            var camera = _campaign.RoomCamera;
            if (camera == null) return false;
            var artIndex = _artSequence % _art.Length;
            var art = _directionalArt[artIndex, 0] ?? _art[artIndex] ?? _art[0];
            if (art == null) return false;
            PreparePlacementGeometry();
            for (var attempt = 0; attempt < VisionSlots.Length; attempt++)
            {
                var slot = VisionSlots[_sequence++ % VisionSlots.Length];
                var world = camera.ViewportToWorldPoint(new Vector3(slot.x, slot.y, -camera.transform.position.z));
                world.z = 0;
                if (!CanPlacePrepared(world)) continue;
                vision.ArtIndex = artIndex;
                vision.Age = 0; vision.Lifetime = 13f;
                vision.Actor.gameObject.SetActive(true);
                vision.Actor.Initialize(_navigation, _fallbackFloor, vision.Actor.transform, artIndex, point => MovementClear(vision, point));
                vision.Actor.Begin(world, _campaign.PlayerObject.transform.position);
                vision.Animation.Initialize(vision.Renderer, artIndex);
                vision.Animation.SetVisible(true);
                vision.NextFacingAt = FacingRefreshSeconds;
                ApplyFacing(vision, true);
                UpdateVisionSorting(vision, PresentationSettings.SanIntensity);
                vision.Renderer.color = Color.white;
                vision.Renderer.enabled = true;
                vision.Animation.Tick(0, 0, 0, 0);
                _artSequence++;
                return true;
            }
            return false;
        }

        private static void UpdateVisionSorting(Vision vision, SanEffectIntensity intensity)
        {
            vision.Renderer.sortingOrder = YSortRenderer.CalculateSortingOrder(vision.Actor.transform.position.y, 1000, 100);
            vision.Mist.sortingOrder = vision.Renderer.sortingOrder + 1;
            vision.Mist.color = new Color(.72f, .87f, .88f, intensity == SanEffectIntensity.Low ? .22f : .53f);
        }

        private void PreparePlacementGeometry(bool forceRefresh = false)
        {
            var room = _campaign.CurrentRoomObject;
            if (room == null) return;
            if (_placementRoom != room)
            {
                _placementRoom = room;
                _nextGeometryRefresh = 0;
                _navigation = room.GetComponent<RoomNavigation2D>();
                _fallbackFloor = null;
                if (_navigation == null || !_navigation.IsConfigured)
                {
                    // The preserved combat room uses a closed physical diamond instead of authored navigation.
                    foreach (var edge in room.GetComponentsInChildren<EdgeCollider2D>())
                    {
                        var points = edge.points;
                        if (points.Length < 4 || (points[0] - points[points.Length - 1]).sqrMagnitude > .001f) continue;
                        var outer = new Vector2[points.Length - 1];
                        for (var i = 0; i < outer.Length; i++) outer[i] = edge.transform.TransformPoint(points[i] + edge.offset);
                        var obstacles = new List<Vector2[]>();
                        foreach (var polygon in room.GetComponentsInChildren<PolygonCollider2D>())
                        {
                            if (polygon.isTrigger || polygon.GetComponentInParent<Health>() != null) continue;
                            for (var path = 0; path < polygon.pathCount; path++)
                            {
                                var shape = polygon.GetPath(path);
                                for (var i = 0; i < shape.Length; i++) shape[i] = polygon.transform.TransformPoint(shape[i] + polygon.offset);
                                obstacles.Add(shape);
                            }
                        }
                        _fallbackFloor = new RoomPathfinder(outer, obstacles.ToArray());
                        break;
                    }
                }
            }
            if (!forceRefresh && Time.time < _nextGeometryRefresh) return;
            _nextGeometryRefresh = Time.time + .35f;
            // New waves and investigation objects can change while an apparition is still pursuing.
            _foreground = room.GetComponentsInChildren<EntranceLayerOccluder>();
            _actors = room.GetComponentsInChildren<Health>();
            _roomTriggers = room.GetComponentsInChildren<Collider2D>();
        }

        public bool CanPlaceApparition(Vector3 world)
        {
            if (_campaign == null || _campaign.CurrentRoomObject == null) return false;
            PreparePlacementGeometry(true);
            return CanPlacePrepared(world);
        }

        public bool IsApparitionFloorWalkable(Vector2 point)
        {
            if (_campaign == null || _campaign.CurrentRoomObject == null) return false;
            PreparePlacementGeometry();
            return _navigation != null && _navigation.IsConfigured
                ? _navigation.IsWalkable(point, ApparitionFootRadius)
                : _fallbackFloor?.IsWalkable(point, ApparitionFootRadius) == true;
        }

        private bool CanPlacePrepared(Vector3 world)
        {
            var camera = _campaign.RoomCamera;
            if (camera == null || _placementRoom != _campaign.CurrentRoomObject) return false;
            var player = (Vector2)_campaign.PlayerObject.transform.position;
            var point = (Vector2)world;
            if (Vector2.Distance(point, player) < 2.6f || Vector2.Distance(point, _campaign.RoomInteractionPosition) < 2.8f) return false;
            var walkable = _navigation != null && _navigation.IsConfigured
                ? _navigation.IsWalkable(point, ApparitionFootRadius) : _fallbackFloor?.IsWalkable(point, ApparitionFootRadius) == true;
            if (!walkable) return false;
            // A clear path to the player ensures the candidate is on the same reachable floor.
            var connected = _navigation != null && _navigation.IsConfigured
                ? _navigation.HasLineOfSight(player, point, .12f) : _fallbackFloor?.HasLineOfSight(player, point, .12f) == true;
            if (!connected) return false;
            var footView = camera.WorldToViewportPoint(world);
            var headView = camera.WorldToViewportPoint(world + Vector3.up * 3.4f);
            if (footView.x < .15f || footView.x > .85f || footView.y < .2f || headView.y > .74f) return false;
            foreach (var actor in _actors)
                if (actor != null && !actor.IsDead && Vector2.Distance(point, actor.transform.position) < 2.5f) return false;
            foreach (var trigger in _roomTriggers)
                if (trigger != null && trigger.isTrigger && Vector2.Distance(point, trigger.ClosestPoint(point)) < 2.2f) return false;
            Physics2D.OverlapCircle(point, ApparitionFootRadius, new ContactFilter2D { useTriggers = false }, _placementOverlaps);
            foreach (var collider in _placementOverlaps)
                if (collider != null && collider.GetComponentInParent<Health>() == null) return false;
            var order = YSortRenderer.CalculateSortingOrder(world.y, 1000, 100);
            foreach (var occluder in _foreground)
            {
                if (occluder == null) continue;
                var renderer = occluder.GetComponent<SpriteRenderer>();
                if (renderer == null || !renderer.enabled || renderer.sortingOrder < order) continue;
                // Ghosts do not trigger the player's foreground fade. Keep their head and torso unobscured.
                for (var height = .9f; height <= 3f; height += .7f)
                    if (occluder.Covers(world + new Vector3(0, height, 0)) ||
                        occluder.Covers(world + new Vector3(-.35f, height, 0)) ||
                        occluder.Covers(world + new Vector3(.35f, height, 0))) return false;
            }
            return true;
        }

        private void ApplyFacing(Vision vision, bool firstFrame)
        {
            var facing = FacingDirection(vision.Actor.Facing, firstFrame ? -1 : vision.Facing);
            var art = _directionalArt[vision.ArtIndex, facing] ?? _art[vision.ArtIndex] ?? _art[0];
            if (art == null) return;
            vision.Facing = facing;
            vision.Animation.SetView(art, facing);
            vision.Renderer.flipX = vision.Renderer.flipY = false;
            var scale = 3.4f / Mathf.Max(.1f, art.bounds.size.y);
            vision.Renderer.transform.localScale = Vector3.one * scale;
        }

        private void HideVisions()
        {
            foreach (var vision in _visions) HideVision(vision);
            _nextVision = 1.2f;
        }

        private static void HideVision(Vision vision)
        {
            if (vision?.Renderer == null) return;
            vision.Renderer.enabled = false;
            vision.Animation.SetVisible(false);
            vision.Actor.ResetActor();
            vision.Actor.gameObject.SetActive(false);
        }

        private bool MovementClear(Vision moving, Vector2 point)
        {
            if (Vector2.Distance(point, _campaign.RoomInteractionPosition) < 1.25f) return false;
            foreach (var actor in _actors)
                if (actor != null && !actor.IsDead && Vector2.Distance(point, actor.transform.position) < .9f) return false;
            foreach (var vision in _visions)
                if (vision != moving && vision?.Renderer != null && vision.Renderer.enabled &&
                    Vector2.Distance(point, vision.Actor.transform.position) < .9f) return false;
            return true;
        }
        private void OnDisable()
        {
            GameLocalization.UpdateSanText(this, false);
            HideVisions(); VignetteStrength = TunnelStrength = 0;
            if (_vignette != null) _vignette.color = Color.clear;
            if (_tunnel != null) _tunnel.color = Color.clear;
            if (_collapseShade != null) _collapseShade.color = Color.clear;
        }


        private void OnDestroy()
        {
            foreach (var vision in _visions) if (vision?.Actor != null) Destroy(vision.Actor.gameObject);
        }
    }
}
