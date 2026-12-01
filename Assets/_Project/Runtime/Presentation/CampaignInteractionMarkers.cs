using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Whisper.Levels;

namespace Whisper.Presentation
{
    /// <summary>Small, wordless interaction signs anchored to actual room interaction positions.</summary>
    [DefaultExecutionOrder(400)]
    public sealed class CampaignInteractionMarkers : MonoBehaviour
    {
        [Serializable] private sealed class Door { public string to, from; public int[] screenEdgePx; }
        [Serializable] private sealed class Room { public int[] canvasPx; public float artScale; public Door[] doors; }
        private sealed class Exit { public Vector3 Point; public BoxCollider2D Trigger; }
        private sealed class Marker
        {
            public RectTransform Root;
            public UnityEngine.UI.Image Sign, Spark;
            public TMPro.TMP_Text Key;
            public bool Near;
            public Vector3 Point;
            public float EnteredAt;
        }
        private bool _interactionKeyShown;
        private enum SignKind { Action, Complete, Locked, Exit }
        private readonly List<Marker> _pool = new();
        private readonly List<Exit> _exits = new();
        private readonly List<Rect> _reserved = new();
        private readonly List<RectTransform> _hudBlocks = new();
        private readonly Vector3[] _corners = new Vector3[4];
        private CampaignHudController _hud;
        private SpriteRenderer _playerSprite;
        private SortingGroup _playerGroup;
        private Canvas _canvas;
        private DrownedPortCampaign _campaign;
        private RectTransform _root;
        private GameObject _room;
        private CourtyardPresentation _courtyard;
        private Sprite[] _signs;
        private Sprite _spark;
        private Sprite[] _exitFrames;
        public int VisibleCount { get; private set; }
        public int TrackedCount { get; private set; }

        public static CampaignInteractionMarkers Install(DrownedPortCampaign campaign)
        {
            var owner = new GameObject("World interaction signs", typeof(RectTransform));
            owner.transform.SetParent(campaign.transform, false);
            var markers = owner.AddComponent<CampaignInteractionMarkers>();
            markers._campaign = campaign;
            markers._root = (RectTransform)owner.transform;
            var canvas = owner.AddComponent<Canvas>();
            // Render in the same transparent scene queue as the character so its
            // actual opaque pixels can cover a sign without moving the sign.
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = campaign.RoomCamera;
            canvas.planeDistance = Mathf.Max(campaign.RoomCamera.nearClipPlane + .1f, 1f);
            markers._canvas = canvas;
            var group = owner.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            return markers;
        }

        private void RefreshRoom()
        {
            if (_room == _campaign.CurrentRoomObject) return;
            _room = _campaign.CurrentRoomObject;
            _courtyard = _room != null ? _room.GetComponent<CourtyardPresentation>() : null;
            _exits.Clear();
            if (_campaign.CurrentRoomMetadata == null) return;
            var data = JsonUtility.FromJson<Room>(_campaign.CurrentRoomMetadata.text);
            if (data?.doors == null) return;
            var hasExit = false;
            foreach (var door in data.doors) hasExit |= !string.IsNullOrEmpty(door?.to);
            var triggers = _room.GetComponentsInChildren<BoxCollider2D>();
            foreach (var door in data.doors)
            {
                if (door?.screenEdgePx == null || (string.IsNullOrEmpty(door.to) && (hasExit || string.IsNullOrEmpty(door.from)))) continue;
                var scale = (data.artScale > 0 ? data.artScale : 1f) / 16f;
                var point = new Vector3((door.screenEdgePx[0] - data.canvasPx[0] * .5f) * scale,
                    (data.canvasPx[1] * .5f - door.screenEdgePx[1]) * scale, 0);
                var exit = new Exit { Point = point };
                foreach (var trigger in triggers)
                    if (trigger.name == "Room navigation exit" && Vector2.Distance(trigger.transform.position, point) < .01f)
                    { exit.Trigger = trigger; break; }
                _exits.Add(exit);
            }
        }

        private bool ExitNear(Exit exit) => exit.Trigger != null
            ? Vector2.Distance(exit.Trigger.ClosestPoint(_campaign.PlayerObject.transform.position), _campaign.PlayerObject.transform.position) <= .3f
            : Vector2.Distance(exit.Point, _campaign.PlayerObject.transform.position) <= 2.3f;

        private void LateUpdate()
        {
            foreach (var marker in _pool) marker.Root.gameObject.SetActive(false);
            VisibleCount = TrackedCount = 0;
            _interactionKeyShown = false;
            if (_campaign == null || _campaign.PlayerHealth == null || _campaign.PlayerHealth.IsDead || (_campaign.Victory && !_campaign.PostVictoryInvestigation) || _campaign.SanCollapseActive ||
                _campaign.RoomSupplyOpen || _campaign.RoomChoiceOpen || _campaign.BlessingChoiceOpen || _campaign.BlessingPresentationActive ||
                _campaign.PresentationMenuOpen || _campaign.DebugPanelOpen ||
                (_campaign.Narrative?.MenuOpen ?? false) || (_campaign.Narrative?.Travelling ?? false)) return;
            RefreshRoom();
            RefreshSorting();
            CollectReservedAreas();
            var player = _campaign.PlayerObject.transform.position;
            if (_campaign.InHome)
            {
                var home = _campaign.Narrative.Home;
                if (home == null) return;
                foreach (var station in home.Stations)
                    if (station.Id == home.NearestStationId)
                    { Show(station.Position, true, SignKind.Action); break; }
                return;
            }
            if (_campaign.Narrative != null && !_campaign.SanRecoveryVisit)
                foreach (var clue in _campaign.Narrative.InvestigationPoints)
                {
                    bool near = Vector2.Distance(player, clue.Position) <= 1.9f;
                    if (near || !_campaign.PostVictoryInvestigation) Show(clue.Position, near, SignKind.Action);
                }
            if (_courtyard != null)
            {
                // Each point keeps its authored anchor as the player moves.
                for (var pass = 0; pass < 2; pass++)
                foreach (var point in _courtyard.InteractionPoints)
                {
                    var near = Vector2.Distance(player, point.Position) <= point.Radius;
                    if (near != (pass == 0)) continue;
                    var lockedExit = point.Id == "exit" && !_campaign.RoomCleared;
                    var kind = lockedExit ? SignKind.Locked : point.Id == "exit" ? SignKind.Exit :
                        point.Used ? SignKind.Complete : SignKind.Action;
                    Show(point.Position, near && !lockedExit, kind);
                }
                return;
            }
            if (_campaign.Narrative?.HasRoomClue == true)
                Show(_campaign.Narrative.CluePosition,
                    Vector2.Distance(player, _campaign.Narrative.CluePosition) <= 1.9f, SignKind.Action);
            if (_campaign.PostVictoryInvestigation) return;
            // A clue at a reward point owns the first E interaction. Avoid two overlapping prompts.
            if (_campaign.RoomInteractionAvailable && !(_campaign.Narrative?.HasRoomClue == true &&
                Vector2.Distance(_campaign.RoomInteractionPosition, _campaign.Narrative.CluePosition) < .5f))
                Show(_campaign.RoomInteractionPosition,
                    Vector2.Distance(player, _campaign.RoomInteractionPosition) <= 1.6f, SignKind.Action);
            foreach (var exit in _exits)
            {
                var open = _campaign.RoomCleared || _campaign.SanRecoveryVisit;
                Show(exit.Point, open && ExitNear(exit), open ? SignKind.Exit : SignKind.Locked);
            }
        }

        private void Show(Vector3 point, bool near, SignKind kind)
        {
            TrackedCount++;
            var screen = _campaign.RoomCamera.WorldToScreenPoint(point);
            if (screen.z <= 0 || screen.x < 4 || screen.x > Screen.width - 4 || screen.y < 4 || screen.y > Screen.height - 4) return;
            if (VisibleCount == _pool.Count)
            {
                EnsureSprites();
                var root = CanvasUi.Rect("Interaction sign", _root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f, .5f);
                var sign = CanvasUi.Image("Interaction arrow", root, Color.white);
                sign.preserveAspect = true;
                var spark = CanvasUi.Image("Nearby interaction glint", root, new Color(1, .89f, .59f));
                spark.sprite = _spark;
                CanvasUi.Place(spark.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(6, 8), new Vector2(18, 20));
                var cap = CanvasUi.Image("Keycap", root, CanvasUi.Brass);
                var inset = CanvasUi.Image("Keycap inset", cap.transform, CanvasUi.Ink);
                CanvasUi.Place(inset.rectTransform, Vector2.zero, Vector2.one, Vector2.one, -Vector2.one);
                var key = CanvasUi.Text("InteractionKey", inset.transform, "", 15, CanvasUi.Paper);
                key.alignment = TMPro.TextAlignmentOptions.Center;
                _pool.Add(new Marker { Root = root, Sign = sign, Spark = spark, Key = key });
            }
            var marker = _pool[VisibleCount];
            marker.Root.gameObject.SetActive(true);
            var muted = kind == SignKind.Locked || kind == SignKind.Complete;
            marker.Sign.sprite = _signs[(int)kind];
            marker.Sign.color = muted ? new Color(.56f, .64f, .66f, .65f) :
                near ? new Color(1, .88f, .51f) : new Color(.89f, .70f, .36f, .92f);
            marker.Spark.gameObject.SetActive(near && !muted);
            var width = near && !muted ? 36f : 28f;
            var height = near && !muted ? 46f : 36f;
            if (kind == SignKind.Exit && _exitFrames?.Length > 0)
            {
                if (near && (!marker.Near || marker.Point != point)) marker.EnteredAt = Time.unscaledTime;
                int frame = near ? Mathf.Min(Mathf.FloorToInt((Time.unscaledTime-marker.EnteredAt)*48), _exitFrames.Length-1) : 0;
                marker.Sign.sprite = _exitFrames[frame]; marker.Sign.color = Color.white;
                marker.Spark.gameObject.SetActive(false);
                width = near ? 78 : 64; height = width * 160 / 256;
            }
            marker.Near = near; marker.Point = point;
            marker.Root.sizeDelta = new Vector2(width, height);
            // Exit cues belong on their ground anchor, including the closed-door sign.
            float anchorHeight = kind == SignKind.Exit || kind == SignKind.Locked ? 0f : 64f;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen + Vector3.up * anchorHeight,
                _canvas.worldCamera, out var local);
            var rect = new Rect(local - new Vector2(width, height) * .5f, new Vector2(width, height));
            // HUD and subtitles may hide a sign, but never displace its anchor.
            foreach (var reserved in _reserved)
                if (rect.Overlaps(reserved)) { marker.Root.gameObject.SetActive(false); return; }
            marker.Root.anchoredPosition = local;
            var showKey = _campaign.UsesCompactRoomHud && near && !muted && !_interactionKeyShown;
            var capRect = (RectTransform)marker.Key.transform.parent.parent;
            capRect.gameObject.SetActive(showKey);
            if (showKey)
            {
                var putLeft = rect.xMax + 24 > _root.rect.xMax;
                var anchor = new Vector2(putLeft ? 0 : 1, .5f);
                CanvasUi.Place(capRect, anchor, anchor, new Vector2(putLeft ? -22 : 2, -10), new Vector2(putLeft ? -2 : 22, 10));
                var key = _campaign.PlayerInput?.Bindings?.Display("Interact", _hud != null && _hud.UsingGamepad) ?? "E";
                marker.Key.text = key;
                _interactionKeyShown = true;
            }
            VisibleCount++;
        }

        private void RefreshSorting()
        {
            if (_playerSprite == null)
            {
                _playerSprite = _campaign.PlayerObject.GetComponentInChildren<CA01CharacterVisual>()?.GetComponent<SpriteRenderer>();
                if (_playerSprite == null) _playerSprite = _campaign.PlayerObject.GetComponent<SpriteRenderer>();
                if (_playerSprite != null) _playerGroup = _playerSprite.GetComponentInParent<SortingGroup>();
            }
            if (_playerSprite == null) return;
            var grouped = _playerGroup != null && _playerGroup.enabled && _playerGroup.gameObject.activeInHierarchy;
            _canvas.sortingLayerID = grouped ? _playerGroup.sortingLayerID : _playerSprite.sortingLayerID;
            _canvas.sortingOrder = (grouped ? _playerGroup.sortingOrder : _playerSprite.sortingOrder) - 1;
        }

        private void EnsureSprites()
        {
            if (_signs != null) return;
            _signs = new Sprite[4];
            _exitFrames = Resources.LoadAll<Sprite>("MovementFerry/exit_icon");
            Array.Sort(_exitFrames, (a,b) => string.CompareOrdinal(a.name,b.name));
            for (var kind = 0; kind < _signs.Length; kind++) _signs[kind] = CreateSign((SignKind)kind, false);
            _spark = CreateSign(SignKind.Action, true);
        }

        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            var along = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude);
            return Vector2.Distance(p, Vector2.Lerp(a, b, along));
        }

        private static Sprite CreateSign(SignKind kind, bool spark)
        {
            const int width = 96, height = 128;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            { name = spark ? "Interaction local glint" : "Interaction " + kind, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[width * height];
            for (var y = 0; y < height; y++) for (var x = 0; x < width; x++)
            {
                var p = new Vector2(x + .5f, y + .5f);
                float distance;
                if (spark)
                {
                    var q = p - new Vector2(48, 64);
                    distance = Mathf.Abs(q.x) / 1.2f + Mathf.Abs(q.y) * .6f;
                    pixels[y * width + x] = new Color(1, 1, 1, 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(14, 19, distance)));
                    continue;
                }
                if (kind == SignKind.Locked)
                {
                    var body = Mathf.Max(Mathf.Abs(p.x - 48) - 20, Mathf.Abs(p.y - 43) - 16);
                    var shackle = Mathf.Abs(Vector2.Distance(p, new Vector2(48, 67)) - 14);
                    distance = Mathf.Min(Mathf.Abs(body), p.y >= 66 ? shackle : 100);
                }
                else if (kind == SignKind.Complete)
                {
                    distance = Mathf.Min(SegmentDistance(p, new Vector2(27, 61), new Vector2(43, 44)),
                        SegmentDistance(p, new Vector2(43, 44), new Vector2(72, 79)));
                }
                else
                {
                    distance = Mathf.Min(SegmentDistance(p, new Vector2(48, 101), new Vector2(48, 34)),
                        Mathf.Min(SegmentDistance(p, new Vector2(24, 58), new Vector2(48, 31)),
                            SegmentDistance(p, new Vector2(48, 31), new Vector2(72, 58))));
                    if (kind == SignKind.Exit)
                        distance = Mathf.Min(distance, Mathf.Min(SegmentDistance(p, new Vector2(24, 37), new Vector2(48, 10)),
                            SegmentDistance(p, new Vector2(48, 10), new Vector2(72, 37))));
                }
                var alpha = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(6.5f, 8.5f, distance));
                var light = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(3f, 5f, distance));
                var color = Color.Lerp(new Color(.08f, .10f, .12f), Color.white, light);
                color.a = alpha;
                pixels[y * width + x] = color;
            }
            texture.SetPixels(pixels); texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.5f, .5f), 96);
            sprite.name = texture.name;
            return sprite;
        }

        private void OnDestroy()
        {
            if (_signs != null) foreach (var sign in _signs) if (sign != null) { Destroy(sign.texture); Destroy(sign); }
            if (_spark != null) { Destroy(_spark.texture); Destroy(_spark); }
        }

        private void CollectReservedAreas()
        {
            _reserved.Clear();
            if (_hud == null) _hud = _campaign.GetComponentInChildren<CampaignHudController>(true);
            if (_hudBlocks.Count == 0 && _hud != null && _hud.Root != null)
                foreach (var rect in _hud.Root.GetComponentsInChildren<RectTransform>(true))
                    if (rect.name is "statsPanel" or "roomName" or "openSettings" or "openOwned" or "heldGods" or
                        "bottomPanel" or "mistAction" or "sacrificeAction" or "godWhisper" or "bossProgress") _hudBlocks.Add(rect);
            foreach (var block in _hudBlocks)
            {
                if (block == null || !block.gameObject.activeInHierarchy) continue;
                block.GetWorldCorners(_corners);
                Reserve(ScreenRectToLocal(Rect.MinMaxRect(_corners[0].x, _corners[0].y, _corners[2].x, _corners[2].y)));
            }
            var presenter = _campaign.Narrative?.Presenter;
            if (presenter == null || !presenter.isActiveAndEnabled) return;
            foreach (var block in presenter.ReservedAreas)
            {
                if (block == null || !block.gameObject.activeInHierarchy) continue;
                block.GetWorldCorners(_corners);
                Reserve(ScreenRectToLocal(Rect.MinMaxRect(_corners[0].x, _corners[0].y, _corners[2].x, _corners[2].y)));
            }
        }

        private Rect ScreenRectToLocal(Rect screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen.min, _canvas.worldCamera, out var min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen.max, _canvas.worldCamera, out var max);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private void Reserve(Rect rect)
        {
            if (rect.width <= 0 || rect.height <= 0) return;
            rect.xMin -= 5; rect.yMin -= 5; rect.xMax += 5; rect.yMax += 5;
            _reserved.Add(rect);
        }
    }
}
