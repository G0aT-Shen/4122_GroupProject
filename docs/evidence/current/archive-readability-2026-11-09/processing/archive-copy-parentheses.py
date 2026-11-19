import json
from pathlib import Path
root=Path('E:/4122Game/4122_GroupProject')
out=root/'docs/evidence/current/archive-readability-2026-11-09'
catalog_path=root/'Assets/_Project/Resources/Narrative/catalog.json'
locale_path=root/'Assets/_Project/Resources/Localization/en_narrative.json'
spec_path=root/'Temp/CSharpConsole/AgentScratch/archive-copy-rewrite.json'
catalog_raw=catalog_path.read_bytes().decode('utf-8')
locale_raw=locale_path.read_bytes().decode('utf-8')
catalog=json.loads(catalog_raw);locale=json.loads(locale_raw)
spec=json.loads(spec_path.read_text(encoding='utf-8'))
review=json.loads((out/'copy-before-after.json').read_text(encoding='utf-8'))
# Narrative framing and physical-document notes; field observations remain in the record's own voice.
paragraphs={
 'home_clocktower_sketch':[0,-1], 'profile_nate_ward':[-1],
 'evidence_catch_ledger':[-1], 'evidence_missing_register':[-1],
 'evidence_medical_notes':[-1], 'evidence_chapel_margin':[0,-2,-1],
 'fragment_01':[-1], 'fragment_02':[-1], 'fragment_03':[1,2,3],
 'evidence_father_letter':[0,-1], 'evidence_apprentice_record':[0,2],
 'evidence_port_carbon':[0,-1], 'evidence_seat_tag':[0,-1],
 'evidence_bell_case_sheet':[0,-1], 'evidence_choir_roster':[-2,-1],
 'evidence_confiscated_blade':[-1], 'evidence_listening_death_register':[-1],
 'evidence_listening_seal':[-1]}
def wrap(text,indices,language,heading=False):
 parts=text.split('\n\n');left,right=('（','）') if language=='zh' else ('(',')')
 if heading:
  first,rest=parts[0].split('\n',1);parts[0]=left+first+right+'\n'+rest
 for i in indices:parts[i]=left+parts[i]+right
 return '\n\n'.join(parts)
count=0
for entry in catalog['archives']:
 if entry['id'] not in paragraphs:continue
 translated=next(x for x in locale['entries'] if x['source']==entry['text'])
 indices=paragraphs[entry['id']]
 assert len(entry['text'].split('\n\n'))==len(translated['text'].split('\n\n')),entry['id']
 new=wrap(entry['text'],indices,'zh',entry['id'].startswith('fragment_'))
 en=wrap(translated['text'],indices,'en',entry['id'].startswith('fragment_'))
 old_encoded=json.dumps(entry['text'],ensure_ascii=False);new_encoded=json.dumps(new,ensure_ascii=False)
 assert catalog_raw.count(old_encoded)==1
 catalog_raw=catalog_raw.replace(old_encoded,new_encoded,1)
 old_pair='"source": '+old_encoded+',\r\n      "text": '+json.dumps(translated['text'],ensure_ascii=False)
 new_pair='"source": '+new_encoded+',\r\n      "text": '+json.dumps(en,ensure_ascii=False)
 assert locale_raw.count(old_pair)==1
 locale_raw=locale_raw.replace(old_pair,new_pair,1)
 item=next(x for x in spec['entries'] if x['id']==entry['id']);item['text']=new;item['en']=en
 item=next(x for x in review['entries'] if x['id']==entry['id']);item['after']=new;item['english_after']=en
 count+=1
catalog_path.write_bytes(catalog_raw.encode('utf-8'));locale_path.write_bytes(locale_raw.encode('utf-8'))
spec_path.write_text(json.dumps(spec,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
(out/'copy-before-after.json').write_text(json.dumps(review,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
md=['# 调查档案可读性修订','','开发记录署名：Shen Hanyang · 2026-11-09','',
 '22条档案正文，中英文同步；18条中涉及纸张、字迹、残缺及旁述的部分按用户要求加括号。','']
for item in review['entries']:md.extend(['## '+item['title'],'','### 修改前','',item['before'],'','### 修改后','',item['after'],''])
(out/'copy-review.md').write_text('\n'.join(md),encoding='utf-8')
print(json.dumps({'entriesWithParenthesizedDescriptions':count,'fragment02Ending':next(x for x in spec['entries'] if x['id']=='fragment_02')['text'].split('\n\n')[-1]},ensure_ascii=False))
