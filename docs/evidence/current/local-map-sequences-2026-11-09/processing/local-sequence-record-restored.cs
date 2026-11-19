using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using TMPro;
using Whisper.Levels;
using Whisper.Player;
using Whisper.Presentation;
IEnumerator RecordRestoredSequences()
{
    var c=UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>(); var b=c.Narrative;
    var output="E:/4122Game/4122_GroupProject/docs/evidence/current/local-map-sequences-2026-11-09/ferry-restored";
    Directory.CreateDirectory(output+"/frames");
    if(File.Exists(output+"/complete.txt"))throw new System.Exception("Choose a new evidence folder before rerecording a completed review.");
    var rows=new List<string>{"frame,realtime,phase,departure,inHome,movie,movieBusy,conversation,voicePlaying,voiceClip,voiceTime,controls,cameraSize,playerX,playerY,musicCue,musicPlaying,musicClip,musicTime,musicVolume,musicRms,listenerRms"};
    int index=0;bool done=false;string phase="home";float began=Time.realtimeSinceStartup;
    IEnumerator Capture()
    {
        float next=0;
        while(!done)
        {
            yield return new WaitForEndOfFrame();
            if(Time.realtimeSinceStartup<next)continue;
            next=Time.realtimeSinceStartup+1f/15;
            var t=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(output+"/frames/frame_"+index.ToString("D4")+".jpg",t.EncodeToJPG(88));
            UnityEngine.Object.Destroy(t);
            var v=c.Soundscape.VoiceSource;var p=c.PlayerObject.transform.position;var m=c.Music.ActiveSource;var samples=new float[256];if(m!=null)m.GetOutputData(samples,0);var musicRms=Mathf.Sqrt(samples.Sum(x=>x*x)/samples.Length);AudioListener.GetOutputData(samples,0);var listenerRms=Mathf.Sqrt(samples.Sum(x=>x*x)/samples.Length);
            rows.Add(string.Format(CultureInfo.InvariantCulture,"{0},{1:F4},{2},{3},{4},{5},{6},{7},{8},{9},{10:F3},{11},{12:F4},{13:F4},{14:F4},{15},{16},{17},{18:F4},{19:F5},{20:F6},{21:F6}",
                index++,Time.realtimeSinceStartup-began,phase,b.Departure.Phase,b.InHome,b.Movies.CurrentMovie,b.Movies.Busy,b.Facilities.ConversationOpen,v.isPlaying,v.clip?.name,v.clip!=null?v.time:0,c.PlayerObject.GetComponent<PlayerController>().ControlsEnabled,c.RoomCamera.orthographicSize,p.x,p.y,c.Music.CurrentCue,m!=null&&m.isPlaying,m?.clip?.name,m!=null?m.time:0,m!=null?m.volume:0,musicRms,listenerRms));
        }
    }
    IEnumerator Wait(System.Func<bool> predicate,float timeout)
    {var end=Time.realtimeSinceStartup+timeout;while(!predicate()&&Time.realtimeSinceStartup<end)yield return null;if(!predicate())throw new System.Exception("Timed out: "+phase);}
    try
    {
        if(c.StartMenu?.IsOpen==true){yield return new WaitForSecondsRealtime(.3f);c.StartMenu.StartButton.onClick.Invoke();yield return null;}
        b.ReturnHome();yield return null;yield return null;
        c.PlayerObject.GetComponent<CombatEffects>().StartCoroutine(Capture());
        var body=c.PlayerObject.GetComponent<Rigidbody2D>();
        c.PlayerObject.transform.position=b.Home.FindStation("pier");body.position=c.PlayerObject.transform.position;body.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();
        yield return new WaitForSecondsRealtime(.5f);
        phase="boarding_no_voice";b.Home.TryInteract();
        yield return Wait(()=>b.Departure.AwaitingDeparture&&b.Facilities.ConversationOpen,20);
        phase="dialogue_voice";yield return new WaitForSecondsRealtime(Mathf.Max(3.4f,(c.Soundscape.VoiceSource.clip?.length??0)+.25f));
        b.Facilities.ConversationView.ContinueButton.onClick.Invoke();
        yield return new WaitForSecondsRealtime(.3f);
        phase="sailing_with_music";
        b.Facilities.View.Buttons.First(x=>x.GetComponentInChildren<TextMeshProUGUI>().text=="请鸦启程").onClick.Invoke();
        yield return Wait(()=>!b.InHome&&!b.Departure.Busy,24);
        phase="courtyard";yield return new WaitForSecondsRealtime(.65f);
        c.PlayerHealth.ApplyDamage(int.MaxValue);phase="death_in_map";yield return new WaitForSecondsRealtime(.8f);
        phase="homecoming_in_map";b.RequestReturnHome();yield return Wait(()=>!b.MovieSequenceActive,6);
        phase="home_control";yield return new WaitForSecondsRealtime(.7f);
        done=true;yield return null;
        File.WriteAllLines(output+"/capture.csv",rows);
        File.WriteAllText(output+"/complete.txt",index+" actual GameView frames. Silent source capture; NPC voice playback timings are logged. Restored authored C03/C04/C05/C06, voice only in dialogue, exploration music state and output meters logged; actual map homecoming retained.");
    }
    finally {done=true;Time.captureFramerate=0;Time.timeScale=1;File.WriteAllLines(output+"/capture-partial.csv",rows);}
}
UnityEngine.Object.FindAnyObjectByType<CombatEffects>().StartCoroutine(RecordRestoredSequences());
return "Recording restored ferry movies and the approved map homecoming.";
