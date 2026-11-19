using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using TMPro;
using Whisper.Levels;
using Whisper.Narrative;
using Whisper.Player;
using Whisper.Presentation;
IEnumerator RecordDoctor()
{
    var c=UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>();var b=c.Narrative;var f=b.Facilities;
    var output="E:/4122Game/4122_GroupProject/docs/evidence/current/local-map-sequences-2026-11-09/doctor";
    if(File.Exists(output+"/complete.txt"))throw new System.Exception("Completed evidence must be preserved.");
    Directory.CreateDirectory(output+"/frames");
    int index=0;bool done=false;float began=Time.realtimeSinceStartup;string phase="doctor_greeting";
    var rows=new List<string>{"frame,realtime,phase,playing,clinic,conversation,menu,controls,voice,timeScale,sprite,doctorX,doctorY,doctorScale,cameraSize,residue,level,equipped,playerX,playerY"};
    IEnumerator Capture(){float next=0;while(!done){yield return new WaitForEndOfFrame();if(Time.realtimeSinceStartup<next)continue;next=Time.realtimeSinceStartup+1f/15;
        var t=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(output+"/frames/frame_"+index.ToString("D4")+".jpg",t.EncodeToJPG(91));UnityEngine.Object.Destroy(t);
        var d=b.Home.Doctor;var p=c.PlayerObject.transform.position;
        rows.Add(string.Format(CultureInfo.InvariantCulture,"{0},{1:F4},{2},{3},{4},{5},{6},{7},{8},{9:F1},{10},{11:F4},{12:F4},{13:F4},{14:F4},{15},{16},{17},{18:F4},{19:F4}",index++,Time.realtimeSinceStartup-began,phase,f.DoctorAnimationPlaying,f.ClinicView?.IsOpen==true,f.ConversationOpen,f.MenuOpen,c.PlayerObject.GetComponent<PlayerController>().ControlsEnabled,c.Soundscape.VoiceSource.isPlaying,Time.timeScale,d.GetComponent<SpriteRenderer>().sprite.name,d.position.x,d.position.y,d.localScale.x,c.RoomCamera.orthographicSize,b.Progress.State.DeepResidue,b.Progress.State.ProstheticArmLevel,b.Progress.State.EquippedArm,p.x,p.y));
    }}
    UnityEngine.UI.Button Button(string label)=>f.ClinicView.Buttons.First(x=>x.interactable&&x.GetComponentInChildren<TMP_Text>(true).text==label);
    IEnumerator Ready(){yield return null;yield return new WaitForSecondsRealtime(.25f);}
    IEnumerator Finish(){var end=Time.realtimeSinceStartup+7;while(f.DoctorAnimationPlaying&&Time.realtimeSinceStartup<end)yield return null;if(f.DoctorAnimationPlaying)throw new System.Exception("Doctor did not finish.");}
    try{
        if(c.StartMenu?.IsOpen==true){yield return Ready();c.StartMenu.StartButton.onClick.Invoke();yield return Ready();}
        b.ReturnHome();yield return Ready();
        b.Progress.BeginRun("doctor-review");b.Progress.RecordFirstCombatClear("doctor-review");b.Progress.RecordDeepResidue(3,"review-elite","doctor-review");b.Progress.EndRun(NarrativeRunEndReason.Interrupted,"doctor-review");
        var body=c.PlayerObject.GetComponent<Rigidbody2D>();c.PlayerObject.transform.position=b.Home.FindStation("clinic");body.position=c.PlayerObject.transform.position;body.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();
        b.Home.TryInteract();began=Time.realtimeSinceStartup;c.PlayerObject.GetComponent<CombatEffects>().StartCoroutine(Capture());
        yield return new WaitForSecondsRealtime(1.0f);f.ConversationView.ContinueButton.onClick.Invoke();yield return Ready();
        phase="clinic_unlock";Button("解锁模板 · 1 残页").onClick.Invoke();yield return new WaitForSecondsRealtime(.7f);
        phase="craft_animation";var make=Button("制作 Lv1 · 2 残渣");make.onClick.Invoke();make.onClick.Invoke();yield return Finish();
        phase="clinic_restored";yield return new WaitForSecondsRealtime(.85f);
        phase="equip_animation";Button("装配").onClick.Invoke();yield return new WaitForSecondsRealtime(1.15f);
        f.SkipDoctorAnimation();phase="skip_restored";yield return new WaitForSecondsRealtime(.75f);
        f.Close();phase="controls_restored";yield return new WaitForSecondsRealtime(.6f);
        done=true;yield return null;
        File.WriteAllText(output+"/runtime-final.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{home=b.InHome,playing=f.DoctorAnimationPlaying,menu=f.MenuOpen,clinic=f.ClinicView.IsOpen,controls=c.PlayerObject.GetComponent<PlayerController>().ControlsEnabled,scale=Time.timeScale,doctor=b.Home.Doctor.GetComponent<SpriteRenderer>().sprite.name,level=b.Progress.State.ProstheticArmLevel,residue=b.Progress.State.DeepResidue,equipped=b.Progress.State.EquippedArm},Newtonsoft.Json.Formatting.Indented));
        File.WriteAllText(output+"/complete.txt",index+" actual GameView frames; original C12 doctor only; isolated progress; source capture contains no audio.");
    }finally{done=true;File.WriteAllLines(output+"/capture.csv",rows);Time.captureFramerate=0;}
}
UnityEngine.Object.FindAnyObjectByType<CombatEffects>().StartCoroutine(RecordDoctor());
return "Recording real doctor interaction, craft, complete, equip, skip and close.";
