using System.Collections.Generic;
using UnityEngine;

namespace Whisper.Presentation
{
    /// <summary>Small physical props. Interaction arrows are rendered by the shared world-sign layer.</summary>
    public sealed class InvestigationArtifactView : MonoBehaviour
    {
        private static readonly Dictionary<string, Sprite> Sprites = new();
        private SpriteRenderer _renderer;
        private AudioSource _pipe;
        private AudioClip _pipeClip;
        private Whisper.Levels.DrownedPortCampaign _campaign;
        private float _closing = -1;
        private Transform _plate, _weight, _pin, _chain, _door;
        private Transform _mechanismArt;
        private SpriteRenderer _chainRenderer;
        private float _chainWidthScale;
        public bool SealClosed { get; private set; }
        public bool IsClosing => _closing >= 0;
        public AudioSource PipeSource => _pipe;
        public Transform CopperPlate => _plate;
        public Transform Counterweight => _weight;
        public Transform HumanDoor => _door;

        public void SetArtworkOffset(Vector2 offset)
        {
            if (_mechanismArt != null) _mechanismArt.localPosition = offset;
        }

        public static InvestigationArtifactView Install(GameObject owner, string kind, bool closed, Whisper.Levels.DrownedPortCampaign campaign,
            string archiveId = null)
        {
            var view = owner.AddComponent<InvestigationArtifactView>();
            view._campaign = campaign;
            view._renderer = owner.AddComponent<SpriteRenderer>();
            var clueIcon = kind != "seal" ? ContentIconCatalog.Clue(archiveId) : null;
            view._renderer.sprite = clueIcon != null ? clueIcon : GetSprite(closed ? "seal_closed" : kind ?? "paper");
            if (clueIcon != null)
            {
                var scale = 1.1f / Mathf.Max(clueIcon.bounds.size.x, clueIcon.bounds.size.y);
                owner.transform.localScale = new Vector3(scale, scale, 1);
            }
            view._renderer.sortingOrder = YSortRenderer.CalculateSortingOrder(owner.transform.position.y, 1000, 100);
            view.SealClosed = closed;
            if (kind == "seal") view.BuildMechanism(closed);
            if (kind == "seal" && !closed) view.CreatePipeResonance();
            return view;
        }

        public void CloseListeningWindow()
        {
            if (SealClosed || IsClosing) return;
            _closing = 0;
        }

        private void Update()
        {
            if (_pipe != null && !SealClosed)
            {
                var audible = _campaign != null && _campaign.PostVictoryInvestigation && _campaign.Narrative?.MenuOpen != true &&
                    !_campaign.PresentationMenuOpen && !_campaign.SanCollapseActive &&
                    !_campaign.SanRecoveryVisit && _campaign.CurrentRoomObject != null &&
                    transform.IsChildOf(_campaign.CurrentRoomObject.transform);
                var distance = _campaign != null ? Vector2.Distance(_campaign.PlayerObject.transform.position, transform.position) : 100;
                _pipe.volume = audible ? Mathf.Clamp01(1 - distance / 12f) * .16f * PresentationSettings.AmbienceVolume : 0;
                if (audible && !_pipe.isPlaying) _pipe.Play();
            }
            if (_closing < 0) return;
            _closing += Time.unscaledDeltaTime;
            var t = Mathf.Clamp01(_closing / .9f);
            SetMechanismPose(t);
            if (t >= 1)
            {
                SealClosed = true; _closing = -1;
                if (_pipe != null) _pipe.Stop();
            }
        }

        private void BuildMechanism(bool closed)
        {
            // The riveted human door remains fixed. Only the external listening hardware moves.
            _renderer.sprite = MechanismSprite("frame");
            _renderer.enabled = false;
            _mechanismArt = new GameObject("贴墙听窗机关").transform;
            _mechanismArt.SetParent(transform, false);
            Part("窄听窗框", "frame", Vector2.zero, 1.5f, 0);
            // The owner remains unscaled: child travel and interaction anchors use world units.
            _door = Part("铆死的人行门", "door", new Vector2(-1.5f, 0), 1.5f, 0);
            _plate = Part("闭听铜片", "plate", Vector2.zero, 1.34f, 2);
            _weight = Part("坠铁", "weight", Vector2.zero, .55f, 2);
            _pin = Part("外侧卡件", "pin", Vector2.zero, .5f, 3);
            _chain = Part("控制链", "chain", Vector2.zero, .09f, 1);
            _chainWidthScale = _chain.localScale.x;
            _chainRenderer = _chain.GetComponent<SpriteRenderer>();
            _chainRenderer.drawMode = SpriteDrawMode.Tiled;
            _chainRenderer.tileMode = SpriteTileMode.Continuous;
            SetMechanismPose(closed ? 1 : 0);
        }

        private Transform Part(string label, string kind, Vector2 position, float width, int order)
        {
            var owner = new GameObject(label);
            owner.transform.SetParent(_mechanismArt != null ? _mechanismArt : transform, false);
            owner.transform.localPosition = position;
            var renderer = owner.AddComponent<SpriteRenderer>();
            renderer.sprite = MechanismSprite(kind);
            var scale = width / renderer.sprite.bounds.size.x;
            owner.transform.localScale = new Vector3(scale, scale, 1);
            renderer.sortingOrder = _renderer.sortingOrder + order;
            return owner.transform;
        }

        private void SetMechanismPose(float t)
        {
            if (_plate == null) return;
            var fall = Mathf.Clamp01((t - .2f) / .8f);
            fall *= fall;
            _pin.localPosition = new Vector3(Mathf.Lerp(.72f, 1.3f, Mathf.Clamp01(t * 5)), 1.15f - .35f * fall, 0);
            _weight.localPosition = new Vector3(1.22f, Mathf.Lerp(1.8f, .08f, fall), 0);
            _plate.localPosition = new Vector3(0, Mathf.Lerp(1.45f, .18f, fall), 0);
            _chain.localPosition = new Vector3(1.22f, _weight.localPosition.y + .5f, 0);
            // Reveal more links as the weight falls, keeping each painted link's proportions.
            _chainRenderer.size = new Vector2(_chainRenderer.sprite.bounds.size.x,
                Mathf.Max(.01f, 2.6f - _chain.localPosition.y) / _chainWidthScale);
        }

        private static Sprite MechanismSprite(string part)
        {
            var key = "mechanism/" + part;
            if (Sprites.TryGetValue(key, out var sprite) && sprite != null) return sprite;
            sprite = Resources.Load<Sprite>("Investigation/Mechanism/" + part);
            if (sprite == null) throw new System.InvalidOperationException("Missing listening-window part: " + part);
            Sprites[key] = sprite;
            return sprite;
        }

        private void CreatePipeResonance()
        {
            // An impersonal, wordless pipe resonance; never repurpose a god's recording.
            const int rate = 22050, seconds = 4;
            var samples = new float[rate * seconds];
            for (var i = 0; i < samples.Length; i++)
            {
                var t = (float)i / rate;
                var envelope = .5f + .5f * Mathf.Sin(2 * Mathf.PI * .75f * t);
                samples[i] = (.12f * Mathf.Sin(2 * Mathf.PI * 83 * t) + .045f * Mathf.Sin(2 * Mathf.PI * 249 * t)) * envelope;
            }
            _pipeClip = AudioClip.Create("听窗残响", samples.Length, 1, rate, false);
            _pipeClip.SetData(samples, 0);
            _pipe = gameObject.AddComponent<AudioSource>();
            _pipe.playOnAwake = false; _pipe.loop = true; _pipe.spatialBlend = 0; _pipe.volume = 0;
            _pipe.clip = _pipeClip;
        }

        private void OnDestroy() { if (_pipeClip != null) Destroy(_pipeClip); }

        private static Sprite GetSprite(string kind)
        {
            if (Sprites.TryGetValue(kind, out var sprite) && sprite != null) return sprite;
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            { name = "Investigation " + kind, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            var ink = new Color(.15f, .20f, .21f);
            var edge = new Color(.37f, .31f, .21f);
            var paper = new Color(.80f, .74f, .56f);
            var copper = new Color(.63f, .45f, .27f);
            for (var y = 0; y < size; y++) for (var x = 0; x < size; x++)
            {
                var c = Color.clear;
                if (kind == "door")
                {
                    if (x >= 3 && x <= 28 && y <= 30) c = x <= 5 || x >= 26 || y <= 2 || y >= 28 ? edge : ink;
                    if (x >= 6 && x <= 25 && (y == 11 || y == 12 || y == 20 || y == 21)) c = copper;
                    if ((x == 7 || x == 24) && (y == 8 || y == 24)) c = paper;
                }
                else if (kind == "chain")
                { if ((x == 15 || x == 16) && y % 4 < 3) c = copper; }
                else if (kind == "plate" || kind == "weight")
                {
                    if (x >= 2 && x <= 29 && y >= 1 && y <= 30)
                        c = x <= 4 || x >= 27 || y <= 3 || y >= 28 ? edge : kind == "plate" ? copper : ink;
                    if (kind == "plate" && x % 9 == 0 && y % 9 == 0) c = paper;
                }
                else if (kind == "seal" || kind == "seal_closed")
                {
                    if (x >= 3 && x <= 28 && y >= 3 && y <= 28)
                        c = x <= 5 || x >= 26 || y <= 5 || y >= 26 ? edge : ink;
                    if (x >= 7 && x <= 24 && y >= 7 && y <= (kind == "seal_closed" ? 24 : 14))
                        c = (x + y) % 6 == 0 ? paper : copper;
                    if (kind == "seal" && x >= 14 && x <= 17 && y >= 12 && y <= 30) c = paper;
                }
                else if (kind == "metal")
                {
                    if (x >= 4 && x <= 27 && y >= 9 && y <= 21)
                        c = y == 9 || y == 21 || x == 4 || x == 27 ? edge : copper;
                    if (x >= 8 && x <= 23 && (y == 13 || y == 17)) c = paper;
                    if (x == 13 && y >= 9 && y <= 20) c = ink;
                }
                else
                {
                    if (x >= 7 && x <= 25 && y >= 3 && y <= 27)
                        c = x == 7 || x == 25 || y == 3 || y == 27 ? edge : paper;
                    if (x >= 11 && x <= 21 && (y == 20 || y == 16 || y == 12 || (y == 8 && x < 17))) c = ink;
                    if (x >= 21 && y >= 23 && x + y > 47) c = edge;
                }
                pixels[y * size + x] = c;
            }
            texture.SetPixels(pixels); texture.Apply();
            sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, 0), 22);
            sprite.name = texture.name; Sprites[kind] = sprite; return sprite;
        }
    }
}
