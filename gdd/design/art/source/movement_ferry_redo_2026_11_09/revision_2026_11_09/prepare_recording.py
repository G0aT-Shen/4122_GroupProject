"""Stage saved final recording templates; do not regenerate earlier boundary behavior."""
from pathlib import Path
root=Path.cwd();rev=Path(__file__).resolve().parent;tools=rev.parent/'tools'
evidence=root/'docs/evidence/current/movement-ferry-revision-2026-11-09';evidence.mkdir(exist_ok=True)
scratch=root/'Temp/CSharpConsole/AgentScratch';scratch.mkdir(parents=True,exist_ok=True)
templates=rev/'recording-templates'
if not templates.is_dir():raise SystemExit('Final recording templates are not saved yet; finish delivery first.')
for source in templates.glob('*.cs.txt'):
    (scratch/source.name.removesuffix('.txt')).write_text(source.read_text(encoding='utf-8'),encoding='utf-8')
print('Staged final templates only. Completed evidence is protected; choose a fresh output directory for another recording.')
print(evidence)
