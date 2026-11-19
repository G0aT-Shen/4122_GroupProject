using System.Collections;
using Whisper.Levels;
using Whisper.Presentation;
IEnumerator ArchiveCopyFinalCapture()
{
    var path="E:/4122Game/4122_GroupProject/docs/evidence/current/archive-readability-2026-11-09";
    var audit=path+"/bilingual-runtime-audit.json";
    while(!System.IO.File.ReadAllText(audit).Contains("renderMatches"))yield return null;
    var b=UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>().Narrative;
    PresentationSettings.SetLanguage(GameLanguage.SimplifiedChinese);
    b.OpenArchives(null,"fragment_02");yield return null;yield return null;yield return new WaitForEndOfFrame();
    var top=ScreenCapture.CaptureScreenshotAsTexture();System.IO.File.WriteAllBytes(path+"/fragment-02-after.png",top.EncodeToPNG());UnityEngine.Object.Destroy(top);
    b.Presenter.Archives.ScrollReading(float.MaxValue);yield return null;yield return new WaitForEndOfFrame();
    var bottom=ScreenCapture.CaptureScreenshotAsTexture();System.IO.File.WriteAllBytes(path+"/fragment-02-bottom.png",bottom.EncodeToPNG());UnityEngine.Object.Destroy(bottom);
    b.OpenArchives(null,"fragment_02");
}
UnityEngine.Object.FindAnyObjectByType<CombatEffects>().StartCoroutine(ArchiveCopyFinalCapture());
return "Capturing the revised journal page after the bilingual audit completes.";
