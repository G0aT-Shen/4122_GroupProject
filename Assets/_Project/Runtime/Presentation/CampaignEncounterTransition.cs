using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Whisper.Levels;

namespace Whisper.Presentation
{
    /// <summary>Room-owned, cancellable presentation. Preview actors never have physics or damage.</summary>
    public sealed class CampaignEncounterTransition : MonoBehaviour
    {
        public enum Stage { Idle, Entry, Gap, Warning, Emerging, Clearing, Unlocking, Cancelled }
        public readonly struct Spawn
        {
            public readonly Vector2 Position;
            public readonly Sprite Sprite;
            public readonly Vector3 Scale;
            public readonly bool Elite;
            public Spawn(Vector2 position, Sprite sprite, Vector3 scale, bool elite)
            { Position = position; Sprite = sprite; Scale = scale; Elite = elite; }
        }
        public const float EntrySeconds = .25f, GapSeconds = .30f, RevealSeconds = .18f;
        public const float ClearSeconds = .45f, UnlockSeconds = .35f;
        private DrownedPortCampaign _campaign;
        private Spawn[] _spawns;
        private Action _announce, _complete;
        private Func<bool> _safe;
        private Func<Spawn[]> _replan;
        private float _age, _sealAmount, _unlockStart;
        private bool _announced, _paused;
        private readonly List<SpriteRenderer> _marks = new(), _ghosts = new();
        private readonly List<LineRenderer> _seals = new();
        private readonly List<Image> _edges = new();
        private Texture2D _texture, _arrowTexture;
        private Sprite _ordinary, _elite, _arrow;
        private Material _revealMaterial, _lineMaterial;
        private Canvas _edgeCanvas;
        public Stage CurrentStage { get; private set; }
        public bool WavePending => CurrentStage is Stage.Entry or Stage.Gap or Stage.Warning or Stage.Emerging;
        public bool Pending => WavePending || CurrentStage == Stage.Clearing;
        public bool EntryLocked => CurrentStage == Stage.Entry;
        public bool ExitReady { get; private set; }
        public int PreviewCount => _spawns?.Length ?? 0;
        public IReadOnlyList<Spawn> PlannedSpawns => _spawns ?? Array.Empty<Spawn>();
        public float WarningSeconds { get; private set; }
        public float UnlockProgress => ExitReady ? 1 : CurrentStage == Stage.Unlocking ? Mathf.Clamp01(_age / UnlockSeconds) : 0;
        public void RestoreUnlocked() { ExitReady = true; CurrentStage = Stage.Idle; SetSeals(0); }

        public static CampaignEncounterTransition Install(DrownedPortCampaign campaign, GameObject room, IEnumerable<Vector2> exits)
        {
            var transition = room.AddComponent<CampaignEncounterTransition>();
            transition._campaign = campaign;
            transition.CreateArtwork(exits);
            return transition;
        }

        public void BeginWave(Spawn[] spawns, bool entry, Action announce, Action complete, Func<bool> safe, Func<Spawn[]> replan)
        {
            ClearPreview();
            _spawns = spawns; _announce = announce; _complete = complete; _safe = safe; _replan = replan;
            _age = 0; _announced = false; ExitReady = false;
            WarningSeconds = .65f;
            foreach (var spawn in spawns) if (spawn.Elite) WarningSeconds = .9f;
            CurrentStage = entry ? Stage.Entry : Stage.Gap;
        }

        public void BeginClear(Action complete)
        {
            ClearPreview(); _spawns = null; _announce = null; _safe = null;
            _complete = complete; _age = 0; CurrentStage = Stage.Clearing;
        }

        public void BeginUnlock()
        {
            if (ExitReady || CurrentStage == Stage.Unlocking) return;
            ClearPreview(); _spawns = null; _announce = _complete = null; _safe = null;
            CurrentStage = Stage.Unlocking; _age = 0; _unlockStart = _sealAmount;
        }

        public void Cancel()
        {
            CurrentStage = Stage.Cancelled; _complete = _announce = null; _safe = null; _spawns = null;
            ClearPreview(); SetSeals(0);
        }

        // The existing explicit defeat-encounter debug action drains this work and kills actors
        // synchronously, before a physics step. Production callbacks never bypass the safety check.
        public void CompletePendingForDebug()
        {
            if (WavePending && !_announced) { _announced = true; _announce?.Invoke(); }
            if (Pending)
            {
                var callback = _complete;
                CurrentStage = Stage.Idle; _complete = _announce = null; _spawns = null; ClearPreview();
                callback?.Invoke();
            }
            else if (CurrentStage == Stage.Unlocking) { ExitReady = true; CurrentStage = Stage.Idle; SetSeals(0); }
        }

        private void Update()
        {
            if (_campaign == null || _campaign.CurrentRoomObject != gameObject || !_campaign.isActiveAndEnabled ||
                _campaign.PlayerHealth == null || _campaign.PlayerHealth.IsDead) { Cancel(); return; }
            if (CurrentStage == Stage.Cancelled) return;
            if (Time.deltaTime <= 0)
            {
                if (!_paused) RestartWarning();
                _paused = true; SetPreviewVisible(false); return;
            }
            _paused = false;
            _age += Time.deltaTime;
            switch (CurrentStage)
            {
                case Stage.Entry:
                    SetSeals(CombatEffects.ReducedMotion ? 1 : Mathf.Clamp01(_age / EntrySeconds));
                    if (_age >= EntrySeconds) StartWarning();
                    break;
                case Stage.Gap:
                    if (_age >= GapSeconds) StartWarning();
                    break;
                case Stage.Warning:
                    RefreshPreview(0);
                    if (_age >= WarningSeconds) { CurrentStage = Stage.Emerging; _age = 0; }
                    break;
                case Stage.Emerging:
                    RefreshPreview(Mathf.Clamp01(_age / RevealSeconds));
                    if (_age >= RevealSeconds && (_safe == null || _safe()))
                    {
                        var callback = _complete;
                        CurrentStage = Stage.Idle; _complete = _announce = null; ClearPreview(); _spawns = null;
                        callback?.Invoke();
                    }
                    else if (_age >= RevealSeconds + .5f && _replan != null)
                    {
                        var replacement = _replan();
                        if (replacement != null) { _spawns = replacement; RestartWarning(); }
                        else _age = RevealSeconds;
                    }
                    break;
                case Stage.Clearing:
                    SetSeals(CombatEffects.ReducedMotion ? 0 : 1 - Mathf.Clamp01(_age / ClearSeconds));
                    if (_age >= ClearSeconds)
                    { var callback = _complete; _complete = null; CurrentStage = Stage.Idle; callback?.Invoke(); }
                    break;
                case Stage.Unlocking:
                    SetSeals(CombatEffects.ReducedMotion ? 0 : _unlockStart * (1 - Mathf.Clamp01(_age / UnlockSeconds)));
                    if (_age >= UnlockSeconds) { ExitReady = true; CurrentStage = Stage.Idle; SetSeals(0); }
                    break;
            }
        }

        private void StartWarning()
        {
            CurrentStage = Stage.Warning; _age = 0; SetSeals(1);
            _campaign.RefreshEncounterControls();
            if (!_announced) { _announced = true; _announce?.Invoke(); }
            EnsurePreview(); RefreshPreview(0);
        }
        private void RestartWarning()
        {
            if (CurrentStage is Stage.Warning or Stage.Emerging) { CurrentStage = Stage.Warning; _age = 0; ClearPreview(); }
        }
        private void OnDisable() { RestartWarning(); SetPreviewVisible(false); }

        private void EnsurePreview()
        {
            if (_spawns == null || _marks.Count != 0) return;
            for (int i = 0; i < _spawns.Length; i++)
            {
                var spawn = _spawns[i];
                var mark = new GameObject("Spawn foot warning").AddComponent<SpriteRenderer>();
                mark.transform.SetParent(transform, false); mark.transform.position = spawn.Position;
                mark.sprite = spawn.Elite ? _elite : _ordinary;
                mark.sortingOrder = Mathf.Min(1800, YSortRenderer.CalculateSortingOrder(spawn.Position.y, 1000, 100) - 12);
                _marks.Add(mark);
                var ghost = new GameObject("Harmless emergence preview").AddComponent<SpriteRenderer>();
                ghost.transform.SetParent(transform, false); ghost.transform.position = spawn.Position;
                ghost.transform.localScale = spawn.Scale; ghost.sprite = spawn.Sprite;
                ghost.sortingOrder = YSortRenderer.CalculateSortingOrder(spawn.Position.y, 1000, 100);
                if (_revealMaterial != null) ghost.sharedMaterial = _revealMaterial;
                _ghosts.Add(ghost);
                var edge = new GameObject("Offscreen spawn direction", typeof(RectTransform)).AddComponent<Image>();
                edge.transform.SetParent(_edgeCanvas.transform, false); edge.sprite = _arrow; edge.raycastTarget = false;
                edge.rectTransform.sizeDelta = new Vector2(24, 24); _edges.Add(edge);
            }
        }
        private void RefreshPreview(float reveal)
        {
            EnsurePreview();
            for (int i = 0; i < _marks.Count; i++)
            {
                var point = _campaign.RoomCamera.WorldToViewportPoint(_spawns[i].Position);
                bool onscreen = point.z > 0 && point.x >= .03f && point.x <= .97f && point.y >= .03f && point.y <= .97f;
                _marks[i].enabled = onscreen;
                _marks[i].color = _spawns[i].Elite ? new Color(.85f,.68f,.36f,.9f) : new Color(.51f,.73f,.72f,.85f);
                _marks[i].transform.localScale = Vector3.one * (CombatEffects.ReducedMotion || CurrentStage == Stage.Emerging ? 1 : Mathf.Lerp(.85f, 1, Mathf.Clamp01(_age / WarningSeconds)));
                var ghost = _ghosts[i]; ghost.enabled = onscreen && reveal > 0;
                if (ghost.sprite != null && _revealMaterial != null)
                {
                    var block = new MaterialPropertyBlock();
                    block.SetFloat("_Reveal", reveal); block.SetFloat("_Bottom", ghost.sprite.bounds.min.y);
                    block.SetFloat("_Height", Mathf.Max(.001f, ghost.sprite.bounds.size.y)); ghost.SetPropertyBlock(block);
                }
                else ghost.color = new Color(1,1,1,reveal);
                var edge = _edges[i]; edge.gameObject.SetActive(!onscreen);
                edge.color = _marks[i].color;
                var direction = new Vector2(point.x - .5f, point.y - .5f);
                if (point.z < 0) direction = -direction;
                if (direction.sqrMagnitude < .001f) direction = Vector2.up;
                var scale = .46f / Mathf.Max(Mathf.Abs(direction.x), Mathf.Abs(direction.y));
                edge.rectTransform.anchorMin = edge.rectTransform.anchorMax = new Vector2(.5f,.5f) + direction * scale;
                edge.rectTransform.anchoredPosition = Vector2.zero;
                edge.rectTransform.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg-90);
            }
        }
        private void SetPreviewVisible(bool visible)
        { foreach (var mark in _marks) if(mark != null)mark.enabled = visible; foreach(var ghost in _ghosts)if(ghost != null)ghost.enabled = visible; foreach(var edge in _edges)if(edge != null)edge.gameObject.SetActive(visible); }
        private void ClearPreview()
        {
            SetPreviewVisible(false);
            foreach(var mark in _marks)if(mark != null)Destroy(mark.gameObject);
            foreach(var ghost in _ghosts)if(ghost != null)Destroy(ghost.gameObject);
            foreach(var edge in _edges)if(edge != null)Destroy(edge.gameObject);
            _marks.Clear();_ghosts.Clear();_edges.Clear();
        }

        private void CreateArtwork(IEnumerable<Vector2> exits)
        {
            _texture = new Texture2D(128,128,TextureFormat.RGBA32,false) { filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp };
            var pixels = new Color32[128*128];
            for(int y=0;y<64;y++)for(int x=0;x<128;x++)
            {
                float px=(x-63.5f)/56, py=(y-31.5f)/24, radius=Mathf.Sqrt(px*px+py*py);
                bool broken = (x/9+y/7)%5!=0;
                if(Mathf.Abs(radius-1)<.045f && broken) pixels[y*128+x]=new Color32(255,255,255,255);
                if((Mathf.Abs(radius-1)<.045f || Mathf.Abs(radius-.75f)<.045f) && broken)
                    pixels[(y+64)*128+x]=new Color32(255,255,255,255);
                if(y>20 && y<43 && Mathf.Abs(x-64-(y-32)/3)<2) pixels[(y+64)*128+x]=new Color32(255,255,255,255);
            }
            _texture.SetPixels32(pixels);_texture.Apply(false,true);
            _ordinary=Sprite.Create(_texture,new Rect(0,0,128,64),Vector2.one*.5f,48);
            _elite=Sprite.Create(_texture,new Rect(0,64,128,64),Vector2.one*.5f,48);
            _arrowTexture = new Texture2D(16,24,TextureFormat.RGBA32,false) { filterMode=FilterMode.Point };
            var arrowPixels = new Color32[16*24];
            for(int y=0;y<24;y++)for(int x=0;x<16;x++)
                if ((y<15 && x>=6 && x<=9) || (y>=12 && Mathf.Abs(x-7.5f)<(24-y)*.65f))
                    arrowPixels[y*16+x]=new Color32(255,255,255,255);
            _arrowTexture.SetPixels32(arrowPixels);_arrowTexture.Apply(false,true);
            _arrow=Sprite.Create(_arrowTexture,new Rect(0,0,16,24),Vector2.one*.5f,24);
            var shader=Resources.Load<Shader>("CombatTransitions/SpawnReveal");
            if(shader!=null)_revealMaterial=new Material(shader);
            _lineMaterial=new Material(Shader.Find("Sprites/Default"));
            foreach(var point in exits)
            {
                var seal=new GameObject("Exit seal - visual only").AddComponent<LineRenderer>();
                seal.transform.SetParent(transform,false);seal.useWorldSpace=false;seal.transform.position=point;
                seal.sharedMaterial=_lineMaterial;seal.positionCount=5;seal.startWidth=seal.endWidth=.045f;
                seal.SetPositions(new[]{new Vector3(-.65f,-.35f),new Vector3(-.3f,.08f),Vector3.zero,new Vector3(.3f,-.08f),new Vector3(.65f,.35f)});
                seal.sortingOrder=YSortRenderer.CalculateSortingOrder(point.y,1000,100)+4;_seals.Add(seal);
            }
            var canvasObject=new GameObject("Spawn edge hints",typeof(RectTransform));canvasObject.transform.SetParent(transform,false);
            _edgeCanvas=canvasObject.AddComponent<Canvas>();_edgeCanvas.renderMode=RenderMode.ScreenSpaceOverlay;_edgeCanvas.sortingOrder=40;
            SetSeals(0);
        }
        private void SetSeals(float amount)
        { _sealAmount=amount;foreach(var seal in _seals){if(seal==null)continue;seal.enabled=amount>0;seal.startColor=seal.endColor=new Color(.62f,.71f,.65f,amount);seal.transform.localScale=new Vector3(Mathf.Lerp(.05f,1,amount),1,1);} }
        private void OnDestroy()
        { if(_ordinary!=null)Destroy(_ordinary);if(_elite!=null)Destroy(_elite);if(_arrow!=null)Destroy(_arrow);if(_texture!=null)Destroy(_texture);if(_arrowTexture!=null)Destroy(_arrowTexture);if(_revealMaterial!=null)Destroy(_revealMaterial);if(_lineMaterial!=null)Destroy(_lineMaterial); }
    }
}
