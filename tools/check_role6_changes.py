"""Read-only checks of role 6 source assets; no Git calls or Unity dependency."""
import json
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
NEW_ASSETS = [
    'Runtime/Presentation/BlessingUiBinding.cs', 'Runtime/Presentation/PresentationSettings.cs',
    'Runtime/Presentation/SanFeedbackModel.cs', 'Runtime/Presentation/CampaignAudio.cs',
    'Runtime/Presentation/CampaignHudController.cs', 'Editor/Role6AssetAudit.cs',
    'Resources/UI/CampaignHud.uxml', 'Resources/UI/CampaignHud.uss', 'Resources/UI/CampaignTheme.tss',
    'Tests/EditMode/BlessingUiBindingTests.cs', 'Tests/EditMode/BlessingPoolExhaustionTests.cs',
    'Tests/EditMode/SanFeedbackTests.cs', 'Tests/EditMode/CampaignHudAssetTests.cs',
    'Tests/PlayMode/CampaignUiPlayModeTests.cs', 'Tests/PlayMode/BlessingCombatRuntimePlayModeTests.cs',
]


def check():
    errors = []
    guids = set()
    for relative in NEW_ASSETS:
        path = ROOT / 'Assets/_Project' / relative
        if not path.is_file():
            errors.append(f'Missing asset: {relative}')
            continue
        meta = Path(str(path) + '.meta')
        if not meta.is_file():
            errors.append(f'Missing .meta: {relative}')
            continue
        match = re.search(r'^guid: ([0-9a-f]{32})$', meta.read_text(), re.M)
        if not match or match[1] in guids:
            errors.append(f'Invalid/duplicate new GUID: {relative}')
        else:
            guids.add(match[1])
    directory = ROOT / 'Assets/_Project/Resources/UI'
    tree = ET.parse(directory / 'CampaignHud.uxml')
    names = [element.attrib['name'] for element in tree.iter() if 'name' in element.attrib]
    if len(names) != len(set(names)):
        errors.append('Duplicate UXML binding names')
    controller = (ROOT / 'Assets/_Project/Runtime/Presentation/CampaignHudController.cs').read_text(encoding='utf-8-sig')
    bindings = set(re.findall(r'\.Q(?:<[^>]+>)?\("([^"]+)"\)', controller))
    errors.extend(f'Missing UXML binding: {name}' for name in sorted(bindings - set(names)))
    for path in [ROOT / 'Assets/_Project' / relative for relative in NEW_ASSETS]:
        text = path.read_text(encoding='utf-8-sig')
        if re.search(r'^(<<<<<<< |=======|>>>>>>> )', text, re.M):
            errors.append(f'Conflict marker: {path.relative_to(ROOT)}')
    return {'ok': not errors, 'new_assets': len(NEW_ASSETS), 'unique_new_guids': len(guids),
            'uxml_bindings': len(bindings), 'scope': 'Source/assets only. Not Unity compilation, import, play mode or visual QA.', 'errors': errors}


if __name__ == '__main__':
    result = check()
    print(json.dumps(result, ensure_ascii=False, indent=2))
    sys.exit(0 if result['ok'] else 1)
