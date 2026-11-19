using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Whisper.Narrative;

namespace Whisper.Presentation
{
    /// <summary>Board, converse on deck, pole away, then commit a run behind a fade.</summary>
    public sealed class HomeDepartureSequence : MonoBehaviour
    {
        public enum DeparturePhase { Idle, Boarding, Conversation, Sailing, Arriving }
        private CampaignNarrativeBridge _bridge;
        private HomeWhitebox _home;
        private Transform _player;
        private Rigidbody2D _body;
        private bool _simulated;
        private CA01VideoMotionTrial[] _visuals;
        private YSortRenderer[] _sorters;
        private bool[] _sortEnabled;
        private SortingGroup _playerGroup,_ferryGroup;
        private HomeActorSort _ferrySort;
        private Image _fade;
        private Coroutine _routine;
        private Vector3 _startPoint;
        public DeparturePhase Phase { get; private set; }
        public bool Busy => Phase != DeparturePhase.Idle;
        public bool AwaitingDeparture => Phase == DeparturePhase.Conversation;
        public bool ControlsCamera => false;
        public bool UsesMapPresentation => !HasFerryMovies;
        private bool HasFerryMovies => _bridge.Movies != null && MovementMoviePlayer.Available("c03_board") &&
            MovementMoviePlayer.Available("c04_sit") && MovementMoviePlayer.Available("c05_depart") &&
            MovementMoviePlayer.Available("c06_arrive");
        public int CompletedCrossings { get; private set; }
        public event Action<DeparturePhase> PhaseChanged;
        public void Initialize(CampaignNarrativeBridge bridge)
        {
            _bridge=bridge;_player=bridge.Campaign.PlayerObject.transform;
            _body=_player.GetComponent<Rigidbody2D>();
            _visuals=_player.GetComponentsInChildren<CA01VideoMotionTrial>(true);
            var overlay=new GameObject("Crossing fade",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            overlay.transform.SetParent(transform,false);
            var canvas=overlay.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=1000;
            _fade=CanvasUi.Image("Fade",overlay.transform,new Color(.025f,.045f,.055f,0));
            _fade.gameObject.SetActive(false);
        }
        private void SetPhase(DeparturePhase phase)
        { Phase=phase;PhaseChanged?.Invoke(phase);_bridge.Campaign.RefreshNarrativeControls(); }
        public bool Board(Action seated)
        {
            if(!isActiveAndEnabled || !gameObject.activeInHierarchy || Busy || !_bridge.InHome || _bridge.Home==null)return false;
            _home=_bridge.Home;_home.ResetFerry();_home.InteractionsEnabled=false;
            _startPoint=_player.position;_simulated=_body.simulated;_body.linearVelocity=Vector2.zero;_body.simulated=false;
            _sorters=_player.GetComponentsInChildren<YSortRenderer>(true);_sortEnabled=new bool[_sorters.Length];
            for(int i=0;i<_sorters.Length;i++){_sortEnabled[i]=_sorters[i].enabled;_sorters[i].enabled=false;}
            _playerGroup=_player.GetComponent<SortingGroup>();
            if(_playerGroup!=null)_playerGroup.sortingOrder=3200;
            _ferrySort=_home.Ferryman!=null?_home.Ferryman.GetComponent<HomeActorSort>():null;
            _ferryGroup=_home.Ferryman!=null?_home.Ferryman.GetComponent<SortingGroup>():null;
            if(_ferrySort!=null)_ferrySort.enabled=false;
            if(_ferryGroup!=null)_ferryGroup.sortingOrder=3199;
            _bridge.Campaign.Soundscape?.EndNpcDialogue();
            SetPhase(DeparturePhase.Boarding);
            _routine=StartCoroutine(Boarding(seated));return true;
        }
        private IEnumerator Boarding(Action seated)
        {
            if (HasFerryMovies)
            {
                // The authored boarding and seated clips stay silent. The portrait window owns speech.
                yield return _bridge.Movies.Play("c03_board", holdLast: true);
                yield return _bridge.Movies.Play("c04_sit", holdLast: true);
                _player.position=_home.SeatPoint;
                if(_home.Ferryman!=null)_home.Ferryman.position=_home.FerrymanSeatPoint;
                Pose("idle",Vector2.left,0);
                _bridge.Movies.HoldForConversation();
                _routine=null;SetPhase(DeparturePhase.Conversation);seated?.Invoke();
                yield break;
            }
            yield return MovePlayer(_startPoint,_home.BoardingPoint,.55f,"walk");
            var from=_player.position;var ferryFrom=_home.Ferryman!=null?_home.Ferryman.position:Vector3.zero;
            for(float t=0;t<1.05f;t+=Time.unscaledDeltaTime)
            {
                var a=Mathf.SmoothStep(0,1,t/1.05f);
                _player.position=Vector3.Lerp(from,_home.SeatPoint,a)+Vector3.up*(Mathf.Sin(a*Mathf.PI)*.15f);
                if(_home.Ferryman!=null)_home.Ferryman.position=Vector3.Lerp(ferryFrom,_home.FerrymanSeatPoint,a);
                Pose("walk",_home.SeatPoint-from,t);CameraPose(Mathf.Clamp01((t+.55f)/1.6f));yield return null;
            }
            _player.position=_home.SeatPoint;
            if(_home.Ferryman!=null)_home.Ferryman.position=_home.FerrymanSeatPoint;
            for(float t=0;t<.65f;t+=Time.unscaledDeltaTime){Pose("interact",Vector2.left,t);CameraPose(1);yield return null;}
            Pose("idle",Vector2.left,0);_routine=null;SetPhase(DeparturePhase.Conversation);seated?.Invoke();
        }
        private IEnumerator MovePlayer(Vector3 from,Vector3 to,float duration,string action)
        {
            for(float t=0;t<duration;t+=Time.unscaledDeltaTime)
            { _player.position=Vector3.Lerp(from,to,Mathf.SmoothStep(0,1,t/duration));Pose(action,to-from,t);CameraPose(Mathf.Clamp01(t/1.6f));yield return null; }
            _player.position=to;
        }
        public bool Depart()
        {
            if(!isActiveAndEnabled || !gameObject.activeInHierarchy || !AwaitingDeparture)return false;
            SetPhase(DeparturePhase.Sailing);
            // Only the visible conversation owns an NPC voice turn. Music continues during sailing.
            _bridge.Facilities?.Close();
            _routine=StartCoroutine(Sail());return true;
        }
        private IEnumerator Sail()
        {
            if (HasFerryMovies)
            {
                yield return _bridge.Movies.Play("c05_depart", holdLast: true);
                yield return _bridge.Movies.Play("c06_arrive", holdLast: true);
            }
            else
            {
            var boat=_home.Boat.position;var passenger=_player.position;var ferryman=_home.Ferryman.position;
            var reduced=CombatEffects.ReducedMotion;
            const float duration=3.6f;
            for(float t=0;t<duration;t+=Time.unscaledDeltaTime)
            {
                float a=t/duration;var shift=_home.SailingOffset*Mathf.SmoothStep(0,1,a);
                var bob=reduced?Vector3.zero:Vector3.up*Mathf.Sin(t*3f)*.025f;
                _home.Boat.position=boat+shift+bob;_player.position=passenger+shift+bob;_home.Ferryman.position=ferryman+shift+bob;
                _home.PoseFerry(Mathf.Sin(t*4.3f)*28f-8f);Pose("idle",Vector2.left,t);
                // Keep the whole map visible while the boat leaves the quay.
                yield return null;
            }
            }
            yield return FadeMovieBoundary(true, .16f);
            yield return null; // Render the cover before committing the persistent run.
            SetPhase(DeparturePhase.Arriving);
            RestoreActors(false);
            // BeginRun writes the run ID before destroying the home. A failed save returns to the dock.
            _bridge.Campaign.StartNextDeparture();
            _bridge.Movies?.Hide();
            if(_bridge.InHome)
            {
                if(_home!=null){_home.ResetFerry();_player.position=_home.BoardingPoint;}
                _bridge.Campaign.ShowNotice("出发进度未能保存，请稍后重试。",5);
            }
            else CompletedCrossings++;
            _home=null;
            for(float t=0;t<.18f;t+=Time.unscaledDeltaTime){SetFade(1-t/.18f);yield return null;}
            SetFade(0);_fade.gameObject.SetActive(false);_routine=null;SetPhase(DeparturePhase.Idle);
        }
        private IEnumerator FadeMovieBoundary(bool covered, float seconds)
        {
            _fade.gameObject.SetActive(true);
            float from = _fade.color.a;
            float target = covered ? 1 : 0;
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            { SetFade(Mathf.Lerp(from, target, t / seconds)); yield return null; }
            SetFade(target);
            if (!covered) _fade.gameObject.SetActive(false);
        }
        public void Disembark()
        {
            // Closing a Canvas during scene teardown must never start another crossing coroutine.
            if(!isActiveAndEnabled || !gameObject.activeInHierarchy || !AwaitingDeparture)return;
            SetPhase(DeparturePhase.Boarding);_routine=StartCoroutine(ReturnToDock());
        }
        private IEnumerator ReturnToDock()
        {
            if (_bridge.Movies != null) yield return _bridge.Movies.RevealWorld(.18f);
            yield return MovePlayer(_player.position,_home.BoardingPoint,.65f,"walk");
            RestoreActors(false);_home.ResetFerry();_routine=null;SetPhase(DeparturePhase.Idle);
        }
        private void CameraPose(float amount,Vector3 offset=default)
        {
            // The narrative bridge fits the map; local actor animation never takes the camera.
        }
        private void Pose(string action,Vector2 direction,float age)
        { foreach(var visual in _visuals)if(visual!=null)visual.SetCinematicPose(action,direction,age); }
        private void SetFade(float alpha){var color=_fade.color;color.a=Mathf.Clamp01(alpha);_fade.color=color;}
        private void RestoreActors(bool placeOnDock)
        {
            if(_body!=null){_body.simulated=_simulated;_body.linearVelocity=Vector2.zero;}
            if(_visuals!=null)foreach(var v in _visuals)if(v!=null)v.ClearCinematicPose();
            if(_sorters!=null)for(int i=0;i<_sorters.Length;i++)if(_sorters[i]!=null)_sorters[i].enabled=_sortEnabled[i];
            if(_ferrySort!=null)_ferrySort.enabled=true;
            // Scene unload can destroy the player before this bridge receives OnDisable.
            if(placeOnDock && _home!=null && _player!=null)_player.position=_home.BoardingPoint;
        }
        public void Cancel()
        {
            if(_routine!=null)StopCoroutine(_routine);_routine=null;
            if (Busy) { _bridge?.Movies?.Cancel(); _bridge?.Campaign?.Soundscape?.EndNpcDialogue(); }
            if(Busy){RestoreActors(true);if(_home!=null)_home.ResetFerry();}
            if(_fade!=null){SetFade(0);_fade.gameObject.SetActive(false);}
            Phase=DeparturePhase.Idle;_home=null;
            if(_bridge!=null && _bridge.Campaign!=null)_bridge.Campaign.RefreshNarrativeControls();
        }
        private void OnDisable(){Cancel();}
    }
}
