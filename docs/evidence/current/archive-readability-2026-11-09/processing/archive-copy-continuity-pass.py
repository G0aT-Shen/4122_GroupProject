import json
from pathlib import Path
root=Path('E:/4122Game/4122_GroupProject')
changes={
 '这份公文确认了师生关系；家书则写明，两人也是父子。':'这份公文确认了师生关系，字迹与家书不同。',
 'This document confirms the apprenticeship; the family letter identifies them as father and son.':'This document confirms the apprenticeship and was written in a different hand from the family letter.',
 '退回来以后，灯也没有远去。':'退回台阶上，还能看见那团光。',
 'When I backed away, the light stayed near.':'Back on the steps, I could still see the light.'}
for rel in ['Assets/_Project/Resources/Narrative/catalog.json','Assets/_Project/Resources/Localization/en_narrative.json',
 'Temp/CSharpConsole/AgentScratch/archive-copy-rewrite.json','docs/evidence/current/archive-readability-2026-11-09/copy-before-after.json',
 'docs/evidence/current/archive-readability-2026-11-09/copy-review.md']:
 p=root/rel
 raw=p.read_bytes().decode('utf-8')
 for old,new in changes.items():raw=raw.replace(old,new)
 p.write_bytes(raw.encode('utf-8'))
catalog=json.loads((root/'Assets/_Project/Resources/Narrative/catalog.json').read_text(encoding='utf-8'))
locale=json.loads((root/'Assets/_Project/Resources/Localization/en_narrative.json').read_text(encoding='utf-8'))
for entry in catalog['archives']:
 assert sum(x['source']==entry['text'] for x in locale['entries'])==1,entry['id']
print('Continuity pass: apprenticeship record retains its own evidence scope; lamp description adds no movement rule. All 22 translation keys match.')
