"""Read-only checks for document authority, links, retired material and Unity assets."""
import argparse
import json
from pathlib import Path
import re
import subprocess
import sys
from urllib.parse import unquote

ROOT = Path(__file__).resolve().parents[1]
CREDIT = '开发记录署名：Shen Hanyang'
# User requested retiring abandoned work from both the checkout and GitHub.
# History remains available in Git; do not reintroduce these as active inputs.
RETIRED_PATHS = (
    # User's submission cleanup: retain test records, remove game tests and previews.
    'Assets/_Project/Tests/',
    'Assets/_Project/Tests.meta',
    'Assets/_Project/Scenes/CA01AnimationPreview.unity',
    'Assets/_Project/Scenes/CA01AnimationPreview.unity.meta',
    'Assets/_Project/Scenes/Pseudo3DTechPrototype.unity',
    'Assets/_Project/Scenes/Pseudo3DTechPrototype.unity.meta',
    'Assets/_Project/Scenes/Week1Prototype.unity',
    'Assets/_Project/Scenes/Week1Prototype.unity.meta',
    'Assets/_Project/Runtime/Presentation/CA01AnimationPreview.cs',
    'Assets/_Project/Runtime/Presentation/CA01AnimationPreview.cs.meta',
    'Assets/_Project/Runtime/Presentation/ExperienceValidationProbe.cs',
    'Assets/_Project/Runtime/Presentation/ExperienceValidationProbe.cs.meta',
    'Assets/_Project/Runtime/Presentation/ResourceValidationProbe.cs',
    'Assets/_Project/Runtime/Presentation/ResourceValidationProbe.cs.meta',
    'Assets/_Project/Editor/PixelFxValidation.cs',
    'Assets/_Project/Editor/PixelFxValidation.cs.meta',
    'Assets/_Project/Editor/Pseudo3DTechPrototypeBuilder.cs',
    'Assets/_Project/Editor/Pseudo3DTechPrototypeBuilder.cs.meta',
    'gdd/design/art/source/actionpack04-runtime-compaction-2026-12-01/',
    'gdd/design/art/source/dash_original/',
    # Superseded guidance removed on 2026-10-28.
    'gdd/design/gdd/08_战斗操作与手感实现.md',
    'gdd/production/六周开发计划.md',
    'gdd/production/六人+2026-10-05至2026-10-11+分工.md',
    'docs/handoffs/2026-10-05至2026-10-11-协作交接清单.md',
    'docs/handoffs/2026-10-20-分工交付状态.md',
    'docs/handoffs/2026-10-20-新增地图生图交付.md',
    'docs/handoffs/2026-10-20-组员交付审查与整合-对话摘要.md',
    'docs/decisions/ADR-0003-six-week-scope.md',
    'docs/decisions/ADR-0004-extension-features.md',
    'docs/decisions/ADR-0005-run-structure.md',
    'docs/decisions/ADR-0007-numeric-validation.md',
    'docs/decisions/ADR-0010-ui-toolkit.md',
    'docs/decisions/ADR-0013-art-asset-profiles.md',
    'docs/decisions/ADR-0014-environment-art-fidelity.md',
    'docs/development/role6-local-implementation.md',
    'docs/development/role6-change-manifest.json',
    'docs/development/game-improvements-checkpoint-2026-10-20.md',
    'docs/development/deity-dialogue-sequences-2026-10-21.md',
    'docs/development/dialogue-polish-2026-10-22.md',
    'docs/development/blessing-mystery-boss-2026-10-22.md',
    'docs/development/npc-interaction-flow-2026-10-21.md',
    'docs/development/雾港低语_AI神明语音提示词.md',
    'docs/development/雾港低语_AI配乐提示词.md',
    # Confirmed obsolete inputs retired on 2026-10-25; see cleanup evidence.
    'gdd/design/art/source/room_expansion_2026_10_20/rejected/',
    'gdd/design/art/source/room_expansion_2026_10_20/revisions/',
    'gdd/design/art/source/room_expansion_2026_10_20/generated/entrance_01_tidal_courtyard_plate.png',
    'gdd/design/art/source/room_expansion_2026_10_20/generated/boss_01_drowned_cathedral_plate.png',
    'gdd/design/art/source/room_expansion_2026_10_20/generated/boss_01_drowned_cathedral_ground.png',
    'gdd/design/art/source/room_expansion_2026_10_20/generated/boss_01_drowned_cathedral_objects.png',
    'gdd/design/art/source/room_expansion_2026_10_20/rooms/boss_01_drowned_cathedral/',
    'Assets/_Project/Resources/Investigation/Pipes/elbow-ne.png',
    'Assets/_Project/Resources/Investigation/Pipes/elbow-ne.png.meta',
    'Assets/_Project/Resources/Investigation/Pipes/elbow-se.png',
    'Assets/_Project/Resources/Investigation/Pipes/elbow-se.png.meta',
    'Assets/_Project/Resources/Investigation/Pipes/lamp.png',
    'Assets/_Project/Resources/Investigation/Pipes/lamp.png.meta',
    'Assets/_Project/Resources/Investigation/Pipes/outlet.png',
    'Assets/_Project/Resources/Investigation/Pipes/outlet.png.meta',
    'Assets/_Project/Resources/Investigation/Pipes/pipe-ne.png',
    'Assets/_Project/Resources/Investigation/Pipes/pipe-ne.png.meta',
    'Assets/_Project/Resources/Investigation/Pipes/pipe-se.png',
    'Assets/_Project/Resources/Investigation/Pipes/pipe-se.png.meta',
    'Assets/_Project/Resources/Investigation/Pipes/pipe-upright.png',
    'Assets/_Project/Resources/Investigation/Pipes/pipe-upright.png.meta',
    'Assets/_Project/Resources/Investigation/Pipes/pipe-ne-run.png',
    'Assets/_Project/Resources/Investigation/Pipes/pipe-ne-run.png.meta',
    'Assets/_Project/Resources/Investigation/Pipes/pipe-se-run.png',
    'Assets/_Project/Resources/Investigation/Pipes/pipe-se-run.png.meta',
    'tools/normalize_chapel_pipes.py',
    'gdd/design/art/source/chapel_pipe_network_2026_10_25/',
    'docs/development/剧情接入架构.md',
    'docs/development/免费角色与赐福特效.md',
    'docs/evidence/archive/deity-voice-direction-before-final-2026-10-21.md',
    'docs/evidence/archive/elevenlabs-deity-trial-2026-10-21/',
    'docs/evidence/archive/elevenlabs-night-trial-2026-10-21/',
    'docs/evidence/archive/elevenlabs-sun-trial-2026-10-21/',
    'docs/evidence/archive/harbor-voice-trial-2026-10-18/',
    'docs/evidence/archive/harbor-voice-trial-2026-10-20/',
    'docs/evidence/archive/night-voice-trial-2026-10-20/',
    'docs/evidence/archive/sun-voice-trial-2026-10-20/',
    'docs/evidence/current/deity-voice-integration-2026-10-21/prepare_selected_voices.py',
    'docs/evidence/current/deity-voice-integration-2026-10-21/stage_manifest.py',
    'docs/evidence/current/deity-voice-integration-2026-10-21/archive_trials.py',
    'docs/evidence/current/deity-voice-integration-2026-10-21/finalize_records.py',
    'docs/evidence/current/deity-voice-integration-2026-10-21/verify_final.py',

    'docs/archive/original-planning/',
    'gdd/design/art/source/chr_hushed_ca01/',
    'gdd/design/art/tools/build_ca01_libresprite.py',
    'gdd/design/art/tools/recut_ca01_reference.js',
    'Vendor/FreeVisuals/hormelz_melee-character.zip',
    'Vendor/FreeVisuals/kenney_particle-pack.zip',
    'Assets/_Project/Resources/FreeVisuals/',
    'Assets/_Project/Runtime/Presentation/FreeVfxLibrary.cs',
)
RETIRED_DOCUMENT_NAMES = {'企划书.pdf', '企划书六周规划总结.md'}
AUTHORITIES = {
    'gdd/design/gdd/00_游戏企划书_主文档.md': ['ADR-0015', '三神可共存'],
    'gdd/design/gdd/02_神明赐福系统.md': ['先随机一位神明', '三位神明赐福可同时持有', '1.5'],
    'gdd/production/Demo必做清单.md': ['M-07', '18条', '先神明后同神三选一'],
    'gdd/design/art/像素美术与UI风格圣经.md': [],
    'docs/current-baseline.md': ['6000.6.2f1', '种子房图首片'],
    'docs/handoffs/DEVELOPMENT.md': ['2026-10-05'],
    'docs/core-flow.md': ['San≥40', 'Schema 6'],
    'docs/development/home-archive-save-current-standards.md': [],
    'docs/development/房图与赐福接口.md': ['三位神明', '1.5'],
    'docs/decisions/ADR-0015-blessing-reward-selection.md': [],
    'docs/README.md': ['current-baseline.md', 'handoffs/DEVELOPMENT.md'],
    'gdd/开发文档_最终版.md': ['2026-10-01', '种子房图首片'],
}
GENERATED = {'library', 'temp', 'logs', 'usersettings', 'obj', 'build', 'builds',
             'profilercaptures', '.codex', '.kitwright', '.agents'}
DEVELOPMENT_FILES = {
    'README.md', 'CONTRIBUTING.md', 'tools/README.md',
    'gdd/开发文档_最终版.md', 'gdd/Unity技术架构与ADR.md',
    'gdd/质量门与测试计划.md', 'gdd/production/Must任务板与接口收口.md',
}

def git_files(*arguments):
    result = subprocess.check_output(['git', '-C', str(ROOT), 'ls-files', '-z', *arguments])
    return result.decode('utf-8').rstrip('\0').split('\0') if result else []

def is_development_document(path):
    return (path in DEVELOPMENT_FILES or path.startswith('Assets/') or
            (path.startswith('docs/') and not path.startswith(('docs/archive/', 'docs/exports/'))))

def check(tracked_only):
    candidates = set(git_files('--cached'))
    if not tracked_only:
        candidates.update(git_files('--others', '--exclude-standard'))
        candidates = {path for path in candidates if (ROOT / path).is_file()}
    errors = []
    links = documents = credits = 0
    lowered = {}
    for path in sorted(candidates):
        parts = path.split('/')
        if any(path.startswith(retired) if retired.endswith('/') else path == retired
               for retired in RETIRED_PATHS):
            errors.append(f'Retired material restored: {path}')
        if Path(path).name in RETIRED_DOCUMENT_NAMES:
            errors.append(f'Retired planning document restored: {path}')
        if path.startswith('docs/evidence/') and Path(path).suffix.lower() in {
                '.png', '.jpg', '.jpeg', '.gif', '.webp', '.mp4', '.mov', '.wav', '.mp3', '.cs', '.py'}:
            errors.append(f'Test records must not contain discarded media or test code: {path}')
        if parts[0].lower() in GENERATED or path.startswith('tools/local-reference/'):
            errors.append(f'Local/generated material is tracked: {path}')
        if parts[0] in {'output', 'outputs', 'tmp'} or path == 'DEVELOPMENT.md':
            errors.append(f'Obsolete root path restored: {path}')
        if len(parts) == 1 and Path(path).suffix.lower() in {'.pdf', '.xlsx', '.docx', '.pptx'}:
            errors.append(f'Unclassified root document: {path}')
        if len(parts) == 1 and path.endswith('.md') and path not in {'README.md', 'CONTRIBUTING.md'}:
            errors.append(f'Unclassified root Markdown: {path}')
        key = path.casefold()
        if key in lowered and lowered[key] != path:
            errors.append(f'Windows filename collision: {path} / {lowered[key]}')
        lowered[key] = path
        full = ROOT / path
        if not full.is_file():
            errors.append(f'Tracked file missing from checkout: {path}')
            continue
        # Unity does not import dotfiles, including the NuGet resolver's install manifest.
        imported_asset = path.startswith('Assets/') and not any(part.startswith('.') for part in Path(path).parts)
        if imported_asset and not path.endswith('.meta'):
            if path + '.meta' not in candidates:
                errors.append(f'Unity asset .meta not included: {path}')
        if imported_asset and path.endswith('.meta'):
            asset = path[:-5]
            if asset not in candidates and not any(item.startswith(asset + '/') for item in candidates):
                errors.append(f'Unity .meta has no tracked asset: {path}')
        if not path.endswith('.md') or path.startswith(('Vendor/', 'tools/local-reference/')):
            continue
        documents += 1
        content = full.read_text(encoding='utf-8-sig')
        if re.search(r'^(<<<<<<< |>>>>>>> )', content, flags=re.M):
            errors.append(f'Unresolved merge conflict: {path}')
        if is_development_document(path):
            if CREDIT not in content:
                errors.append(f'Development credit missing: {path}')
            credits += 1
        body = re.sub(r'```[^\n]*\n.*?```', '', content, flags=re.S)
        for match in re.finditer(r'!?\[[^\]\n]*\]\(([^\n)]+)\)', body):
            target = match.group(1).strip()
            if re.match(r'^[a-z][a-z0-9+.-]*:', target, flags=re.I) or target.startswith('#'):
                continue
            target = re.sub(r'\s+["\'].*$', '', target).strip('<>')
            target = unquote(target.split('#', 1)[0])
            if not target:
                continue
            links += 1
            resolved = (full.parent / target).resolve()
            try:
                relative = resolved.relative_to(ROOT).as_posix()
            except ValueError:
                errors.append(f'Local link leaves repository: {path} -> {target}')
                continue
            tracked_target = relative in candidates or any(item.startswith(relative + '/') for item in candidates)
            if not resolved.exists() or not tracked_target:
                errors.append(f'Link target missing or not included in repository: {path} -> {target}')
    for path, required in AUTHORITIES.items():
        full = ROOT / path
        if path not in candidates or not full.is_file():
            errors.append(f'Current authority missing: {path}')
        else:
            content = full.read_text(encoding='utf-8-sig')
            for token in required:
                if token not in content:
                    errors.append(f'Current rule/entry reverted: {path}: {token}')
    manifest = json.loads((ROOT / 'Packages/manifest.json').read_text(encoding='utf-8-sig'))
    console = manifest['dependencies'].get('com.zh1zh1.csharpconsole')
    if console != 'file:../Vendor/com.zh1zh1.csharpconsole':
        errors.append('CSharp Console must use the active Vendor dependency.')
    if 'Vendor/com.zh1zh1.csharpconsole/package.json' not in candidates:
        errors.append('Active Vendor package is missing from repository.')
    return {'ok': not errors, 'files_checked': len(candidates), 'markdown_documents': documents,
            'development_documents_credited': credits, 'local_links_checked': links,
            'retired_paths_checked': len(RETIRED_PATHS), 'errors': errors}

if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--tracked-only', action='store_true', help='Check only indexed/committed files (CI mode).')
    report = check(parser.parse_args().tracked_only)
    print(json.dumps(report, ensure_ascii=False, indent=2))
    sys.exit(0 if report['ok'] else 1)
