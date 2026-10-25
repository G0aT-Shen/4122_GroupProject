"""Audit generated UI records and produce a one-take-per-cue download index."""
import csv
import hashlib
import html
import io
import json
from collections import Counter
from eleven_deities_plan import OUT, PROJECT

def load(name): return json.loads((OUT/name).read_text(encoding='utf-8'))
def write(name, data): (OUT/name).write_text(json.dumps(data, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest()

def main():
    plan = load('production-plan.json')
    sun = load('sun-generation-log.json')
    history = load('sun-selected-history.json')
    maw = load('maw-generation-log.json')
    assert sha(PROJECT/'Assets/_Project/Resources/Narrative/catalog.json') == plan['source_catalog_sha256']
    expected_sun = [e for e in plan['entries'] if e['role']=='sun' and 'existing_resource' not in e]
    expected_maw = [e for e in plan['entries'] if e['role']=='maw' and 'existing_resource' not in e]
    assert len(sun) == len(history) == len(expected_sun) == 79
    assert len(maw) == len(expected_maw) == 78
    assert [e['number'] for e in sun] == [e['number'] for e in history] == list(range(2,81))
    assert [e['number'] for e in maw] == list(range(2,80))
    assert len(set(e['selectedHistoryId'] for e in history)) == 79
    assert len(set(e['historyUrl'] for e in maw)) == 78
    # The first new Sun line was generated before tags were introduced. Keep it once.
    assert sun[0]['input'] == expected_sun[0]['text']
    expected_sun[0]['synthesis_text'] = sun[0]['input']
    expected_sun[0]['performance'] = '沿用已认可声线与无标签原设置；本轮先前已生成，不为追加标签重做'
    rows = []
    for entry, rec, hist in zip(expected_sun, sun, history):
        assert entry['synthesis_text'] == rec['input'] == hist['input']
        assert hist['selectedTake'] == 1 and hist['selectedHistoryId'] in hist['allHistoryIds']
        rows.append({'role':'燧日','number':entry['number'],'id':entry['id'],'subtitle':entry['text'],
                     'mode':'speech','suggested_filename':entry['id']+'.mp3','selected_take':1,
                     'history_id':hist['selectedHistoryId'],
                     'history_url':'https://elevenlabs.io/app/speech-synthesis/text-to-speech',
                     'performance':entry['performance'],'synthesis_text':entry['synthesis_text'],
                     'download_note':'文本转语音→历史，搜索本句；取较早的第1代。history_id用于精确定位。'})
    for entry, rec in zip(expected_maw, maw):
        assert rec['id'] == entry['id'] and rec['prompt'] == entry['sfx_prompt']
        assert rec['duration'] == entry['duration_seconds'] and rec['selectedTake'] == 1
        assert 'no words in any language' in rec['prompt']
        assert not any('\u4e00' <= ch <= '\u9fff' for ch in rec['prompt'])
        rows.append({'role':'噬渊','number':entry['number'],'id':entry['id'],'subtitle':entry['text'],
                     'mode':'nonverbal','suggested_filename':entry['id']+'.mp3','selected_take':1,
                     'history_id':rec['historyUrl'].split('id=')[-1],'history_url':rec['historyUrl'],
                     'performance':entry['nonverbal_intent'],'synthesis_text':'',
                     'download_note':'打开本行历史链接，只下载#1。字幕仅为剧情绑定含义，绝不朗读。'})
    approved = json.loads((PROJECT/'tools/approved_harbor_voices.json').read_text(encoding='utf-8'))
    protected = []
    for key, voice in approved['voices'].items():
        path = PROJECT/voice['source_file']
        assert sha(path) == voice['sha256']
        assert sha(PROJECT/voice['reference_dry']) == voice['reference_dry_sha256']
        runtime = PROJECT/'Assets/_Project/Resources/Audio/Harbor'/(key+'.wav')
        assert sha(runtime) == voice['sha256']
        protected.append({'voice':key,'selected_sha256':voice['sha256'],'runtime_sha256':sha(runtime),
                          'reference_sha256':voice['reference_dry_sha256']})
    write('production-plan.json',plan)
    write('download-index.json',{'version':1,'entries':rows,'one_selected_take_per_cue':True,
                                'selection_is_not_listening_approval':True,'downloaded':False})
    stream=io.StringIO(newline='')
    writer=csv.DictWriter(stream,fieldnames=list(rows[0])); writer.writeheader(); writer.writerows(rows)
    (OUT/'download-index.csv').write_text(stream.getvalue(),encoding='utf-8-sig')
    table=[]
    for row in rows:
        table.append('<tr><td>'+html.escape(row['role'])+'</td><td>'+str(row['number'])+'</td><td>'+html.escape(row['subtitle'])+
                     '</td><td>'+html.escape(row['performance'])+'</td><td><a href="'+html.escape(row['history_url'],quote=True)+
                     '" target="_blank" rel="noopener">打开历史</a></td><td>'+str(row['selected_take'])+'</td><td><code>'+html.escape(row['history_id'])+'</code></td></tr>')
    page='''<!doctype html><html lang="zh-CN"><meta charset="utf-8"><title>燧日与噬渊语音下载清单</title>
<style>body{font:15px/1.6 system-ui;margin:30px;background:#111820;color:#e4e9ef}input{padding:10px;width:340px}table{border-collapse:collapse;width:100%;margin-top:20px}td,th{text-align:left;padding:9px;border-bottom:1px solid #344351}a{color:#93c6ff}code{font-size:12px}th{position:sticky;top:0;background:#1c2936}</style>
<h1>燧日与噬渊语音下载清单 · 2026-10-25</h1><p>新增157处：燧日79句中文对白，噬渊78处无词吼声。每处仅指定一个版本，尚未下载或接入游戏。</p>
<p>燧日：文本转语音→历史，搜索台词，取较早的第1代；噬渊：点击本行历史链接，下载#1。平台默认产生两个／四个候选，本清单只选一条。选择为制作默认值，尚未逐句试听，不代表听感验收通过。</p>
<p>燧日“余火未熄，向光而行。”与噬渊首遇原有认可低吟继续使用项目原音，无需重下载。</p>
<input id="search" placeholder="筛选角色、台词、情绪或编号"><table><thead><tr><th>角色</th><th>序号</th><th>字幕含义</th><th>语气</th><th>页面</th><th>版本</th><th>历史编号</th></tr></thead><tbody>'''+''.join(table)+'''</tbody></table><script>document.querySelector('#search').addEventListener('input',e=>{const q=e.target.value.toLowerCase();for(const r of document.querySelectorAll('tbody tr'))r.hidden=!r.textContent.toLowerCase().includes(q)});</script></html>'''
    (OUT/'下载清单.html').write_text(page,encoding='utf-8')
    summary={'status':'all_requested_new_cues_generated_in_elevenlabs_history','new_sun_speech':79,
             'new_maw_nonverbal_cues':78,'total_new_selected_cues':157,'existing_approved_cues_reused':2,
             'total_unique_cue_coverage':159,'sun_history_ids_verified':79,'maw_unique_history_links':78,
             'maw_nominal_total_seconds':sum(r['duration'] for r in maw),
             'automatic_candidates':{'sun_per_request':2,'maw_per_request':4},'selected_per_cue':1,
             'additional_manual_regenerations':0,'purchases_or_upgrades':False,
             'downloaded':False,'unity_publication':False,'human_or_agent_listening':False,
             'technical_audio_checks':False,'protected_approved_sources':protected,
             'checks':['exact current catalog hash','79 Sun generation records and paired history IDs',
                       '78 Maw unique histories, prompt and duration match','one selected take per cue',
                       'Maw prompts have no Chinese dialogue; explicitly exclude words in all languages',
                       'three approved originals, references and runtime WAV hashes preserved'],
             'limits':['Generated sound and delivery have not been listened to. Tags are directions, not verified performance.',
                       'Maw has no fixed TTS voice ID; uses approved timbre description. Cross-cue identity requires listening.',
                       'No local new audio files exist until user downloads them.']}
    write('verification.json',summary)
    print(json.dumps({k:summary[k] for k in ('status','new_sun_speech','new_maw_nonverbal_cues','total_new_selected_cues','total_unique_cue_coverage')},ensure_ascii=False))

if __name__=='__main__': main()
