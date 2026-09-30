"""Read-only checks for document authority, links, archive integrity and Unity assets."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys
from urllib.parse import unquote

ROOT = Path(__file__).resolve().parents[1]
CREDIT = '开发记录署名：Shen Hanyang'
ARCHIVES = {
    'docs/archive/original-planning/企划书.pdf': '0afa1d329d9333c09c8b50e83ae4308da68680474e1a4446d2151945d44cdab4',
    'docs/archive/original-planning/企划书六周规划总结.md': '0aae8e6688092582329403ec8557791f0bac948a2409e978ce14891df898f5d4',
}
AUTHORITIES = {
    'gdd/design/gdd/00_游戏企划书_主文档.md': ['ADR-0015', '三神可共存'],
    'gdd/design/gdd/02_神明赐福系统.md': ['先随机一位神明', '三位神明赐福可同时持有', '1.5'],
    'gdd/production/Demo必做清单.md': ['M-07', '18条', '先神明后同神三选一'],
    'gdd/design/art/像素美术与UI风格圣经.md': [],
    'docs/current-baseline.md': ['6000.6.2f1', '种子房图首片'],
    'docs/handoffs/DEVELOPMENT.md': ['2026-10-01'],
    'docs/handoffs/2026-10-05至2026-10-11-协作交接清单.md': [],
    'docs/development/房图与赐福接口.md': ['三位神明', '1.5'],
    'docs/decisions/ADR-0015-blessing-reward-selection.md': [],
    'docs/archive/original-planning/README.md': ['历史', '不是现行'],
    'docs/README.md': ['archive/original-planning/README.md', 'handoffs/DEVELOPMENT.md'],
    'gdd/开发文档_最终版.md': ['2026-10-01', '种子房图首片'],
}
GENERATED = {'library', 'temp', 'logs', 'usersettings', 'obj', 'build', 'builds',
             'profilercaptures', '.codex', '.kitwright'}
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
        if path.startswith('Assets/') and not path.endswith('.meta'):
            if path + '.meta' not in candidates:
                errors.append(f'Unity asset .meta not included: {path}')
        if path.startswith('Assets/') and path.endswith('.meta'):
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
        for archive in ARCHIVES:
            if full.name == Path(archive).name and path != archive:
                errors.append(f'Archived document copied outside archive: {path}')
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
            if relative in ARCHIVES and not path.startswith('docs/archive/'):
                errors.append(f'Current document points to historical original: {path} -> {target}')
    for path, digest in ARCHIVES.items():
        full = ROOT / path
        if path not in candidates or not full.is_file():
            errors.append(f'Historical original missing: {path}')
        else:
            original_bytes = (subprocess.check_output(['git', '-C', str(ROOT), 'show', ':' + path])
                              if tracked_only else full.read_bytes())
            if hashlib.sha256(original_bytes).hexdigest() != digest:
                errors.append(f'Historical original overwritten: {path}')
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
            'archive_originals_verified': len(ARCHIVES), 'errors': errors}

if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--tracked-only', action='store_true', help='Check only indexed/committed files (CI mode).')
    report = check(parser.parse_args().tracked_only)
    print(json.dumps(report, ensure_ascii=False, indent=2))
    sys.exit(0 if report['ok'] else 1)
