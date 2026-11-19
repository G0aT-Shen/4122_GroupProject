using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Whisper.Levels;
using Whisper.Player;
using Whisper.Presentation;
IEnumerator GroundGuideProof()
{
    var c=UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>();var b=c.Narrative;
    var output="E:/4122Game/4122_GroupProject/docs/evidence/current/interaction-ground-fix-2026-11-09";
    Directory.CreateDirectory(output+"/study-frames");
    var audit=new List<object>();
    void Position(Vector3 p){c.PlayerObject.transform.position=p;var body=c.PlayerObject.GetComponent<Rigidbody2D>();body.position=p;body.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();}
    void Capture(string name){var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(output+"/"+name+".png",image.EncodeToPNG());UnityEngine.Object.Destroy(image);}
    if(c.StartMenu?.IsOpen==true){yield return new WaitForSecondsRealtime(.2f);c.StartMenu.StartButton.onClick.Invoke();yield return null;}
    b.ReturnHome();yield return null;yield return null;
    Position(b.Home.FindStation("clinic"));yield return null;yield return null;yield return new WaitForEndOfFrame();Capture("clinic-after");
    audit.Add(new{phase="clinic",nearest=b.Home.NearestStationId,point=new[]{c.PlayerObject.transform.position.x,c.PlayerObject.transform.position.y},inSolid=Physics2D.OverlapCircleAll(c.PlayerObject.transform.position,.48f).Any(x=>!x.isTrigger&&x.gameObject!=c.PlayerObject)});
    b.Home.TryInteract();audit.Add(new{phase="clinic_trigger",conversation=b.Facilities.ConversationOpen});b.Facilities.Close();yield return null;
    Position(b.Home.FindStation("study"));yield return null;yield return null;
    var hadSketch=b.Progress.HasArchive("home_clocktower_sketch");var near=b.Home.NearestStationId;
    b.Home.TryInteract();
    float next=0;int index=0;var rows=new List<object>();var end=Time.realtimeSinceStartup+12;
    while(Time.realtimeSinceStartup<end)
    {
        yield return new WaitForEndOfFrame();
        var video=b.Movies.GetComponent<UnityEngine.Video.VideoPlayer>();
        rows.Add(new{sequence=b.MovieSequenceActive,movie=b.Movies.CurrentMovie,frame=video.frame,archives=b.Presenter.Archives?.IsOpen==true});
        if(Time.realtimeSinceStartup>=next){next=Time.realtimeSinceStartup+1f/15;var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(output+"/study-frames/frame_"+(index++).ToString("D4")+".jpg",image.EncodeToJPG(90));UnityEngine.Object.Destroy(image);}
        if(!b.MovieSequenceActive)break;
    }
    Capture("study-archive-after");audit.Add(new{phase="study_revisit",hadSketch,nearest=near,success=b.Movies.LastPlaybackSucceeded,skipped=b.Movies.LastPlaybackSkipped,archives=b.Presenter.Archives?.IsOpen==true,frames=index,rows});
    b.Presenter.ClosePanel();yield return null;
    Position(b.Home.FindStation("bookshelf"));yield return null;b.Home.TryInteract();yield return null;
    audit.Add(new{phase="bookshelf",nearest=b.Home.NearestStationId,movie=b.MovieSequenceActive,archives=b.Presenter.Archives?.IsOpen==true});b.Presenter.ClosePanel();yield return null;
    c.StartSeededRun(20261005,true);yield return null;yield return null;
    var courtyard=c.CurrentRoomObject.GetComponent<CourtyardPresentation>();var exit=courtyard.InteractionPoints.First(x=>x.Id=="exit").Position;
    Position((Vector3)exit+Vector3.down*.75f);yield return null;yield return null;yield return new WaitForEndOfFrame();Capture("exit-locked-ground");
    var markers=c.GetComponentInChildren<CampaignInteractionMarkers>();
    var expected=(Vector2)c.RoomCamera.WorldToScreenPoint(exit);
    object MarkerAudit(string phase){var nearest=markers.GetComponentsInChildren<UnityEngine.UI.Image>().Where(x=>x.name=="Interaction arrow").Select(x=>new{sprite=x.sprite.name,point=RectTransformUtility.WorldToScreenPoint(c.RoomCamera,x.rectTransform.position)}).OrderBy(x=>Vector2.Distance(x.point,expected)).First();return new{phase,exit=new[]{exit.x,exit.y},expected=new[]{expected.x,expected.y},actual=new[]{nearest.point.x,nearest.point.y},error=Vector2.Distance(nearest.point,expected),sprite=nearest.sprite,visible=markers.VisibleCount};}
    audit.Add(MarkerAudit("exit_locked"));
    c._cleared.Add(c.CurrentNodeId);yield return null;yield return null;yield return new WaitForEndOfFrame();Capture("exit-open-ground");audit.Add(MarkerAudit("exit_open"));
    // Verify a normal room's exit uses the same floor anchor.
    var shop=c.Graph.Nodes.First(x=>x.Kind.ToString()=="Shop");c.EnterRoom(shop.Id);yield return null;yield return null;
    var trigger=c.CurrentRoomObject.GetComponentsInChildren<BoxCollider2D>().First(x=>x.name=="Room navigation exit");exit=trigger.transform.position;expected=c.RoomCamera.WorldToScreenPoint(exit);
    c._cleared.Add(c.CurrentNodeId);Position((Vector3)exit+Vector3.down*.8f);yield return null;yield return null;yield return new WaitForEndOfFrame();Capture("shop-exit-ground");audit.Add(MarkerAudit("shop_exit"));
    b.ReturnHome();yield return null;Position(b.Home.FindStation("clinic"));yield return null;
    File.WriteAllText(output+"/runtime-audit.json",Newtonsoft.Json.JsonConvert.SerializeObject(audit,Newtonsoft.Json.Formatting.Indented));
}
UnityEngine.Object.FindAnyObjectByType<CombatEffects>().StartCoroutine(GroundGuideProof());
return "Recording doctor anchor, repeated desk playback, and floor cues in courtyard and shop.";
