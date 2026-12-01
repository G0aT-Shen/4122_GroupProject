"""Verify local UPM dependencies resolve entirely inside the candidate checkout."""
import argparse
import hashlib
import json
import re
from pathlib import Path


def check(root):
    manifest = json.loads((root / 'Packages/manifest.json').read_text(encoding='utf-8-sig'))
    lock = json.loads((root / 'Packages/packages-lock.json').read_text(encoding='utf-8-sig'))
    packages, errors = [], []
    for name, location in manifest['dependencies'].items():
        if not location.startswith('file:'):
            continue
        relative = location[5:]
        path = (root / 'Packages' / relative).resolve()
        if Path(relative).is_absolute() or ':' in relative or not path.is_relative_to(root.resolve()):
            errors.append(f'{name}: local dependency leaves checkout')
            continue
        try:
            spec = json.loads((path / 'package.json').read_text(encoding='utf-8-sig'))
            if spec['name'] != name:
                errors.append(f'{name}: package identity mismatch')
            entry = lock['dependencies'].get(name, {})
            if entry.get('source') != 'local' or entry.get('version') != location:
                errors.append(f'{name}: lockfile does not match local package')
            packages.append({'name': name, 'version': spec['version'], 'path': path.relative_to(root).as_posix()})
        except (OSError, KeyError, ValueError) as error:
            errors.append(f'{name}: {error}')
    provenance = json.loads((root / 'Vendor/tool-package-provenance.json').read_text(encoding='utf-8'))
    for package in provenance['packages']:
        for entry in package['sourceFiles']:
            path = root / 'Vendor' / package['name'] / entry['path']
            if not path.is_file():
                errors.append(f'{path.relative_to(root).as_posix()}: missing vendored package source')
    pinned = json.loads((root / 'Vendor/nuget-tool-dependencies.json').read_text(encoding='utf-8'))
    dll_count = 0
    for package in pinned['packages']:
        for entry in package['dlls']:
            path = root / entry['path']
            if not path.is_file() or hashlib.sha256(path.read_bytes()).hexdigest() != entry['sha256']:
                errors.append(f"{entry['path']}: missing or changed pinned editor dependency")
                continue
            dll_count += 1
            meta = path.with_suffix('.dll.meta')
            if not meta.is_file():
                errors.append(f"{entry['path']}: missing importer policy")
                continue
            platforms = re.findall(r'^    ([^\n]+):\n      enabled: ([01])', meta.read_text(encoding='utf-8'), re.M)
            if not platforms or any(name != 'Editor' and enabled == '1' for name, enabled in platforms):
                errors.append(f"{entry['path']}: tool dependency can ship in a player")
        for notice in package['notices']:
            if not (root / notice).is_file():
                errors.append(f'{notice}: missing third-party notice')
    return {'ok': not errors, 'packages': packages, 'pinnedToolDlls': dll_count, 'errors': errors}


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--root', type=Path, default=Path(__file__).resolve().parents[1])
    report = check(parser.parse_args().root.resolve())
    print(json.dumps(report, ensure_ascii=False, indent=2))
    raise SystemExit(0 if report['ok'] else 1)
