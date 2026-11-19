import copy
import json
from pathlib import Path

root = Path('E:/4122Game/4122_GroupProject')
out = root/'docs/evidence/current/archive-readability-2026-11-09'
out.mkdir(parents=True, exist_ok=True)
spec = json.loads((root/'Temp/CSharpConsole/AgentScratch/archive-copy-rewrite.json').read_text(encoding='utf-8'))
catalog_path = root/'Assets/_Project/Resources/Narrative/catalog.json'
locale_path = root/'Assets/_Project/Resources/Localization/en_narrative.json'
catalog_raw = catalog_path.read_bytes().decode('utf-8')
locale_raw = locale_path.read_bytes().decode('utf-8')
catalog_before = json.loads(catalog_raw)
locale_before = json.loads(locale_raw)
assert len(spec['entries']) == len(catalog_before['archives']) == 22
assert {x['id'] for x in spec['entries']} == {x['id'] for x in catalog_before['archives']}
rows=[]
for replacement in spec['entries']:
    old = next(x for x in catalog_before['archives'] if x['id']==replacement['id'])
    matches = [x for x in locale_before['entries'] if x['source']==old['text']]
    assert len(matches)==1, old['id']
    old_encoded=json.dumps(old['text'],ensure_ascii=False)
    new_encoded=json.dumps(replacement['text'],ensure_ascii=False)
    assert catalog_raw.count(old_encoded)==1
    catalog_raw=catalog_raw.replace(old_encoded,new_encoded,1)
    old_pair='"source": '+old_encoded+',\r\n      "text": '+json.dumps(matches[0]['text'],ensure_ascii=False)
    new_pair='"source": '+new_encoded+',\r\n      "text": '+json.dumps(replacement['en'],ensure_ascii=False)
    assert locale_raw.count(old_pair)==1, old['id']
    locale_raw=locale_raw.replace(old_pair,new_pair,1)
    rows.append({'id':old['id'],'title':old['title'],'before':old['text'],'after':replacement['text'],
                 'english_before':matches[0]['text'],'english_after':replacement['en']})
catalog_after=json.loads(catalog_raw)
locale_after=json.loads(locale_raw)
expected=copy.deepcopy(catalog_before)
for item in expected['archives']:
    item['text']=next(x['text'] for x in spec['entries'] if x['id']==item['id'])
assert catalog_after==expected, 'Non-archive content changed'
assert len(locale_after['entries'])==len(locale_before['entries'])
for old,new in zip(locale_before['entries'],locale_after['entries']):
    rewrite=next((x for x in rows if x['before']==old['source']),None)
    assert new==({'source':rewrite['after'],'text':rewrite['english_after']} if rewrite else old)
catalog_path.write_bytes(catalog_raw.encode('utf-8'))
locale_path.write_bytes(locale_raw.encode('utf-8'))
(out/'copy-before-after.json').write_text(json.dumps({'author':'Shen Hanyang','entries':rows},ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
md=['# 调查档案可读性修订','', '开发记录署名：Shen Hanyang · 2026-11-09', '',
    '22条档案正文；保留标题、记录ID、收集条件、短对白及三段残章的原始开头。中英文正文同步。', '']
for row in rows:
    md.extend(['## '+row['title'],'','### 修改前','',row['before'],'','### 修改后','',row['after'],''])
(out/'copy-review.md').write_text('\n'.join(md),encoding='utf-8')
print(json.dumps({'archivesRevised':len(rows),'otherCatalogDataUnchanged':True,
    'englishPairsUpdated':len(rows),'longestChineseBody':max(len(x['text']) for x in spec['entries'])},ensure_ascii=False))
