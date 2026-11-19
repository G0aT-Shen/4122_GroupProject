"""Fresh one-shot payloads under Temp, never Assets. Shen Hanyang."""
from pathlib import Path
import json
H=Path(__file__).resolve().parent;R=H.parents[5];OLD=H.parent/'identity_correction_2026_11_09/recording-templates';TEMP=R/'Temp/CSharpConsole/AgentScratch'
for name in ('prepare','movement-record','delivery-audit','import-audit'):
    code=(OLD/f'identity-{name}.cs.txt').read_text().replace('movement-identity-correction-2026-11-09','movement-cohesion-fix-2026-11-09').replace('identity-movement-review-profile','cohesion-review-profile')
    code=code.replace('if(action=="run"&&direction==new Vector2(-1,1))continue;','')
    if name=='movement-record':
        code=code.replace('new Vector2(-direction.x*2,2)','new Vector2(-direction.x*2,-4)')
        code=code.replace('wall=new GameObject("Temporary review collision wall");wall.transform.position=blocked+Vector2.right*.77f;', 'Physics2D.SyncTransforms();float wallX=player.GetComponent<Collider2D>().bounds.max.x+.52f;wall=new GameObject("Temporary review collision wall");wall.transform.position=new Vector2(wallX,blocked.y);')
    (TEMP/f'cohesion-{name}.cs').write_text(code,encoding='utf-8')
    (H/f'recording-templates').mkdir(exist_ok=True);(H/f'recording-templates/cohesion-{name}.cs.txt').write_text(code,encoding='utf-8')
refresh='using UnityEditor;\nAssetDatabase.Refresh();\nUnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();\nreturn "Requested import and test assembly compilation.";\n'
(TEMP/'cohesion-refresh.cs').write_text(refresh)
request=dict(id='editor/test.run',args=dict(mode='playMode',testNames=['Whisper.Tests.PlayMode.MovementFerryPlayModeTests.AuthoredDirectionsHaveFootPivotsAndPreserveCardinalDashFallback','Whisper.Tests.PlayMode.ActionPack04ResourcesPlayModeTests.InstalledClipsHaveIndependentDirectionsAndUsableSpriteImportSettings'],groupNames=None,force=False))
(TEMP/'cohesion-tests.json').write_text(json.dumps(request,indent=2)+'\n')
print('Prepared fresh import, profile, movement recording, cleanup and focused resource tests.')
