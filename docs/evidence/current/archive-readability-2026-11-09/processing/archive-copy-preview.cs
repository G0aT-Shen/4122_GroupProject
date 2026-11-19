using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine.UI;
using Whisper.Levels;
using Whisper.Narrative;
using Whisper.Presentation;
IEnumerator ArchiveCopyPreview()
{
    var c=UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>();
    var b=c.Narrative;
    PresentationSettings.SetLanguage(GameLanguage.SimplifiedChinese);
    b.ReturnHome();yield return null;yield return null;
    var catalog=NarrativeCatalog.LoadDefault();
    foreach(var entry in catalog.Archives)b.Progress.CollectArchive(entry.Id);
    var audit=new List<object>();
    foreach(var language in new[]{GameLanguage.SimplifiedChinese,GameLanguage.English})
    foreach(var entry in catalog.Archives)
    {
        PresentationSettings.SetLanguage(language);
        b.OpenArchives(null,entry.Id);yield return null;yield return null;
        Canvas.ForceUpdateCanvases();
        var body=b.Presenter.Archives.ReadingBody;
        var scroll=body.GetComponentInParent<ScrollRect>();
        var topText=body.text;
        b.Presenter.Archives.ScrollReading(float.MaxValue);yield return null;
        Canvas.ForceUpdateCanvases();body.ForceMeshUpdate(false,true);
        var visible=body.textInfo.characterInfo.Take(body.textInfo.characterCount).Where(x=>x.isVisible).ToList();
        var last=visible.Last();
        var bottom=scroll.viewport.InverseTransformPoint(body.transform.TransformPoint(last.bottomLeft));
        var rendered=body.GetParsedText();
        audit.Add(new{id=entry.Id,title=entry.Title,language=language.ToString(),sourceMatches=topText==entry.Text,renderMatches=rendered==GameLocalization.Translate(entry.Text),untranslated=language==GameLanguage.English&&GameLocalization.ContainsChinese(rendered),font=body.fontSize,
            textOverflowing=body.isTextOverflowing,bodyHeight=body.rectTransform.rect.height,
            preferredHeight=body.preferredHeight,contentHeight=scroll.content.rect.height,viewportHeight=scroll.viewport.rect.height,
            scrollOffset=scroll.content.anchoredPosition.y,lastGlyphY=bottom.y,
            viewportBottom=scroll.viewport.rect.yMin,viewportTop=scroll.viewport.rect.yMax});
    }
    PresentationSettings.SetLanguage(GameLanguage.SimplifiedChinese);
    b.OpenArchives(null,"fragment_02");yield return null;yield return null;
    var doc=new{author="Shen Hanyang",screen=new[]{Screen.width,Screen.height},isolatedProfile=NarrativeRuntimeOptions.ProfilePathOverride,entries=audit};
    System.IO.File.WriteAllText("E:/4122Game/4122_GroupProject/docs/evidence/current/archive-readability-2026-11-09/bilingual-runtime-audit.json",Newtonsoft.Json.JsonConvert.SerializeObject(doc,Newtonsoft.Json.Formatting.Indented));
}
UnityEngine.Object.FindAnyObjectByType<CombatEffects>().StartCoroutine(ArchiveCopyPreview());
return "Checking all Chinese archive pages and leaving fragment 02 open.";
