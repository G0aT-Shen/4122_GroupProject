import pathlib,json,re
r=pathlib.Path(__file__).resolve().parents[2]
seen={}
for folder in ['Assets/_Project/Art/Levels/DrownedPortL01_25D/rooms','Assets/_Project/Art/Environment/RoomExpansion48','Assets/_Project/Resources/Home','Assets/_Project/Resources/Courtyard']:
 for p in (r/folder).rglob('*.json'):
  if 'manifest' in p.name or p.name in ['import-report.json','slices.json']:continue
  d=json.loads(p.read_text(encoding='utf-8-sig'))
  def walk(x,key=''):
   if isinstance(x,str) and re.search('[\u3400-\u9fff]',x):seen.setdefault(x,[]).append(str(p.relative_to(r))+':'+key)
   elif isinstance(x,list):
    for v in x:walk(v,key)
   elif isinstance(x,dict):
    for k,v in x.items():walk(v,key+'.'+k)
  walk(d)
for s,files in seen.items():print(json.dumps(s,ensure_ascii=False)+' | '+files[0])

