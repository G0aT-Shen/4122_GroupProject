"""Build five independently readable handoffs from the current animation task list."""
from pathlib import Path
import html
import json
import shutil
import zipfile


def build_deliveries(root, out, tasks):
    by_id = {t['id']: t for t in tasks}
    directions = ['e', 'ne', 'n', 'nw', 'w', 'sw', 's', 'se']
    def actions(*names):
        return [f'H-{name}-{d}' for name in names for d in directions]
    god_videos = [f'I-{god}-{state}' for god in ('sun','night','maw')
                  for state in ('reveal','focus','accept')]
    hero_keys = [f'H01-{d}' for d in directions]
    god_keys = [f'I-{god}' for god in ('sun','night','maw')]
    groups = [
        ('boss', 'Boss 独立清单', ['C08','C09','C11'],
         ['BOSS-p1','BOSS-p2','BOSS-p3'],
         'Boss入场、真身转化、落幕与胜利归程；三阶段定帧作为前置资料。'),
        ('part-1', '第一份｜八向移动与渡船',
         actions('walk','run','dash') + ['C01','C02','C03','C04','C05','C06','C10',
                                       'N03','N04','N05','N06','T01','T02'],
         hero_keys, '八向行走/跑步/冲刺，以及苏醒、登船、渡海、抵达与换房。'),
        ('part-2', '第二份｜八向连击与战斗过渡',
         actions('attack','attack2','attack3') +
         ['T03','T04','T05','T06','T07','T08','T09','T13','T14','T15','N01','N02'],
         hero_keys + god_keys,
         '三段连击、刷怪预告、波次、清场开门、奖励出现、医生动作与常规界面反馈。'),
        ('part-3', '第三份｜蓄力受击与神明显现',
         actions('charge','charge_release','hit') + god_videos +
         ['C07-sun','C07-night','C07-maw'],
         hero_keys + god_keys,
         '八向蓄力/释放/受击，三神首次显现与徽记显现、选中、确认动画。'),
        ('part-4', '第四份｜死亡交互、义肢与选取',
         actions('death','interact','whirl','rend') + ['C12','T10','T11','T12'],
         hero_keys + god_keys,
         '八向死亡/交互/义肢回旋/撕裂、医生装配、赐福卡和选房界面的过渡。'),
    ]
    all_video_ids = [id for _,_,ids,_,_ in groups for id in ids]
    expected = {t['id'] for t in tasks if t['mode'] == 'video'}
    assert len(all_video_ids) == len(set(all_video_ids))
    assert set(all_video_ids) == expected, (set(all_video_ids)-expected, expected-set(all_video_ids))
    assert [len(g[2]) for g in groups] == [3,37,36,36,36]
    assert {id for _,_,_,ids,_ in groups for id in ids} == {t['id'] for t in tasks if t['mode']=='image'}

    delivery = out/'delivery'
    delivery.mkdir(exist_ok=True)
    archive_dir = root/'tmp/animation-deliveries-2026-10-20'
    archive_dir.mkdir(parents=True, exist_ok=True)
    summaries = []
    css = '''body{background:#0b1119;color:#e1dac6;font:16px/1.8 "Microsoft YaHei",sans-serif;margin:0}main{max-width:1120px;margin:auto;padding:30px}a{color:#e6b85e}h1{font-size:30px}h2{margin-top:38px}.note,article{background:#111d29;border:1px solid #344754;border-radius:8px;padding:20px;margin:16px 0}.meta{color:#9caeb9}nav{display:flex;gap:18px;flex-wrap:wrap}.refs{display:flex;gap:14px;overflow:auto}.refs figure{margin:0;min-width:190px;width:240px}.refs img{width:100%;height:175px;object-fit:contain;background:#0a1018;image-rendering:pixelated}figcaption{font-size:12px;color:#9caeb9}pre{white-space:pre-wrap;overflow-wrap:anywhere;font:inherit;background:#0a121b;padding:16px}button,input{font:inherit;color:#e1dac6;background:#182631;border:1px solid #657781;border-radius:4px;padding:6px 12px}button{cursor:pointer}input{width:100%;box-sizing:border-box}.hidden{display:none}table{border-collapse:collapse;width:100%}td,th{border-bottom:1px solid #344754;text-align:left;padding:9px}@media(max-width:650px){main{padding:16px}h1{font-size:25px}}'''
    js = '''function filter(){const q=document.getElementById('q').value.trim().toLowerCase();let n=0;for(const el of document.querySelectorAll('#videos article')){const yes=!q||el.textContent.toLowerCase().includes(q);el.classList.toggle('hidden',!yes);if(yes)n++;}document.getElementById('count').textContent=n+' 条视频任务';}document.getElementById('q').addEventListener('input',filter);filter();async function copyPrompt(b){const text=b.closest('details').querySelector('pre').textContent;let ok=false;try{await navigator.clipboard.writeText(text);ok=true;}catch(e){const a=document.createElement('textarea');a.value=text;document.body.append(a);a.select();try{ok=document.execCommand('copy');}finally{a.remove();}}b.textContent=ok?'已复制':'请打开txt复制';setTimeout(()=>b.textContent='复制提示词',1500);}'''
    for slug, title, ids, supports, scope in groups:
        folder = delivery/slug
        videos = [by_id[id] for id in ids]
        static = [by_id[id] for id in supports]
        for directory in (folder, folder/'prompts', folder/'references'):
            directory.mkdir(parents=True, exist_ok=True)
        selected = videos + static
        needed_refs = sorted({name for t in selected for name in t['references']})
        wanted_files = {'README.md','index.html','tasks.json','prerequisites.json','reference-manifest.json'}
        wanted_files.update('prompts/'+Path(t['prompt']).name for t in selected)
        wanted_files.update('references/'+name for name in needed_refs)
        # Retire only generated handoff files inside this exact task output directory.
        for existing in folder.rglob('*'):
            if existing.is_file() and existing.relative_to(folder).as_posix() not in wanted_files:
                existing.unlink()
        for t in selected:
            shutil.copy2(out/t['prompt'], folder/t['prompt'])
        for name in needed_refs:
            shutil.copy2(out/'references'/name, folder/'references'/name)
        for filename, value in [('tasks.json',videos), ('prerequisites.json',static)]:
            (folder/filename).write_text(json.dumps(value,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
        manifest=json.loads((out/'reference-manifest.json').read_text(encoding='utf-8'))
        manifest['references']=[r for r in manifest['references'] if Path(r['file']).name in needed_refs]
        (folder/'reference-manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
        note = ('按视频任务数量分装；同一任务如包含两段独立镜头，仍须按原提示词分别输出。'
                '定帧与徽章设计提示词是前置配套，不计入视频数。'
                '徽章仅写提示词并附现有立绘，本包不生成徽章或视频。')
        md=[f'# {title}', '', '> 开发记录署名：Shen Hanyang。2026-10-20。', '',
            f'**{len(videos)}条视频任务 + {len(static)}条静态前置提示词。** {scope}', '', note, '',
            '[图文清单与完整可复制提示词](index.html) · [视频任务JSON](tasks.json) · [静态前置JSON](prerequisites.json)', '',
            '先用一个代表动作验证身份、握持、脚点及动画节奏，再批量扩展。各份共享已认可的八向定帧，不应分别重设计主角；主角机械左臂与持杖手归属保持一致。静态前置标记在多份中复用，不代表重复制作。', '',
            '## 视频清单', '', '| 序号 | 原编号 | 任务 | 提示词 |', '| --- | --- | --- | --- |']
        for i,t in enumerate(videos,1):
            md.append(f'| {i:02d} | {t["id"]} | {t["title"]} | [完整提示词]({t["prompt"]}) |')
        md += ['', '## 静态前置（不计视频数）', '', '| 原编号 | 内容 | 提示词 |', '| --- | --- | --- |']
        for t in static:
            md.append(f'| {t["id"]} | {t["title"]} | [完整提示词]({t["prompt"]}) |')
        md += ['', '## 交付检查', '',
               '每个视频保留原编号命名，不将多个方向或多种动作拼成蒙太奇。按各条提示词处理透明素材、游戏镜头小样与分层效果；字幕和UI由游戏叠加，不能烘焙入角色/效果。正式Boss和新方向定帧目前待制作，现有占位图及身份参考不能当成新素材。', '',
               '本包只重新分装现有制作任务；没有生成或接入动画，也没有进行实机动画验收。']
        (folder/'README.md').write_text('\n'.join(md)+'\n',encoding='utf-8')
        page=['<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">',
              f'<title>{title}</title><style>{css}</style><body><main><p class="meta">雾港低语 · 2026-10-20 · Shen Hanyang</p><h1>{title}</h1>',
              f'<p>{len(videos)}条视频任务 · {len(static)}条静态前置</p><p>{scope}</p><p class="note">{note}</p>',
              '<nav><a href="#videos">视频清单</a><a href="#prerequisites">静态前置</a><a href="README.md">Markdown</a><a href="tasks.json">JSON</a></nav>',
              '<section id="videos"><h2>视频任务</h2><input id="q" aria-label="搜索本份视频任务" placeholder="搜索编号或任务名称"><p id="count"></p>']
        for section, rows in [('videos',videos),('prerequisites',static)]:
            if section == 'prerequisites':
                page.append('</section><section id="prerequisites"><h2>静态前置：不计视频数量，已有认可稿时共用</h2>')
            for i,t in enumerate(rows,1):
                prompt=(out/t['prompt']).read_text(encoding='utf-8')
                page += [f'<article><h3>{i:02d} · {t["id"]} · {html.escape(t["title"])}</h3>',
                         f'<p class="meta">{html.escape(t["output"])}</p><p>当前：{html.escape(t["current"])}</p>']
                if t['dependency']:
                    page.append(f'<p class="note">前置：{html.escape(t["dependency"])}</p>')
                page.append('<div class="refs">')
                for ref in t['references']:
                    role=next((r.get('role',ref) for r in manifest['references'] if Path(r['file']).name==ref),ref)
                    page.append(f'<figure><a href="references/{ref}"><img loading="lazy" src="references/{ref}" alt="{html.escape(role)}"></a><figcaption>{html.escape(role)}</figcaption></figure>')
                page += ['</div>',f'<p>验收：{html.escape(t["acceptance"])}</p>',
                         f'<details><summary>完整提示词</summary><button onclick="copyPrompt(this)">复制提示词</button> · <a href="{t["prompt"]}">打开txt</a><pre>{html.escape(prompt)}</pre></details></article>']
        page += [f'</section><p class="meta">参考来源见reference-manifest.json；仅制作准备，动画体验待验收。</p></main><script>{js}</script></body></html>']
        (folder/'index.html').write_text('\n'.join(page),encoding='utf-8')
        archive_names = {
            'boss': 'boss',
            'part-1': '01_八向移动与渡船',
            'part-2': '02_八向连击与战斗过渡',
            'part-3': '03_蓄力受击与神明显现',
            'part-4': '04_死亡交互义肢与选取',
        }
        archive_name = archive_names[slug]
        archive=archive_dir/f'{archive_name}.zip'
        with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED) as package:
            for file in sorted(folder.rglob('*')):
                if file.is_file():
                    package.write(file,Path(archive_name)/file.relative_to(folder))
        with zipfile.ZipFile(archive) as package:
            assert package.testzip() is None
            names = set(package.namelist())
            assert f'{archive_name}/index.html' in names
            assert f'{archive_name}/README.md' in names
            for t in selected:
                assert f'{archive_name}/{t["prompt"]}' in names
                assert all(f'{archive_name}/references/{ref}' in names for ref in t['references'])
        if slug != archive_name:
            legacy_archive = archive_dir/f'{slug}.zip'
            legacy_archive.unlink(missing_ok=True)
        summaries.append(dict(id=slug,title=title,videoCount=len(videos),staticSupportCount=len(static),
                              taskIds=ids,supportIds=supports,page=f'{slug}/index.html',archive=str(archive)))
    report=dict(date='2026-10-20',author='Shen Hanyang',videosTotal=len(expected),
                bossVideos=3,otherVideos=145,parts=[37,36,36,36],
                uniqueVideoCoverage='all 148 task IDs exactly once',generatedMedia=False,deliveries=summaries)
    (delivery/'manifest.json').write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    overview=['# 动画制作分装：Boss独立，其余四份', '', '> 开发记录署名：Shen Hanyang。2026-10-20。', '',
              '原162条任务包含148条视频任务和14条静态设计任务。Boss独立3条视频，其余145条按37／36／36／36分装。静态前置可跨份共用，不计视频数；徽章仅提供提示词与已有立绘参考。', '',
              '| 分装 | 视频任务 | 静态前置提示词 | 入口 |', '| --- | --- | --- | --- |']
    for item in summaries:
        overview.append(f'| {item["title"]} | {item["videoCount"]} | {item["staticSupportCount"]} | [图文版]({item["page"]}) · [清单]({item["id"]}/README.md) |')
    overview += ['', '每份都含完整提示词、所需参考图、来源清单、前置依赖及验收要求，可独立复制给制作者。数量按现有视频任务统计，个别任务要求多个分镜分别输出；没有通过拼接动作减少原清单范围。', '',
                 '[分装JSON与完整编号](manifest.json) · [原始总清单](../README.md)']
    (delivery/'README.md').write_text('\n'.join(overview)+'\n',encoding='utf-8')
    overview_html=['<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">',
                   f'<title>动画制作分装</title><style>{css}</style><body><main><p class="meta">雾港低语 · Shen Hanyang · 2026-10-20</p><h1>Boss独立，其余分四份</h1>',
                   '<p class="note">148条视频任务：Boss 3条，其余37／36／36／36条。14条静态设计提示词按依赖附在对应份中，不计视频数量。徽章仅交付提示词与现有立绘。</p>']
    for item in summaries:
        overview_html.append(f'<article><h2>{item["title"]}</h2><p>{item["videoCount"]}条视频任务 + {item["staticSupportCount"]}条静态前置</p><a href="{item["page"]}">打开图文提示词</a> · <a href="{item["id"]}/README.md">查看清单</a></article>')
    overview_html += ['<p><a href="../index.html">原始总清单</a> · <a href="manifest.json">分装编号JSON</a></p></main></body></html>']
    (delivery/'index.html').write_text('\n'.join(overview_html),encoding='utf-8')
    return report
