using UnityEngine.SceneManagement;
using Whisper.Narrative;
using Whisper.Presentation;
var prior=Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText("E:/4122Game/4122_GroupProject/Temp/CSharpConsole/AgentScratch/archive-copy-prior-options.json"));
NarrativeRuntimeOptions.Enabled=(bool)prior["enabled"];
NarrativeRuntimeOptions.ShowStartMenu=(bool)prior["startMenu"];
NarrativeRuntimeOptions.ProfilePathOverride=(string)prior["profile"];
PresentationSettings.SetLanguage((GameLanguage)(int)prior["language"]);
if(!(bool)prior["hadLanguage"])PlayerPrefs.DeleteKey(PresentationSettings.Prefix+"Language");
PlayerPrefs.Save();Time.timeScale=1;Time.captureFramerate=0;
var scene=SceneManager.GetActiveScene();
var state=new{author="Shen Hanyang",playing=Application.isPlaying,scene=scene.path,sceneDirty=scene.isDirty,
    profileOverrideRestored=NarrativeRuntimeOptions.ProfilePathOverride==(string)prior["profile"],languageRestored=(int)PresentationSettings.Language==(int)prior["language"],
    timeScale=Time.timeScale,captureFramerate=Time.captureFramerate,compiling=UnityEditor.EditorApplication.isCompiling,updating=UnityEditor.EditorApplication.isUpdating};
var json=Newtonsoft.Json.JsonConvert.SerializeObject(state,Newtonsoft.Json.Formatting.Indented);
System.IO.File.WriteAllText("E:/4122Game/4122_GroupProject/docs/evidence/current/archive-readability-2026-11-09/delivery-state.json",json);
return json;
