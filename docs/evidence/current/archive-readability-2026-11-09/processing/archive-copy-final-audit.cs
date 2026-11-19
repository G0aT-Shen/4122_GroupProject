using System.Collections.Generic;
using System.Linq;
using UnityEngine.UI;
using Whisper.Levels;
using Whisper.Narrative;
using Whisper.Presentation;
GameLocalization._english=null;GameLocalization.Cache.Clear();GameLocalization.Templates.Clear();
var b=UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>().Narrative;
b.ReturnHome();
var catalog=NarrativeCatalog.LoadDefault();
var rows=new List<object>();var failures=new List<string>();
foreach(var language in new[]{GameLanguage.SimplifiedChinese,GameLanguage.English})
foreach(var entry in catalog.Archives)
{
    PresentationSettings.SetLanguage(language);b.OpenArchives(null,entry.Id);
    Canvas.ForceUpdateCanvases();Canvas.ForceUpdateCanvases();
    var body=b.Presenter.Archives.ReadingBody;body.ForceMeshUpdate(false,true);
    b.Presenter.Archives.ScrollReading(float.MaxValue);
    Canvas.ForceUpdateCanvases();Canvas.ForceUpdateCanvases();body.ForceMeshUpdate(false,true);
    var scroll=body.GetComponentInParent<ScrollRect>();
    var characters=body.textInfo.characterInfo.Take(body.textInfo.characterCount).Where(x=>x.isVisible).ToList();
    var last=characters.Last();var bottom=scroll.viewport.InverseTransformPoint(body.transform.TransformPoint(last.bottomLeft));
    var rendered=body.GetParsedText();
    var sourceMatches=body.text==entry.Text;var renderMatches=rendered==GameLocalization.Translate(entry.Text);
    var untranslated=language==GameLanguage.English&&GameLocalization.ContainsChinese(rendered);
    var reachable=bottom.y>=scroll.viewport.rect.yMin-3&&bottom.y<=scroll.viewport.rect.yMax+3;
    if(!sourceMatches||!renderMatches||untranslated||body.isTextOverflowing||!reachable)failures.Add(language+"/"+entry.Id);
    rows.Add(new{id=entry.Id,language=language.ToString(),sourceMatches,renderMatches,untranslated,font=body.fontSize,
        textOverflowing=body.isTextOverflowing,bodyHeight=body.rectTransform.rect.height,preferredHeight=body.preferredHeight,
        contentHeight=scroll.content.rect.height,viewportHeight=scroll.viewport.rect.height,scrollOffset=scroll.content.anchoredPosition.y,
        lastGlyphY=bottom.y,viewportBottom=scroll.viewport.rect.yMin,viewportTop=scroll.viewport.rect.yMax});
}
PresentationSettings.SetLanguage(GameLanguage.SimplifiedChinese);b.OpenArchives(null,"fragment_02");
var doc=new{author="Shen Hanyang",screen=new[]{Screen.width,Screen.height},checkedStates=rows.Count,failures,entries=rows};
System.IO.File.WriteAllText("E:/4122Game/4122_GroupProject/docs/evidence/current/archive-readability-2026-11-09/bilingual-runtime-audit.json",Newtonsoft.Json.JsonConvert.SerializeObject(doc,Newtonsoft.Json.Formatting.Indented));
return Newtonsoft.Json.JsonConvert.SerializeObject(new{checkedStates=rows.Count,failures});
