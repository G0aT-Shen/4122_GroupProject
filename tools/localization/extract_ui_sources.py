"""Extract C# string literals for display localization without changing code."""
import json,re,pathlib
ROOT=pathlib.Path(__file__).resolve().parents[2]
HAN=re.compile('[\\u3400-\\u9fff]')
rows=[]
def scan(s,file,start=0,end=None):
    end=len(s) if end is None else end
    i=start
    while i<end:
        if s.startswith('//',i):
            j=s.find('\n',i);i=end if j<0 else j+1;continue
        if s.startswith('/*',i):
            j=s.find('*/',i+2);i=end if j<0 else j+2;continue
        m=re.match(r'(\$@|@\$|\$|@)?"',s[i:])
        if not m:i+=1;continue
        begin=i;prefix=m.group(1) or '';i+=len(m[0]);parts=[];expr=[]
        while i<end:
            c=s[i]
            if c=='"':
                if '@' in prefix and i+1<end and s[i+1]=='"':parts.append('"');i+=2;continue
                i+=1;break
            if c=='\\' and '@' not in prefix:
                char=s[i+1];parts.append({'n':'\n','r':'\r','t':'\t','"':'"','\\':'\\'}.get(char,char));i+=2;continue
            if c=='{' and '$' in prefix:
                if s.startswith('{{',i):parts.append('{');i+=2;continue
                pos=i+1;j=pos;depth=1;quote=False
                while j<end and depth:
                    if s[j]=='"':
                        j+=1
                        while j<end:
                            if s[j]=='\\':j+=2;continue
                            if s[j]=='"':j+=1;break
                            j+=1
                        continue
                    if s[j]=='{':depth+=1
                    if s[j]=='}':depth-=1
                    if depth:j+=1
                raw=s[pos:j];scan(s,file,pos,j)
                fmt=re.search(r':([^:]+)$',raw) if '?' not in raw else None
                parts.append('{'+str(len(expr))+((':'+fmt[1]) if fmt else '')+'}')
                expr.append(raw);i=j+1;continue
            if c=='}' and '$' in prefix and s.startswith('}}',i):parts.append('}');i+=2;continue
            parts.append(c);i+=1
        value=''.join(parts)
        if HAN.search(value):rows.append({'source':value,'file':file,'line':s.count('\n',0,begin)+1,'expressions':expr})
for f in sorted((ROOT/'Assets/_Project/Runtime').rglob('*.cs')):
    scan(f.read_text(encoding='utf-8-sig'),f.relative_to(ROOT).as_posix())
unique={}
for r in rows:unique.setdefault(r['source'],[]).append({k:v for k,v in r.items() if k!='source'})
output=[{'source':s,'occurrences':r} for s,r in unique.items()]
path=ROOT/'tools/localization/ui-source-inventory.json'
path.write_text(json.dumps({'entries':output},ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
for n,r in enumerate(output):print(str(n)+'\t'+json.dumps(r['source'],ensure_ascii=False))
print('COUNT',len(output))
