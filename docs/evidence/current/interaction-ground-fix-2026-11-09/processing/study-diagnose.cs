using System.Collections;
using System.IO;
using System.Linq;
using Whisper.Levels;
using Whisper.Presentation;
IEnumerator InspectStudy()
{
    var c=UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>();var b=c.Narrative;
    var output="E:/4122Game/4122_GroupProject/docs/evidence/current/interaction-ground-fix-2026-11-09";Directory.CreateDirectory(output);
    if(c.StartMenu?.IsOpen==true){yield return new WaitForSecondsRealtime(.2f);c.StartMenu.StartButton.onClick.Invoke();yield return null;}
    b.ReturnHome();yield return null;yield return null;
    var p=c.PlayerObject;var body=p.GetComponent<Rigidbody2D>();
    p.transform.position=b.Home.FindStation("study");body.position=p.transform.position;body.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();
    var nearest=b.Home.NearestStationId;var before=b.Progress.HasArchive("home_clocktower_sketch");var interacted=b.Home.TryInteract();
    var rows=new System.Collections.Generic.List<object>();
    var end=Time.realtimeSinceStartup+10;bool grabbed=false;
    while(Time.realtimeSinceStartup<end)
    {
        yield return new WaitForEndOfFrame();
        var v=b.Movies.GetComponent<UnityEngine.Video.VideoPlayer>();
        rows.Add(new{movie=b.Movies.CurrentMovie,busy=b.Movies.Busy,sequence=b.MovieSequenceActive,frame=v.frame,playing=v.isPlaying,archives=b.Presenter.Archives?.IsOpen==true});
        if(!grabbed&&v.frame>15&&b.Movies.Busy){var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(output+"/study-before.png",image.EncodeToPNG());UnityEngine.Object.Destroy(image);grabbed=true;}
        if(!b.MovieSequenceActive)break;
    }
    File.WriteAllText(output+"/study-diagnosis.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{nearest,before,interacted,available=MovementMoviePlayer.Available("c02_investigate"),succeeded=b.Movies.LastPlaybackSucceeded,skipped=b.Movies.LastPlaybackSkipped,timedOut=b.Movies.LastPlaybackTimedOut,rows},Newtonsoft.Json.Formatting.Indented));
}
UnityEngine.Object.FindAnyObjectByType<Whisper.Presentation.CombatEffects>().StartCoroutine(InspectStudy());
return "Checking the actual desk trigger and decoded C02 frames.";
