using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Whisper.Enemy;
using Whisper.Levels;
using Whisper.Narrative;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    public sealed class BossCathedralRebuildPlayModeTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity";
        private static readonly MethodInfo Enter = typeof(DrownedPortCampaign).GetMethod("EnterRoom", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo Frame = typeof(DrownedPortCampaign).GetMethod("FrameArtwork", BindingFlags.Instance | BindingFlags.NonPublic);
        private DrownedPortCampaign _campaign;
        private bool _enabled, _menu;
        private string _profile;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            _enabled=NarrativeRuntimeOptions.Enabled; _menu=NarrativeRuntimeOptions.ShowStartMenu;
            _profile=NarrativeRuntimeOptions.ProfilePathOverride;
            NarrativeRuntimeOptions.Enabled=false; NarrativeRuntimeOptions.ShowStartMenu=false;
            NarrativeRuntimeOptions.ProfilePathOverride=Path.Combine(Application.temporaryCachePath,"boss-art-review.json");
            Time.timeScale=1;
            yield return SceneManager.LoadSceneAsync(ScenePath);
            yield return null;
            _campaign=Object.FindAnyObjectByType<DrownedPortCampaign>();
            _campaign.StartSeededRun(5);
            Enter.Invoke(_campaign,new object[]{RoomGraph.BossId});
            yield return null;
            foreach (var enemy in _campaign.CurrentRoomObject.GetComponentsInChildren<EnemyChaser>()) enemy.enabled=false;
            foreach (var boss in _campaign.CurrentRoomObject.GetComponentsInChildren<DrownedPortBoss>()) boss.enabled=false;
        }

        [UnityTearDown]
        public IEnumerator Teardown()
        {
            var scene=SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Cathedral review cleanup"));
            yield return SceneManager.UnloadSceneAsync(scene);
            NarrativeRuntimeOptions.Enabled=_enabled; NarrativeRuntimeOptions.ShowStartMenu=_menu;
            NarrativeRuntimeOptions.ProfilePathOverride=_profile;
            Time.timeScale=1;
        }

        private static Vector2 World(float x,float y) => new((x-416)/16f,(272-y)/16f);

        [UnityTest]
        public IEnumerator RegisteredCoverAndWallHardwareRemainReachableAndRenderAtTwoAspects()
        {
            Assert.That(_campaign.CurrentArtworkId,Is.EqualTo(ChapelPipeNetwork.RoomId));
            var room=_campaign.CurrentRoomObject;
            var navigation=room.GetComponent<RoomNavigation2D>();
            var path=new List<Vector2>();
            var hardware=room.GetComponent<ChapelPipeNetwork>();
            Assert.That(hardware.Lamp.GetComponent<SpriteRenderer>().sortingOrder,
                Is.GreaterThan(hardware.Mechanism.CopperPlate.GetComponent<SpriteRenderer>().sortingOrder),
                "The raised shutter must stay behind the existing wall lamp.");
            foreach (var anchor in hardware.ReservedAnchors)
            {
                Assert.That(navigation.IsWalkable(anchor,.38f),Is.True);
                Assert.That(navigation.TryFindPath(World(659,334),anchor,.38f,path),Is.True);
            }
            foreach(var item in new[]{("north_column",378,188),("west_column",189,254),
                ("south_west_column",263,312),("south_column",407,366),("east_column",615,284)})
            {
                var column=room.transform.Find(item.Item1);
                var center=World(item.Item2,item.Item3);
                Assert.That(column,Is.Not.Null,item.Item1);
                Assert.That(column.GetComponent<EntranceLayerOccluder>(),Is.Not.Null,item.Item1);
                Assert.That(column.GetComponent<SpriteRenderer>().bounds.Contains(center),Is.True,item.Item1+" art/footprint alignment");
                Assert.That(navigation.IsWalkable(center,.38f),Is.False,item.Item1);
                Assert.That(Physics2D.OverlapPointAll(center).Any(c=>c.name==item.Item1&&!c.isTrigger),Is.True,item.Item1);
            }
            var output=Path.GetFullPath("Logs/OpaqueSpatialOcclusion");
            Directory.CreateDirectory(output);
            _campaign.PlayerObject.transform.position=World(378,165);
            _campaign.PlayerObject.GetComponent<Rigidbody2D>().position=World(378,165);
            Physics2D.SyncTransforms();
            yield return null; yield return null;
            var covered=room.transform.Find("north_column").GetComponent<EntranceLayerOccluder>();
            Assert.That(navigation.IsWalkable(_campaign.PlayerObject.transform.position,.38f),Is.True);
            Assert.That(covered.CoversPlayer(),Is.True,"The actual hero silhouette must be covered behind the new column.");
            Assert.That(covered.GetComponent<ForegroundOccluder2D>().IsOccluded,Is.True);
            Assert.That(covered.GetComponent<SpriteRenderer>().color.a,Is.EqualTo(1),"The column must occlude the hero opaquely.");
            Assert.That(_campaign.PlayerObject.GetComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder,
                Is.LessThan(covered.GetComponent<SpriteRenderer>().sortingOrder));
            Capture(output+"/column-occlusion.png",1280,720);
            _campaign.PlayerObject.transform.position=World(378,210);
            _campaign.PlayerObject.GetComponent<Rigidbody2D>().position=World(378,210);
            Physics2D.SyncTransforms();
            yield return null; yield return null;
            Assert.That(navigation.IsWalkable(_campaign.PlayerObject.transform.position,.38f),Is.True);
            Assert.That(covered.CoversPlayer(),Is.True,"The same column and hero still overlap in front.");
            Assert.That(covered.GetComponent<ForegroundOccluder2D>().IsOccluded,Is.False);
            Assert.That(_campaign.PlayerObject.GetComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder,
                Is.GreaterThan(covered.GetComponent<SpriteRenderer>().sortingOrder));
            Assert.That(covered.GetComponent<SpriteRenderer>().color.a,Is.EqualTo(1));
            Capture(output+"/column-player-in-front.png",1280,720);
            _campaign.PlayerObject.transform.position=World(600,320);
            _campaign.PlayerObject.GetComponent<Rigidbody2D>().position=World(600,320);
            yield return null; yield return null;
            Capture(output+"/cathedral-1280x720.png",1280,720);
            Capture(output+"/cathedral-1024x768.png",1024,768);
            _campaign.PlayerObject.transform.position=World(584,218);
            _campaign.PlayerObject.GetComponent<Rigidbody2D>().position=World(584,218);
            yield return null; yield return null;
            CaptureDetail(output+"/hardware-open.png",hardware);
            var door=hardware.Mechanism.HumanDoor.position;
            hardware.Mechanism.CloseListeningWindow();
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.That(hardware.Mechanism.SealClosed,Is.True);
            Assert.That(hardware.Mechanism.HumanDoor.position,Is.EqualTo(door));
            CaptureDetail(output+"/hardware-closed.png",hardware);
            LogAssert.NoUnexpectedReceived();
        }

        private void CaptureDetail(string file,ChapelPipeNetwork hardware)
        {
            var camera=_campaign.RoomCamera;
            var point=Vector3.Lerp(hardware.Bell.position,hardware.Mechanism.HumanDoor.position,.5f);
            point=Vector3.Lerp(point,hardware.Mechanism.transform.position,.45f);
            var previous=camera.transform.position; var size=camera.orthographicSize;
            camera.transform.position=new Vector3(point.x,point.y+2,previous.z);
            camera.orthographicSize=5.5f;
            Render(file,1280,720);
            camera.transform.position=previous; camera.orthographicSize=size;
        }

        private void Capture(string file,int width,int height)
        {
            var camera=_campaign.RoomCamera; var aspect=camera.aspect;
            camera.aspect=(float)width/height;
            Frame.Invoke(_campaign,new object[]{true});
            Render(file,width,height);
            camera.aspect=aspect;
        }

        private void Render(string file,int width,int height)
        {
            var camera=_campaign.RoomCamera;
            var target=camera.targetTexture; var active=RenderTexture.active;
            var texture=new RenderTexture(width,height,24);
            var pixels=new Texture2D(width,height,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=texture; camera.Render(); RenderTexture.active=texture;
                pixels.ReadPixels(new Rect(0,0,width,height),0,0); pixels.Apply();
                File.WriteAllBytes(file,pixels.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture=target; RenderTexture.active=active;
                Object.DestroyImmediate(pixels); Object.DestroyImmediate(texture);
            }
        }
    }
}
