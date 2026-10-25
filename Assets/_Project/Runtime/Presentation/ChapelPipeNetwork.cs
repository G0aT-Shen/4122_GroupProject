using System;
using System.Collections.Generic;
using UnityEngine;
using Whisper.Levels;
using Whisper.Narrative;

namespace Whisper.Presentation
{
    /// <summary>Permanent cathedral hardware. Evidence markers never own these props.</summary>
    public sealed class ChapelPipeNetwork : MonoBehaviour
    {
        public const string RoomId = "boss_01_drowned_cathedral";
        public const string ResourceRoot = "Investigation/Pipes/";
        private static readonly Vector2 BellFootPixel = new(474, 204);
        private readonly Dictionary<string, Vector3> _anchors = new();
        private readonly List<Vector3> _reserved = new();
        private Func<Vector2, Vector2> _world;
        private Transform _art;
        public InvestigationArtifactView Mechanism { get; private set; }
        public Transform Bell { get; private set; }
        public Transform Manifold { get; private set; }
        public Transform Lamp { get; private set; }
        public IReadOnlyList<Vector3> ReservedAnchors => _reserved;
        public int PipeRunCount => 0;
        public bool UsesPaintedPipework => true;

        public static ChapelPipeNetwork Install(GameObject room, DrownedPortCampaign campaign,
            Func<Vector2, Vector2> world, bool closed)
        {
            if (room.TryGetComponent<ChapelPipeNetwork>(out var existing)) return existing;
            var view = room.AddComponent<ChapelPipeNetwork>();
            view._world = world;
            view._art = new GameObject("常驻铜管 · 座席—钟座—灯后听窗").transform;
            view._art.SetParent(room.transform, false);
            view.Anchor("evidence_bell_manifold", new Vector2(474, 228));
            view.Anchor("evidence_listening_lamp", new Vector2(584, 218));
            view.Anchor(InvestigationCatalog.FatherDeathRecord, new Vector2(517, 211));
            view.Anchor("evidence_inner_bolt", new Vector2(517, 211));
            view.Anchor(InvestigationCatalog.FinalSeal, new Vector2(584, 218));

            // The selected generated map already contains the complete copper network.
            // Install only its independent accessories; never overlay the previous pipe runs.
            view.Bell = view.Prop("钟座", "bell", BellFootPixel, 2.3f);
            var occluder = view.Bell.gameObject.AddComponent<EntranceLayerOccluder>();
            occluder.Configure(0, false);
            occluder.BindPlayer(campaign.PlayerObject.transform);
            view.Manifold = view.Prop("钟座下三通", "manifold", new Vector2(474, 199), .9f);
            // Original pixels are a front layer so the raised shutter cannot hide the lamp.
            view.Lamp = room.transform.Find("listening_lamp");
            if (view.Lamp == null) throw new InvalidOperationException("Cathedral lamp layer is missing.");

            var hardware = new GameObject("灯后的窄听窗");
            hardware.transform.SetParent(view._art, false);
            // Art is mounted on the wall; interaction feet remain on the clear floor below it.
            hardware.transform.position = view._anchors[InvestigationCatalog.FinalSeal];
            view.Mechanism = InvestigationArtifactView.Install(hardware, "seal", closed, campaign);
            view.Mechanism.SetArtworkOffset(world(new Vector2(580, 188)) - (Vector2)hardware.transform.position);
            view.Mechanism.HumanDoor.position = world(new Vector2(513, 187));
            view.Mechanism.HumanDoor.GetComponent<SpriteRenderer>().enabled = false; // Fixed door is present in the selected plate.
            view.Mechanism.HumanDoor.GetComponent<SpriteRenderer>().sortingOrder =
                YSortRenderer.CalculateSortingOrder(view.Mechanism.HumanDoor.position.y, 1000, 100);
            return view;
        }

        public bool TryGetAnchor(string archiveId, out Vector3 position) => _anchors.TryGetValue(archiveId, out position);

        public static void AddBellFootprint(Transform root, Func<Vector2, Vector2> world, List<Vector2[]> obstacles)
        {
            // Feet can cross the low pipes. The stone bell base blocks physics and A* equally.
            var pixel = BellFootPixel;
            var footprint = new[] { world(pixel + new Vector2(-16, -9)), world(pixel + new Vector2(0, -17)),
                world(pixel + new Vector2(16, -8)), world(pixel + new Vector2(0, -1)) };
            var owner = new GameObject("钟座石基碰撞");
            owner.transform.SetParent(root, false);
            owner.AddComponent<PolygonCollider2D>().points = footprint;
            obstacles.Add(footprint);
        }

        private void Anchor(string id, Vector2 pixel)
        {
            Vector3 point = _world(pixel);
            _anchors.Add(id, point);
            if (!_reserved.Contains(point)) _reserved.Add(point);
        }

        private Transform Prop(string label, string spriteName, Vector2 pixel, float width)
        {
            var owner = new GameObject(label);
            owner.transform.SetParent(_art, false);
            owner.transform.position = _world(pixel);
            var renderer = owner.AddComponent<SpriteRenderer>();
            renderer.sprite = Load(spriteName);
            owner.transform.localScale = Vector3.one * (width / renderer.sprite.bounds.size.x);
            renderer.sortingOrder = YSortRenderer.CalculateSortingOrder(owner.transform.position.y, 1000, 100);
            return owner.transform;
        }

        private static Sprite Load(string name) => Resources.Load<Sprite>(ResourceRoot + name) ??
            throw new InvalidOperationException("Missing cathedral pipe sprite: " + name);
    }
}
