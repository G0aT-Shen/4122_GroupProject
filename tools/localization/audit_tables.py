"""Validate the shipped translation tables without modifying game content."""
import json,pathlib,re
root=pathlib.Path(__file__).resolve().parents[2]
allrows={};conflicts=[];counts={}
for f in (root/'Assets/_Project/Resources/Localization').glob('en_*.json'):
 rows=json.loads(f.read_text(encoding='utf-8-sig'))['entries'];counts[f.name]=len(rows)
 for r in rows:
  s,t=r['source'],r['text']
  if s in allrows and allrows[s][0]!=t:conflicts.append({'source':s,'a':allrows[s],'b':[t,f.name]})
  allrows[s]=(t,f.name)
  assert not re.search('[\u3400-\u9fff]',t),(f,s,t)
  assert sorted(re.findall(r'\{\d+(?::[^{}]+)?\}',s))==sorted(re.findall(r'\{\d+(?::[^{}]+)?\}',t)),(f,s,t)
inv=root/'tools/localization/ui-source-inventory.json'
missing=[r['source'] for r in json.loads(inv.read_text(encoding='utf-8-sig'))['entries'] if r['source'] not in allrows]
report={'table_entries':counts,'unique':len(allrows),'conflicts':conflicts,'missing_source_literals':missing,'untranslated_targets':0,'placeholder_mismatches':0}
print(json.dumps(report,ensure_ascii=False,indent=2))
if conflicts or missing:raise SystemExit(1)
