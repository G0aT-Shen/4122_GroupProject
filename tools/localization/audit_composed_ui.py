"""Offline audit of composed UI strings against the display-boundary catalog."""
import json,pathlib,re
ROOT=pathlib.Path(__file__).resolve().parents[2]
HAN=re.compile('[\u3400-\u9fff]');PH=re.compile(r'\{(\d+)(?:[^{}]*)\}')
entries={}
for name in ['en_narrative','en_ui','en_extra']:
 for row in json.loads((ROOT/f'Assets/_Project/Resources/Localization/{name}.json').read_text(encoding='utf-8-sig'))['entries']:
  entries[row['source']]=row['text']
templates=[]
for s,t in entries.items():
 if not PH.search(s):continue
 parts=[];pos=0;used=set();literal=0
 for m in PH.finditer(s):
  piece=s[pos:m.start()];literal+=len(piece);parts.append(re.escape(piece));name='p'+m[1]
  parts.append('(?P='+name+')' if name in used else '(?P<'+name+'>[^\\r\\n]*?)');used.add(name);pos=m.end()
 parts.append(re.escape(s[pos:]));literal+=len(s[pos:]);
 if literal>0:templates.append((literal,re.compile('^'+''.join(parts)+'$',re.S),t))
templates.sort(key=lambda row:-row[0])
keys=sorted((s for s in entries if not PH.search(s) and HAN.search(s)),key=len,reverse=True)
def translate(s,depth=0):
 if s in entries:return entries[s]
 if not HAN.search(s) or depth>8:return s
 for _,pattern,t in templates:
  m=pattern.match(s)
  if m:return PH.sub(lambda p:translate(m['p'+p[1]],depth+1),t)
 if '\n' in s:return '\n'.join(translate(line,depth+1) for line in s.split('\n'))
 out='';i=0
 while i<len(s):
  match=next((k for k in keys if s.startswith(k,i)),None)
  if match:out+=entries[match];i+=len(match)
  else:out+=s[i];i+=1
 return out
samples=[
 '冲刺  1 / 2   ·   回充 1.2s',
 '打捞铜币 6   ·   赐福 3\n燧日 / 缄夜 / 噬渊',
 '第 2 波 · 敌人 3 · 护盾 10 · 潜行 · 下击必暴击 · 闪避减伤',
 'Lv1：普攻与冲刺攻击伤害 +15%。\nLv2：C / LB 释放撕裂，前方 110° 扇形，冷却 6 秒；Q 蓄力保留。\nLv3：普攻第三段命中范围扩展为周身回旋。\n\n装配代价：理智上限 −5。升级不重复增加上限代价。\n升级 Lv2：深潜残渣 ×5；现有 6。\n\n材料来源：真实击败精英获得 3 份深潜残渣，击败主教获得 5 份；归家时入柜。',
 '灼印 · 普攻附加点燃：每秒3点伤害，持续3秒。（领取 0 理智）',
 '献祭 · 主动消耗10 San，本房攻击力+30%，可叠加3层。（领取 10 理智；主动另耗 10 / 次）',
 '潮蚀庭院出发。以下是下次出发的已知路线。\n\n第 1 层：战斗 / 宝箱\n第 2 层：精英 / 休整',
 '死亡归来\n本次入账：神谕残页 1，深潜残渣 3。\n收录档案 5 份；已知神名 2 位。',
 '领取 10 San     ·     主动另耗 10 San / 次',
 '领取代价    <color=#E8E1D1>10 San</color>\n主动发动    <color=#E5ADB6>10 San / 次</color>',
 '1  /  潮蚀干船坞  ·  后续：沉钟礼拜堂 / 封印圣所',
 'Z · 清雾显形 +6 理智',
 'E · 调查潮蚀祭印',
]
results=[{'source':s,'translated':translate(s),'remaining_chinese':bool(HAN.search(translate(s)))} for s in samples]
print(json.dumps({'cases':len(results),'failed':sum(r['remaining_chinese'] for r in results),'results':results},ensure_ascii=False,indent=2))


