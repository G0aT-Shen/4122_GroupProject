using System;
using System.Collections.Generic;
using UnityEngine;

namespace Whisper.Presentation
{
    public readonly struct HomeStation
    {
        private readonly Transform _anchor;
        public string Id { get; }
        public string Name { get; }
        public Vector3 Position => _anchor != null ? _anchor.position : Vector3.zero;
        internal HomeStation(string id, string name, Transform anchor) { Id=id; Name=name; _anchor=anchor; }
    }

    /// <summary>Authored home artwork, foot colliders and proximity. The historical type name is retained for saved scene compatibility.</summary>
    public sealed class HomeWhitebox : MonoBehaviour
    {
        [Serializable] public sealed class Polygon { public Vector2[] points; }
        [Serializable] public sealed class Obstacle { public string id; public Vector2[] points; }
        [Serializable] public sealed class Layer { public string id,resource,sorting; public int[] rectPx; public Vector2 footPx; public int order; public Vector2[] depthLinePx; }
        [Serializable] public sealed class Station { public string id,name,hint; public Vector2 pointPx; }
        [Serializable] public sealed class Npc { public string id,resource; public Vector2 footPx; public float scale=1; }
        [Serializable] public sealed class BoatData { public Vector2 footPx,boardingPx,seatPx,departureDirectionPx,ferrymanSeatPx; public string[] layers; }
        [Serializable] public sealed class Layout
        {
            public int[] canvasPx; public float pixelsPerUnit=48; public Vector2 originPx;
            public Polygon walkablePolygonPx; public Obstacle[] obstacles; public Layer[] layers;
            public Station[] stations; public Npc[] npcs; public BoatData boat;
        }
        private readonly List<HomeStation> _stations=new();
        private readonly Dictionary<string,string> _hints=new();
        private Transform _player;
        private Layout _layout;
        private PhysicsMaterial2D _stone;
        private GameObject _lampRepair,_bossRelic;
        private readonly List<GameObject> _evidence=new();
        private readonly List<UnityEngine.Sprite> _wallSprites=new();
        private Vector3 _boatRest,_ferrymanRest;
        private Vector3 _oarRest;
        public event Action<string> Interacted;
        public IReadOnlyList<HomeStation> Stations => _stations.AsReadOnly();
        public Vector3 ArrivalPoint { get; private set; }
        public Transform Boat { get; private set; }
        public Transform Ferryman { get; private set; }
        public Transform Doctor { get; private set; }
        public Transform OarPivot { get; private set; }
        public Vector3 BoardingPoint => ToWorld(_layout.boat.boardingPx);
        public Vector3 SeatPoint => ToWorld(_layout.boat.seatPx);
        public Vector3 FerrymanSeatPoint => ToWorld(_layout.boat.ferrymanSeatPx == Vector2.zero ? _layout.boat.seatPx+new Vector2(-24,-6) : _layout.boat.ferrymanSeatPx);
        public Vector3 SailingOffset => new Vector3(_layout.boat.departureDirectionPx.x,-_layout.boat.departureDirectionPx.y,0)/_layout.pixelsPerUnit;
        public string NearestStationId => Nearest()?.Id;
        public string InteractionHint { get { var station=Nearest(); return station.HasValue ? _hints[station.Value.Id] : ""; } }
        public Bounds WorldBounds => new(transform.TransformPoint(Vector3.zero),new Vector3(_layout.canvasPx[0],_layout.canvasPx[1],0)/_layout.pixelsPerUnit);
        public bool InteractionsEnabled { get; set; } = true;
        public static HomeWhitebox Create(Transform parent,Transform player)
        {
            var root=new GameObject("Home · 家"); root.transform.SetParent(parent,false);
            var home=root.AddComponent<HomeWhitebox>(); home._player=player; home.Build(); return home;
        }
        public Vector3 ToWorld(Vector2 pixel) => transform.TransformPoint(new Vector3(pixel.x-_layout.originPx.x,_layout.originPx.y-pixel.y,0)/_layout.pixelsPerUnit);
        private Vector2 Local(Vector2 pixel) => new((pixel.x-_layout.originPx.x)/_layout.pixelsPerUnit,(_layout.originPx.y-pixel.y)/_layout.pixelsPerUnit);
        private void Build()
        {
            var source=Resources.Load<TextAsset>("Home/layout");
            if(source==null) throw new InvalidOperationException("Home runtime layout is missing. Run HomeArtBuilder.Build().");
            _layout=JsonUtility.FromJson<Layout>(source.text);
            _stone=new PhysicsMaterial2D("Home stone"){friction=0,bounciness=0};
            var sea=Resources.Load<UnityEngine.Sprite>("Home/sea-tile");
            if(sea!=null)
            {
                var ocean=new GameObject("Open water").AddComponent<SpriteRenderer>();
                ocean.transform.SetParent(transform,false);ocean.sprite=sea;ocean.drawMode=SpriteDrawMode.Tiled;
                ocean.size=new Vector2(100,80);ocean.sortingOrder=-32000;
            }
            foreach(var layer in _layout.layers)
            {
                if(Array.IndexOf(_layout.boat.layers,layer.resource)>=0) continue;
                if(layer.sorting=="wall") { BuildWall(layer); continue; }
                var renderer=Sprite(layer.id,layer.resource,transform,ToWorld(layer.footPx));
                renderer.sortingOrder=layer.sorting=="y" ? YSortRenderer.CalculateSortingOrder(renderer.transform.position.y,1000,100) : layer.order;
                if(layer.sorting=="y") renderer.gameObject.AddComponent<YSortRenderer>();
                if(layer.sorting=="y" || (layer.sorting=="fixed" && layer.order>0))
                {
                    // Coverage follows actual draw order and the imported silhouette.
                    var occlusion=renderer.gameObject.AddComponent<EntranceLayerOccluder>();
                    occlusion.Configure(renderer.transform.localPosition.y,layer.sorting=="fixed");
                    occlusion.BindPlayer(_player);
                }
            }
            var boundary=new GameObject("Home shoreline boundary"); boundary.transform.SetParent(transform,false);
            var edge=boundary.AddComponent<EdgeCollider2D>();
            var walk=_layout.walkablePolygonPx.points;
            var perimeter=new Vector2[walk.Length+1];
            for(int i=0;i<walk.Length;i++) perimeter[i]=Local(walk[i]);
            perimeter[walk.Length]=perimeter[0]; edge.points=perimeter; edge.edgeRadius=.08f; edge.sharedMaterial=_stone;
            foreach(var obstacle in _layout.obstacles)
            {
                var item=new GameObject("Foot collider · "+obstacle.id); item.transform.SetParent(transform,false);
                var collider=item.AddComponent<PolygonCollider2D>(); var points=new Vector2[obstacle.points.Length];
                for(int i=0;i<points.Length;i++) points[i]=Local(obstacle.points[i]);
                collider.points=points; collider.sharedMaterial=_stone;
            }
            foreach(var station in _layout.stations)
            {
                var anchor=new GameObject("Station · "+station.id).transform;
                anchor.SetParent(transform,false); anchor.position=ToWorld(station.pointPx);
                _stations.Add(new HomeStation(station.id,station.name,anchor)); _hints[station.id]=station.hint;
                if(station.id=="arrival") ArrivalPoint=anchor.position;
            }
            foreach(var npc in _layout.npcs)
            {
                var renderer=Sprite("NPC · "+npc.id,npc.resource,transform,ToWorld(npc.footPx));
                renderer.transform.localScale=Vector3.one*npc.scale; renderer.gameObject.AddComponent<YSortRenderer>();
                if(npc.id=="doctor") Doctor=renderer.transform;
                if(npc.id.Contains("ferryman"))
                {
                    Ferryman=renderer.transform; _ferrymanRest=Ferryman.position;
                    var body=Resources.Load<UnityEngine.Sprite>("Home/npcs/ferryman-body");
                    if(body!=null) renderer.sprite=body;
                    renderer.sortingOrder=0;
                    var grip=new GameObject("Oar grip").transform; grip.SetParent(Ferryman,false);
                    grip.localPosition=new Vector3((56-80)/48f,(192-62-20)/48f,0); OarPivot=grip;
                    var oar=Sprite("Ferryman oar","Home/npcs/ferryman-oar",grip,Ferryman.position);
                    _oarRest=oar.transform.localPosition; oar.sortingOrder=-1;
                    var group=Ferryman.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>();
                    // Re-add the sorter so it caches the group for the complete puppet.
                    Destroy(renderer.GetComponent<YSortRenderer>()); Ferryman.gameObject.AddComponent<HomeActorSort>();
                }
            }
            Boat=new GameObject("Departure boat").transform; Boat.SetParent(transform,false); Boat.position=ToWorld(_layout.boat.footPx); _boatRest=Boat.position;
            foreach(var resource in _layout.boat.layers)
            {
                var renderer=Sprite("Boat "+resource,resource,Boat,Boat.position);
                renderer.sortingOrder=resource.Contains("front")?3202:3190;
            }
            // Small persistent records use the project's existing paper/interaction sprite, not new awards.
            var lamp=FindStation("lamp"); var study=FindStation("study");
            _lampRepair=Milestone("Repaired lamp bracket",lamp+new Vector3(.1f,.3f,0),new Color(1,.8f,.3f));
            _bossRelic=Milestone("Bishop relic",study+new Vector3(.45f,.55f,0),new Color(.7f,.42f,.27f));
            for(var i=0;i<4;i++) _evidence.Add(Milestone("Filed evidence "+(i+1),study+new Vector3(-.4f+i*.16f,.55f,0),new Color(.8f,.78f,.63f)));
            SetProgress(false,0,false);
        }
        public Vector3 FindStation(string id) { foreach(var s in _stations) if(s.Id==id) return s.Position; return ArrivalPoint; }
        private GameObject Milestone(string name,Vector3 point,Color color)
        { var r=Sprite(name,"Courtyard/interact",transform,point); r.sortingOrder=2600;r.color=color;r.transform.localScale=Vector3.one*.16f; return r.gameObject; }
        private SpriteRenderer Sprite(string name,string resource,Transform parent,Vector3 position)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.position=position;
            var r=go.AddComponent<SpriteRenderer>(); r.sprite=Resources.Load<UnityEngine.Sprite>(resource);
            if(r.sprite==null) Debug.LogError("Home sprite missing: "+resource,this);
            return r;
        }
        private void BuildWall(Layer layer)
        {
            var source=Resources.Load<UnityEngine.Sprite>(layer.resource);
            if(source==null || layer.depthLinePx==null || layer.depthLinePx.Length<2)
                throw new InvalidOperationException("Home wall sprite or depth line missing: "+layer.id);
            var root=new GameObject(layer.id).transform; root.SetParent(transform,false);
            var rect=source.rect;
            // Shared texture, disjoint rectangles: no pixel changes or texture copies.
            // Narrow strips follow the diagonal masonry's contact with the floor.
            for(var x=0;x<(int)rect.width;x+=16)
            {
                var width=Mathf.Min(16,(int)rect.width-x);
                var centerPx=new Vector2(layer.rectPx[0]+x+width*.5f,layer.rectPx[1]+rect.height*.5f);
                var foot=ToWorld(new Vector2(centerPx.x,WallDepthY(layer.depthLinePx,centerPx.x)));
                var sprite=UnityEngine.Sprite.Create(source.texture,new Rect(rect.x+x,rect.y,width,rect.height),
                    new Vector2(.5f,.5f),source.pixelsPerUnit,0,SpriteMeshType.FullRect);
                sprite.name=layer.id+"_depth_"+x; sprite.hideFlags=HideFlags.DontSave;
                _wallSprites.Add(sprite);
                var obj=new GameObject("strip_"+x); obj.transform.SetParent(root,false);
                obj.transform.position=ToWorld(centerPx);
                var renderer=obj.AddComponent<SpriteRenderer>(); renderer.sprite=sprite;
                obj.AddComponent<YSortRenderer>().SetFootOffsetY(foot.y-obj.transform.position.y);
                var occlusion=obj.AddComponent<EntranceLayerOccluder>();
                occlusion.Configure(foot.y-transform.position.y,false); occlusion.BindPlayer(_player);
            }
        }
        private static float WallDepthY(Vector2[] line,float x)
        {
            var index=0;
            while(index<line.Length-2 && x>line[index+1].x) index++;
            var a=line[index]; var b=line[index+1];
            if(b.x<=a.x) throw new InvalidOperationException("Home wall depth line must increase in X.");
            return Mathf.LerpUnclamped(a.y,b.y,(x-a.x)/(b.x-a.x));
        }
        private HomeStation? Nearest()
        {
            if(!isActiveAndEnabled || !InteractionsEnabled || _player==null) return null;
            HomeStation? result=null; var closest=1.35f;
            foreach(var station in _stations)
            {
                var d=Vector2.Distance(_player.position,station.Position);
                if(d<closest){closest=d;result=station;}
            }
            return result;
        }
        public bool TryInteract() { var nearest=Nearest(); if(!nearest.HasValue)return false; Interacted?.Invoke(nearest.Value.Id);return true; }
        public void SetProgress(bool lampUpgraded,int evidenceCount,bool bossDefeated)
        {
            if(_lampRepair!=null)_lampRepair.SetActive(lampUpgraded);
            if(_bossRelic!=null)_bossRelic.SetActive(bossDefeated);
            for(int i=0;i<_evidence.Count;i++)_evidence[i].SetActive(i<Mathf.Max(0,evidenceCount-2));
        }
        public void PoseFerry(float stroke)
        { if(OarPivot!=null)OarPivot.localRotation=Quaternion.Euler(0,0,stroke);var rope=transform.Find("mooring_rope");if(rope!=null)rope.gameObject.SetActive(false); }
        public void ResetFerry()
        { if(Boat!=null)Boat.position=_boatRest;if(Ferryman!=null)Ferryman.position=_ferrymanRest;PoseFerry(0);var rope=transform.Find("mooring_rope");if(rope!=null)rope.gameObject.SetActive(true);InteractionsEnabled=true; }
        private void OnDestroy()
        {
            foreach(var sprite in _wallSprites) if(sprite!=null) Destroy(sprite);
            if(_stone!=null)Destroy(_stone);
        }
    }
    public sealed class HomeActorSort:MonoBehaviour
    {
        private UnityEngine.Rendering.SortingGroup _group;
        private void Awake(){_group=GetComponent<UnityEngine.Rendering.SortingGroup>();}
        private void LateUpdate(){if(_group!=null)_group.sortingOrder=YSortRenderer.CalculateSortingOrder(transform.position.y,1000,100);}
    }
}
