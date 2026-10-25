using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;
using UnityEngine.U2D.Animation;

namespace Whisper.Presentation
{
    /// <summary>
    /// Runtime 2D Animation rig for the authored eight-way San creatures. The source art is never
    /// changed: each view owns a skinned sprite with independently weighted limbs, robe and tendrils.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SanApparitionAnimation : MonoBehaviour
    {
        private const int BoneCount = 24;
        private const int Columns = 28, Rows = 48;
        private static readonly int[] Parents = { -1, 0, 1, 1, 3, 4, 1, 6, 7, 0, 9, 10, 0, 12, 13, 1, 15, 16, 1, 18, 19, 0, 0, 1 };
        private static readonly string[] BoneNames = {
            "Pelvis", "Chest", "Head", "Left shoulder", "Left elbow", "Left hand",
            "Right shoulder", "Right elbow", "Right hand", "Left hip", "Left knee", "Left foot",
            "Right hip", "Right knee", "Right foot", "Outer left shoulder", "Outer left elbow", "Outer left hand",
            "Outer right shoulder", "Outer right elbow", "Outer right hand", "Left robe", "Right robe", "Tendrils"
        };

        private sealed class View
        {
            public Sprite Sprite;
            public readonly Vector3[] Local = new Vector3[BoneCount];
        }

        private readonly Dictionary<(Sprite, int), View> _views = new();
        private readonly Transform[] _bones = new Transform[BoneCount];
        private readonly Vector3[] _rest = new Vector3[BoneCount];
        private SpriteRenderer _renderer;
        private SpriteSkin _skin;
        private View _current;
        private int _creatureType;
        private bool _visible = true;
        private float _clock, _locomotion;

        public Sprite SourceSprite { get; private set; }
        public int CurrentFacing { get; private set; }
        public bool IsRigged { get; private set; }
        public Transform[] Bones => _bones;
        public SpriteSkin Skin => _skin;

        /// <summary>May be called again when a pooled apparition changes creature family.</summary>
        public void Initialize(SpriteRenderer renderer, int creatureType)
        {
            if (renderer == null) return;
            _creatureType = Mathf.Clamp(creatureType, 0, 1);
            if (_renderer == renderer && _skin != null) return;
            _renderer = renderer;
            _skin = renderer.GetComponent<SpriteSkin>();
            if (_skin == null) _skin = renderer.gameObject.AddComponent<SpriteSkin>();
            _skin.enabled = false;
            _skin.autoRebind = false;
            _skin.alwaysUpdate = false;
            // The shared Unlit apparition material supports the ordinary CPU-deformed sprite path.
            _skin.forceCpuDeformation = true;
            _skin.boundsMode = BoundsMode.VertexBased;
            for (var i = 0; i < BoneCount; i++)
            {
                var bone = new GameObject("San rig / " + BoneNames[i]).transform;
                bone.SetParent(Parents[i] < 0 ? renderer.transform : _bones[Parents[i]], false);
                _bones[i] = bone;
            }
        }

        public void SetView(Sprite source, int facing)
        {
            if (_renderer == null || _skin == null || source == null) return;
            CurrentFacing = Mathf.Clamp(facing, 0, 7);
            if (!_views.TryGetValue((source, _creatureType), out var view))
            {
                view = CreateView(source, CurrentFacing, _creatureType);
                _views.Add((source, _creatureType), view);
            }
            SourceSprite = source;
            if (_current == view) return;
            // OnDisable completes outstanding deformation work before switching the sprite data.
            _skin.enabled = false;
            _current = view;
            for (var i = 0; i < BoneCount; i++)
            {
                _rest[i] = view.Local[i];
                _bones[i].localPosition = _rest[i];
                _bones[i].localRotation = Quaternion.identity;
                _bones[i].localScale = Vector3.one;
            }
            _renderer.sprite = view.Sprite;
            _renderer.flipX = _renderer.flipY = false;
            _skin.SetRootBone(_bones[0]);
            _skin.SetBoneTransforms(_bones);
            // Enabling refreshes SpriteSkin's cached sprite and NativeSlice references. A disabled
            // skin still caches the previous sprite, so its pre-enable validation is inconclusive.
            _skin.enabled = true;
            IsRigged = _skin.SetBoneTransforms(_bones) == SpriteSkinState.Ready;
            _skin.enabled = IsRigged && _visible && isActiveAndEnabled;
        }

        /// <summary>Disabling a renderer alone leaves a SpriteSkin in its deformation system.</summary>
        public void SetVisible(bool visible)
        {
            _visible = visible;
            if (_skin != null) _skin.enabled = visible && IsRigged && isActiveAndEnabled;
        }

        /// <param name="action">0 = approach/idle, 1 = anticipation, 2 = strike, 3 = recovery.</param>
        public void Tick(float dt, float moveSpeed01, int action, float actionProgress)
        {
            if (!IsRigged || _current == null || !_visible || dt < 0) return;
            _clock += dt * (_creatureType == 0 ? 4.8f : 6.1f);
            _locomotion = Mathf.MoveTowards(_locomotion, Mathf.Clamp01(moveSpeed01), dt * 7);
            var step = Mathf.Sin(_clock);
            var opposite = -step;
            var breath = Mathf.Sin(_clock * .42f);
            var walk = _locomotion;
            var progress = Mathf.SmoothStep(0, 1, Mathf.Clamp01(actionProgress));
            // Anticipation pulls the striking elbow back; the strike crosses the body, then settles.
            var attack = action == 1 ? -progress : action == 2 ? Mathf.Lerp(-1, 1.35f, progress) :
                action == 3 ? Mathf.Lerp(1.35f, 0, progress) : 0;
            var recoil = action == 1 ? progress : action == 2 ? 1 - progress : 0;
            var side = CurrentFacing == 2 || CurrentFacing == 6;
            var diagonal = side ? .72f : 1;
            var reverse = CurrentFacing >= 1 && CurrentFacing <= 4 ? -1f : 1f;
            for (var i = 0; i < BoneCount; i++)
            {
                _bones[i].localPosition = _rest[i];
                _bones[i].localRotation = Quaternion.identity;
            }

            // The feet are the root anchor. Every other movement is an articulated bone transform.
            var spriteHeight = SourceSprite.rect.height / SourceSprite.pixelsPerUnit;
            _bones[0].localPosition += Vector3.up * (Mathf.Abs(step) * .009f * walk * spriteHeight);
            Rotate(0, step * 1.4f * walk);
            Rotate(1, breath * .9f + step * 1.8f * walk - attack * 5.5f * reverse);
            Rotate(2, -breath * 1.3f - step * 1.4f * walk + recoil * 3.5f * reverse);

            Rotate(3, (opposite * 8 * walk + attack * 13 * reverse) * diagonal);
            Rotate(4, Mathf.Max(0, step) * 6 * walk - recoil * 11 * reverse);
            Rotate(5, Mathf.Sin(_clock + .7f) * 3 * walk + attack * 5 * reverse);
            Rotate(6, (step * 10 * walk + attack * 43 * reverse) * diagonal);
            Rotate(7, -Mathf.Max(0, opposite) * 9 * walk + recoil * 23 * reverse - Mathf.Max(0, attack) * 12 * reverse);
            Rotate(8, -attack * 12 * reverse + breath * 1.5f);

            if (side)
            {
                // These views expose different arms rather than mirrored copies of one pose. The
                // drowned E view has a bent near arm; W shows its long arm. Animate that visible
                // chain, keeping each joint modest because the hand overlaps the painted torso.
                Rotate(3, opposite * 6 * walk + attack * (_creatureType == 0 ? 12 : 16) * reverse);
                Rotate(4, step * 4 * walk + (attack * (_creatureType == 0 ? 18 : 11) - recoil * 5) * reverse);
                Rotate(5, attack * (_creatureType == 0 ? 4 : 5) * reverse + breath);
                Rotate(6, step * 6 * walk + attack * (_creatureType == 0 ? 5 : 21) * reverse);
                Rotate(7, opposite * 4 * walk - recoil * (_creatureType == 0 ? 4 : 10) * reverse);
                Rotate(8, -attack * (_creatureType == 0 ? 2 : 6) * reverse);
            }

            var legAmount = _creatureType == 0 ? 5f : 11f;
            Rotate(9, step * legAmount * walk);
            Rotate(10, -Mathf.Max(0, opposite) * legAmount * .7f * walk);
            Rotate(11, -step * legAmount * .5f * walk);
            Rotate(12, opposite * legAmount * walk);
            Rotate(13, Mathf.Max(0, step) * legAmount * .7f * walk);
            Rotate(14, step * legAmount * .5f * walk);

            // The witness's second arm pair lags behind the attacking arm; the drowned robe and
            // abdominal tendrils trail the stride instead of stretching with the whole body.
            Rotate(15, step * 5 * walk - attack * 10 * reverse);
            Rotate(16, opposite * 6 * walk + recoil * 14 * reverse);
            Rotate(17, breath * 3 - attack * 7 * reverse);
            Rotate(18, opposite * 6 * walk + attack * 22 * reverse);
            Rotate(19, step * 7 * walk - recoil * 16 * reverse);
            Rotate(20, -breath * 3 + attack * 9 * reverse);
            // Painted limbs overlap the torso in a single texture. Restrain each joint in all
            // views; the actor's committed forward strike supplies the large attack movement.
            {
                for (var i = 3; i <= 8; i++) _bones[i].localRotation = Quaternion.Slerp(Quaternion.identity, _bones[i].localRotation, .2f);
                for (var i = 15; i <= 20; i++) _bones[i].localRotation = Quaternion.Slerp(Quaternion.identity, _bones[i].localRotation, .2f);
            }
            // Its narrow painted feet need a small shuffling gait to retain their outline.
            if (_creatureType == 1)
                for (var i = 9; i <= 14; i++) _bones[i].localRotation = Quaternion.Slerp(Quaternion.identity, _bones[i].localRotation, .2f);
            Rotate(21, Mathf.Sin(_clock - .7f) * (1.3f + 3.5f * walk));
            Rotate(22, Mathf.Sin(_clock + .7f) * (1.3f + 3.5f * walk));
            Rotate(23, Mathf.Sin(_clock * .8f - .6f) * (1.5f + 2.2f * walk) - attack * 3);
        }

        private void Rotate(int index, float degrees) => _bones[index].localRotation = Quaternion.Euler(0, 0, degrees);

        private static View CreateView(Sprite source, int facing, int type)
        {
            var sprite = Sprite.Create(source.texture, source.rect, source.pivot / source.rect.size,
                source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = source.name + " / runtime articulated San rig";
            sprite.hideFlags = HideFlags.DontSave;
            var view = new View { Sprite = sprite };
            var points = Landmarks(type, facing);
            // The side-view witness has several narrow, overlapping limbs. Resolve their weight
            // transition with more than two columns, rather than shearing a single coarse quad.
            var detailedSide = type == 1 && (facing == 2 || facing == 6);
            var columns = detailedSide ? 56 : Columns;
            var rows = detailedSide ? 72 : Rows;
            var count = (columns + 1) * (rows + 1);
            var vertices = new NativeArray<Vector3>(count, Allocator.Temp);
            var uv = new NativeArray<Vector2>(count, Allocator.Temp);
            var weights = new NativeArray<BoneWeight>(count, Allocator.Temp);
            var indices = new NativeArray<ushort>(columns * rows * 6, Allocator.Temp);
            var bind = new NativeArray<Matrix4x4>(BoneCount, Allocator.Temp);
            try
            {
                var bones = new SpriteBone[BoneCount];
                var absolute = new Vector3[BoneCount];
                for (var i = 0; i < BoneCount; i++)
                {
                    absolute[i] = ToLocal(points[i], source);
                    view.Local[i] = Parents[i] < 0 ? absolute[i] : absolute[i] - absolute[Parents[i]];
                    bones[i] = new SpriteBone { name = BoneNames[i], parentId = Parents[i], position = view.Local[i], rotation = Quaternion.identity, length = .1f };
                    bind[i] = Matrix4x4.Translate(-absolute[i]);
                }
                var scratch = new float[BoneCount];
                for (var y = 0; y <= rows; y++)
                    for (var x = 0; x <= columns; x++)
                    {
                        var index = y * (columns + 1) + x;
                        var normalized = new Vector2(x / (float)columns, y / (float)rows);
                        vertices[index] = ToLocal(normalized, source);
                        uv[index] = new Vector2((source.rect.x + normalized.x * source.rect.width) / source.texture.width,
                            (source.rect.y + normalized.y * source.rect.height) / source.texture.height);
                        weights[index] = Weight(normalized, points, type, facing, scratch);
                    }
                var triangle = 0;
                for (var y = 0; y < rows; y++)
                    for (var x = 0; x < columns; x++)
                    {
                        var a = (ushort)(y * (columns + 1) + x);
                        var b = (ushort)(a + 1); var c = (ushort)(a + columns + 1); var d = (ushort)(c + 1);
                        indices[triangle++] = a; indices[triangle++] = c; indices[triangle++] = b;
                        indices[triangle++] = b; indices[triangle++] = c; indices[triangle++] = d;
                    }
                sprite.SetVertexCount(count);
                sprite.SetVertexAttribute(VertexAttribute.Position, vertices);
                sprite.SetVertexAttribute(VertexAttribute.TexCoord0, uv);
                sprite.SetVertexAttribute(VertexAttribute.BlendWeight, weights);
                sprite.SetIndices(indices);
                sprite.SetBones(bones);
                sprite.SetBindPoses(bind);
            }
            finally
            {
                vertices.Dispose(); uv.Dispose(); weights.Dispose(); indices.Dispose(); bind.Dispose();
            }
            return view;
        }

        private static Vector3 ToLocal(Vector2 p, Sprite sprite) =>
            new Vector3((p.x * sprite.rect.width - sprite.pivot.x) / sprite.pixelsPerUnit,
                (p.y * sprite.rect.height - sprite.pivot.y) / sprite.pixelsPerUnit, 0);

        private static BoneWeight Weight(Vector2 p, Vector2[] points, int type, int facing, float[] values)
        {
            System.Array.Clear(values, 0, values.Length);
            var chest = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.35f, .71f, p.y));
            var head = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.78f, .88f, p.y));
            values[0] = 1 - chest; values[1] = chest * (1 - head); values[2] = head;
            var center = Mathf.Lerp(points[0].x, points[1].x, chest);
            var coreWidth = type == 0 ? Mathf.Lerp(.19f, .145f, chest) : Mathf.Lerp(.20f, .24f, chest);
            var outside = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(coreWidth - .04f, coreWidth + .025f, Mathf.Abs(p.x - center)));
            var side = facing == 2 || facing == 6;
            var closest = float.MaxValue; var arm = -1; var segment = 0; var along = 0f;
            for (var chain = 0; chain < (type == 0 ? 2 : 4); chain++)
            {
                var start = chain < 2 ? 3 + chain * 3 : 15 + (chain - 2) * 3;
                var parts = side && type == 1 && start == 3 ? 3 : 2;
                for (var part = 0; part < parts; part++)
                {
                    // The witness has a long claw below its visible wrist. Its final painted
                    // segment follows the wrist bone, rather than borrowing the opposite arm.
                    var end = part == 2 ? (facing == 6 ? new Vector2(.87f, .20f) : new Vector2(.32f, .16f)) : points[start + part + 1];
                    var distance = Segment(p, points[start + part], end, out var t);
                    if (distance >= closest) continue;
                    closest = distance; arm = start; segment = part; along = t;
                }
            }
            var sideArmInfluence = 0f;
            if (arm >= 0)
            {
                var mask = outside;
                if (side && arm == 3)
                {
                    // The near forearm is drawn over the torso. Admit only a narrow capsule of
                    // those pixels; a broad body mask would stretch the abdomen with the hand.
                    var narrow = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.018f, type == 0 ? .043f : .068f, closest));
                    var shoulderBlend = segment == 0 ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.2f, .75f, along)) : 1;
                    mask = Mathf.Max(mask, narrow * shoulderBlend * .95f);
                }
                var influence = (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.025f, type == 0 ? .075f : .065f, closest))) * mask;
                if (side && type == 1) sideArmInfluence = influence;
                var distal = segment == 2 ? 0 : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.68f, 1, along));
                for (var i = 0; i < BoneCount; i++) values[i] *= 1 - influence;
                values[arm + segment] += influence * (1 - distal);
                if (distal > 0) values[arm + segment + 1] += influence * distal;
            }
            var legTop = type == 0 ? .13f : .39f;
            var legWeight = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(legTop - .045f, legTop + .025f, p.y));
            // Long side-view claws overlap the legs in image Y. Keep their wrist influence
            // instead of replacing the entire lower silhouette with knee/foot weights.
            legWeight *= 1 - sideArmInfluence;
            if (legWeight > 0)
            {
                var leftDistance = Segment(p, points[9], points[10], out _) + Segment(p, points[10], points[11], out _);
                var rightDistance = Segment(p, points[12], points[13], out _) + Segment(p, points[13], points[14], out _);
                var leg = leftDistance < rightDistance ? 9 : 12;
                var knee = points[leg + 1].y;
                var lower = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(knee - .045f, knee + .045f, p.y));
                var foot = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.055f, .09f, p.y));
                for (var i = 0; i < BoneCount; i++) values[i] *= 1 - legWeight;
                values[leg] += legWeight * (1 - lower);
                values[leg + 1] += legWeight * lower * (1 - foot);
                values[leg + 2] += legWeight * lower * foot;
            }
            if (type == 0 && p.y > .12f && p.y < .5f)
            {
                var hem = Mathf.Clamp01((.5f - p.y) / .25f) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.09f, .20f, Mathf.Abs(p.x - center))) * .72f;
                for (var i = 0; i < BoneCount; i++) values[i] *= 1 - hem;
                values[p.x < center ? 21 : 22] += hem;
            }
            if (type == 0 && p.y > .4f && p.y < .69f)
            {
                var tendrils = (1 - Mathf.Clamp01(Mathf.Abs(p.x - center) / .10f)) * Mathf.Sin(Mathf.InverseLerp(.4f, .69f, p.y) * Mathf.PI) * .65f;
                for (var i = 0; i < BoneCount; i++) values[i] *= 1 - tendrils;
                values[23] += tendrils;
            }
            if (side && type == 1)
            {
                // A claw's separate painted fingers must all follow the wrist. A distance capsule
                // alone left the outer fingers on knee weights, stretching connecting triangles.
                // This silhouette support includes transparent gaps between fingers; its soft edge
                // lies in the empty gap beside the leg, and blends only near the attached wrist.
                var claw = SideWitnessClaw(p, facing);
                for (var i = 0; i < BoneCount; i++) values[i] *= 1 - claw;
                values[5] += claw;
            }
            var a = 0; var b = 0; var c = 0; var d = 0;
            for (var i = 0; i < BoneCount; i++)
            {
                if (values[i] > values[a]) a = i;
            }
            var wa = values[a]; values[a] = -1;
            for (var i = 0; i < BoneCount; i++) if (values[i] > values[b]) b = i;
            var wb = values[b]; values[b] = -1;
            for (var i = 0; i < BoneCount; i++) if (values[i] > values[c]) c = i;
            var wc = values[c]; values[c] = -1;
            for (var i = 0; i < BoneCount; i++) if (values[i] > values[d]) d = i;
            var wd = values[d]; var sum = wa + wb + wc + wd;
            return new BoneWeight { boneIndex0 = a, boneIndex1 = b, boneIndex2 = c, boneIndex3 = d,
                weight0 = wa / sum, weight1 = wb / sum, weight2 = wc / sum, weight3 = wd / sum };
        }

        private static float Segment(Vector2 p, Vector2 a, Vector2 b, out float along)
        {
            along = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / Mathf.Max(.00001f, (b - a).sqrMagnitude));
            return Vector2.Distance(p, Vector2.Lerp(a, b, along));
        }

        private static float SideWitnessClaw(Vector2 p, int facing)
        {
            if (facing == 6)
            {
                var boundary = p.y >= .46f ? Mathf.Lerp(.735f, .675f, Mathf.InverseLerp(.46f, .54f, p.y)) :
                    p.y >= .38f ? Mathf.Lerp(.75f, .735f, Mathf.InverseLerp(.38f, .46f, p.y)) :
                    Mathf.Lerp(.67f, .75f, Mathf.InverseLerp(.26f, .38f, p.y));
                var horizontal = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(boundary - .035f, boundary + .035f, p.x));
                var attachedWrist = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.49f, .59f, p.y));
                return horizontal * attachedWrist;
            }
            var rightEdge = Mathf.Lerp(.44f, .46f, Mathf.InverseLerp(.35f, .43f, p.y));
            var leftEdge = Mathf.Lerp(.23f, .32f, Mathf.InverseLerp(.30f, .43f, p.y));
            var right = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(rightEdge - .035f, rightEdge + .035f, p.x));
            var left = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(leftEdge - .035f, leftEdge + .035f, p.x));
            var wrist = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.35f, .45f, p.y));
            return left * right * wrist;
        }

        private static Vector2[] Landmarks(int type, int facing)
        {
            // Normalized image coordinates (Y up), authored for each actual directional silhouette.
            // Left/right here mean image-space limbs; the front attack follows the visible long arm.
            var p = new Vector2[BoneCount];
            var side = facing == 2 || facing == 6;
            var back = facing >= 3 && facing <= 5;
            var mirror = facing >= 1 && facing <= 3;
            if (type == 0)
            {
                p[0] = new Vector2(.52f, .42f); p[1] = new Vector2(.51f, .77f); p[2] = new Vector2(.52f, .89f);
                SetChain(p, 3, .35f,.81f, .27f,.72f, .28f,.61f);
                SetChain(p, 6, .69f,.79f, .75f,.57f, .78f,.32f);
                if (side)
                {
                    p[0].x = .54f; p[1].x = .55f; p[2].x = .55f;
                    SetChain(p, 3, .45f,.82f, .40f,.74f, .44f,.63f);
                    SetChain(p, 6, .64f,.79f, .68f,.57f, .67f,.30f);
                }
                else if (back)
                {
                    SetChain(p, 3, .35f,.81f, .25f,.63f, .23f,.39f);
                    SetChain(p, 6, .67f,.8f, .74f,.69f, .72f,.59f);
                }
                SetChain(p, 9, .45f,.16f, .44f,.08f, .43f,.027f);
                SetChain(p, 12, .57f,.16f, .58f,.08f, .59f,.025f);
            }
            else
            {
                p[0] = new Vector2(.50f,.43f); p[1] = new Vector2(.50f,.74f); p[2] = new Vector2(.49f,.89f);
                SetChain(p, 3, .30f,.76f, .15f,.68f, .08f,.59f);
                SetChain(p, 6, .75f,.77f, .88f,.66f, .94f,.28f);
                SetChain(p, 15, .31f,.65f, .19f,.46f, .17f,.36f);
                SetChain(p, 18, .73f,.66f, .78f,.51f, .69f,.43f);
                if (side)
                {
                    p[0].x = .57f; p[1].x = .56f; p[2].x = .41f;
                    SetChain(p, 3, .39f,.78f, .28f,.61f, .20f,.49f);
                    SetChain(p, 6, .68f,.77f, .74f,.57f, .65f,.22f);
                    SetChain(p, 15, .38f,.67f, .24f,.55f, .25f,.40f);
                    SetChain(p, 18, .59f,.67f, .52f,.54f, .40f,.48f);
                }
                else if (back)
                {
                    SetChain(p, 3, .28f,.77f, .16f,.59f, .10f,.25f);
                    SetChain(p, 6, .77f,.77f, .90f,.69f, .93f,.54f);
                    SetChain(p, 15, .33f,.68f, .22f,.52f, .18f,.39f);
                    SetChain(p, 18, .74f,.67f, .83f,.57f, .79f,.45f);
                }
                SetChain(p, 9, .38f,.39f, .35f,.19f, .34f,.035f);
                SetChain(p, 12, .61f,.39f, .65f,.19f, .66f,.035f);
            }
            if (type == 0)
            {
                for (var i = 15; i < 21; i++) p[i] = p[i - 12];
            }
            p[21] = new Vector2(.38f,.39f); p[22] = new Vector2(.66f,.39f); p[23] = new Vector2(.51f,.66f);
            if (mirror) for (var i = 0; i < BoneCount; i++) p[i].x = 1 - p[i].x;
            if (side)
            {
                // These are separately painted E/W views: the visible bent/long limbs cannot
                // share a mirrored landmark layout. Front and diagonal rigs remain unchanged.
                if (type == 0 && facing == 6)
                {
                    p[0] = new Vector2(.49f,.42f); p[1] = new Vector2(.52f,.77f); p[2] = new Vector2(.59f,.90f);
                    SetChain(p, 3, .51f,.81f, .45f,.73f, .59f,.61f);
                    SetChain(p, 6, .66f,.78f, .64f,.60f, .62f,.35f);
                }
                else if (type == 0)
                {
                    p[0] = new Vector2(.53f,.42f); p[1] = new Vector2(.49f,.77f); p[2] = new Vector2(.37f,.90f);
                    SetChain(p, 3, .51f,.81f, .56f,.58f, .47f,.32f);
                    SetChain(p, 6, .35f,.78f, .36f,.60f, .37f,.35f);
                }
                else if (facing == 6)
                {
                    p[0] = new Vector2(.50f,.43f); p[1] = new Vector2(.50f,.75f); p[2] = new Vector2(.62f,.88f);
                    SetChain(p, 3, .42f,.76f, .53f,.60f, .80f,.54f);
                    SetChain(p, 6, .69f,.70f, .83f,.61f, .91f,.49f);
                    SetChain(p, 15, .38f,.65f, .39f,.55f, .58f,.43f);
                    SetChain(p, 18, .63f,.66f, .76f,.61f, .85f,.52f);
                }
                else
                {
                    p[0] = new Vector2(.57f,.43f); p[1] = new Vector2(.57f,.75f); p[2] = new Vector2(.34f,.88f);
                    SetChain(p, 3, .61f,.75f, .65f,.61f, .44f,.34f);
                    SetChain(p, 6, .40f,.69f, .22f,.61f, .18f,.45f);
                    SetChain(p, 15, .52f,.65f, .48f,.54f, .31f,.44f);
                    SetChain(p, 18, .40f,.66f, .30f,.61f, .24f,.52f);
                }
            }
            return p;
        }

        private static void SetChain(Vector2[] p, int index, float x, float y, float ex, float ey, float hx, float hy)
        { p[index] = new Vector2(x,y); p[index + 1] = new Vector2(ex,ey); p[index + 2] = new Vector2(hx,hy); }

        private void OnEnable()
        { if (_skin != null) _skin.enabled = _visible && IsRigged; }
        private void OnDisable()
        { if (_skin != null) _skin.enabled = false; }
        private void OnDestroy()
        {
            if (_skin != null)
            {
                _skin.enabled = false;
                _skin.SetBoneTransforms(System.Array.Empty<Transform>());
                _skin.SetRootBone(null);
            }
            if (_renderer != null && _current != null && _renderer.sprite == _current.Sprite) _renderer.sprite = SourceSprite;
            foreach (var view in _views.Values) if (view.Sprite != null) Destroy(view.Sprite);
            _views.Clear();
            if (_bones[0] != null) Destroy(_bones[0].gameObject);
        }
    }
}
