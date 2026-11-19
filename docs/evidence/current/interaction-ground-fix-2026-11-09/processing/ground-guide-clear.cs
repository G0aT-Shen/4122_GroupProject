using System.Collections;
using System.IO;
using System.Linq;
using Whisper.Levels;
using Whisper.Presentation;
IEnumerator GroundGuideClear()
{
    var c=UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>();
    var output="E:/4122Game/4122_GroupProject/docs/evidence/current/interaction-ground-fix-2026-11-09";
    void Position(Vector3 p){c.PlayerObject.transform.position=p;var body=c.PlayerObject.GetComponent<Rigidbody2D>();body.position=p;body.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();}
    void Capture(string name){var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(output+"/"+name+".png",image.EncodeToPNG());UnityEngine.Object.Destroy(image);}
    c.StartSeededRun(20261005,true);yield return null;yield return null;
    var courtyard=c.CurrentRoomObject.GetComponent<CourtyardPresentation>();
    var exit=courtyard.InteractionPoints.First(x=>x.Id=="exit").Position;
    Position((Vector3)exit+new Vector3(-1.1f,-.55f,0));
    yield return null;yield return null;yield return new WaitForEndOfFrame();Capture("exit-locked-ground-clear");
    c._cleared.Add(c.CurrentNodeId);
    yield return null;yield return null;yield return new WaitForEndOfFrame();Capture("exit-open-ground-clear");
    var shop=c.Graph.Nodes.First(x=>x.Kind.ToString()=="Shop");c.EnterRoom(shop.Id);yield return null;yield return null;
    var trigger=c.CurrentRoomObject.GetComponentsInChildren<BoxCollider2D>().First(x=>x.name=="Room navigation exit");
    c._cleared.Add(c.CurrentNodeId);Position(trigger.transform.position+new Vector3(-1.1f,-.55f,0));
    yield return null;yield return null;yield return new WaitForEndOfFrame();Capture("shop-exit-ground-clear");
    c.Narrative.ReturnHome();yield return null;Position(c.Narrative.Home.FindStation("clinic"));
}
UnityEngine.Object.FindAnyObjectByType<CombatEffects>().StartCoroutine(GroundGuideClear());
return "Capturing unobstructed floor cues with the player beside the exit.";
