"""Retarget CC0 Hormelz motion onto CA01 and normalize Kenney masks; no external executable is imported."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
import io
import json
import math
import shutil
import zipfile
from retarget_ca01_motion import build as retarget_ca01

ROOT = Path(__file__).resolve().parents[1]
VENDOR = ROOT / 'Vendor/FreeVisuals'
OUT = ROOT / 'Assets/_Project/Resources/FreeVisuals'
SOURCES = {
    'character': 'https://hormelz.itch.io/8-directional-melee-character',
    'vfx': 'https://kenney.nl/assets/particle-pack',
}

def open_zip(name):
    return zipfile.ZipFile(VENDOR / name)


def sheet(frames, path):
    width, height = frames[0].size
    columns = min(16, len(frames))
    rows = math.ceil(len(frames) / columns)
    atlas = Image.new('RGBA', (columns * width, rows * height))
    for i, frame in enumerate(frames):
        atlas.alpha_composite(frame, ((i % columns) * width, (i // columns) * height))
    path.parent.mkdir(parents=True, exist_ok=True)
    atlas.save(path)
    return columns


def effects():
    with open_zip('kenney_particle-pack.zip') as source:
        def mask(name):
            image = Image.open(io.BytesIO(source.read(f'PNG (Transparent)/{name}.png'))).convert('RGBA')
            # Quantized alpha removes the soft full-resolution halo; no bloom is used.
            alpha = image.getchannel('A').resize((96, 96), Image.Resampling.BOX)
            alpha = alpha.point(lambda a: 0 if a < 18 else min(255, round(a * 2.2 / 51) * 51))
            if name in ('slash_03', 'spark_02', 'circle_02', 'magic_01'):
                alpha = alpha.filter(ImageFilter.MaxFilter(3))
            image = Image.new('RGBA', (96, 96), 'white')
            image.putalpha(alpha)
            return image
        masks = {n: mask(n) for n in ('slash_03', 'spark_02', 'circle_02', 'magic_01', 'twirl_02', 'fire_01', 'smoke_01', 'dirt_01', 'star_04')}
        colors = {'sun': (237, 182, 82), 'night': (137, 191, 193), 'maw': (160, 113, 186), 'neutral': (240, 219, 166)}
        specs = {
            'slash': ('slash_03', 'neutral', 8), 'impact': ('spark_02', 'neutral', 8),
            'skill': ('circle_02', 'neutral', 12), 'dust': ('dirt_01', 'night', 10),
            'sun': ('fire_01', 'sun', 12), 'night': ('magic_01', 'night', 12), 'maw': ('twirl_02', 'maw', 12),
            'burn': ('fire_01', 'sun', 12), 'shield': ('circle_02', 'neutral', 12),
            'stealth': ('smoke_01', 'night', 12), 'lifesteal': ('twirl_02', 'maw', 12),
            'sacrifice': ('magic_01', 'maw', 12), 'reveal': ('star_04', 'sun', 12), 'heal': ('circle_02', 'night', 12),
            'sun_shield': ('circle_02', 'sun', 12), 'night_shield': ('circle_02', 'night', 12),
            'maw_shield': ('circle_02', 'maw', 12), 'maw_heal': ('circle_02', 'maw', 12),
        }
        clips = []
        for name, (mask_name, family, count) in specs.items():
            frames = []
            for i in range(count):
                t = i / (count - 1)
                rgba = colors[family]
                image = Image.new('RGBA', (96, 96), rgba)
                image.putalpha(masks[mask_name].getchannel('A'))
                if name in ('slash', 'maw', 'lifesteal'):
                    image = image.rotate((t - .5) * (55 if name == 'slash' else -160), Image.Resampling.NEAREST)
                size = round(96 * (.55 + .40 * math.sin(t * math.pi / 2)))
                if name == 'lifesteal':
                    size = round(96 * (1 - t * .65))
                image = image.resize((size, size), Image.Resampling.NEAREST)
                frame = Image.new('RGBA', (96, 96))
                frame.alpha_composite(image, ((96-size)//2, (96-size)//2))
                if name in ('sun', 'night', 'maw', 'skill', 'sacrifice'):
                    sigil = masks['circle_02' if family != 'night' else 'magic_01'].copy()
                    sigil.putalpha(sigil.getchannel('A').point(lambda a: round(a * .42)))
                    sigil_rgb = Image.new('RGBA', (96, 96), rgba)
                    sigil_rgb.putalpha(sigil.getchannel('A'))
                    frame.alpha_composite(sigil_rgb)
                # Gradual envelope; no cycling brightness or white full-screen flash.
                opacity = min(1, (t + .2) * 5) * (1 - .75 * max(0, (t - .55) / .45))
                frame.putalpha(frame.getchannel('A').point(lambda a: round(a * opacity)))
                frames.append(frame)
            columns = sheet(frames, OUT / 'VFX' / f'{name}.png')
            clips.append(dict(name=name, resource=f'FreeVisuals/VFX/{name}', source=mask_name,
                              count=count, columns=columns, width=96, height=96, pivotX=.5, pivotY=.5, fps=20, loop=False))
        (OUT / 'vfx.json').write_text(json.dumps(dict(ppu=48, clips=clips, sources=SOURCES), indent=2), encoding='utf-8')
        (OUT / 'Kenney-License.txt').write_bytes(source.read('License.txt'))
    return clips

def blessing_manifest():
    catalog = json.loads((ROOT / 'Assets/_Project/Resources/Week3Blessings.json').read_text(encoding='utf-8-sig'))['blessings']
    mapping = {
        'BurnOnAttack': ('burn', 'hit'), 'BurnKillSplash': ('sun', 'kill'), 'LowHealthBurn': ('burn', 'low-health-hit'),
        'RevealAndRecover': ('reveal', 'activate'), 'ShieldOnHurt': ('sun_shield', 'hurt'), 'HighSanAttack': ('sun', 'empowered-hit'),
        'CriticalChance': ('night', 'critical-hit'), 'CriticalAfterDash': ('night', 'critical-after-dash'),
        'PreventRoomDeath': ('stealth', 'prevent-death'), 'OutOfCombatStealth': ('stealth', 'stealth-enter'),
        'DefenseAfterDash': ('night_shield', 'dash'), 'BackCriticalDamage': ('night', 'back-critical-hit'),
        'LifeSteal': ('lifesteal', 'lifesteal'), 'RoomAttackSacrifice': ('sacrifice', 'activate'),
        'LowSanAttack': ('maw', 'empowered-hit'), 'RecoveryEveryFiveKills': ('maw_heal', 'five-kills'),
        'LowHealthShield': ('maw_shield', 'low-health'), 'RepeatedTargetAttack': ('maw', 'fourth-hit'),
    }
    family = {'KindledSun': 'sun', 'MutedNight': 'night', 'DevouringMaw': 'maw'}
    entries = [dict(id=c['id'], name=c['name'], god=c['god'], effectType=c['effectType'],
                    resource=mapping[c['effectType']][0], hook=mapping[c['effectType']][1], acquisition=family[c['god']],
                    gameplayImplemented=c['effectType'] != 'RevealAndRecover', presentationPrepared=True,
                    triggerConnected=True,
                    gameplayStatus='room recovery + explicit fog/hidden-target hook; current art has no separate fog layer'
                    if c['effectType'] == 'RevealAndRecover' else 'description-based combat trigger connected') for c in catalog]
    (OUT / 'blessing-vfx.json').write_text(json.dumps(dict(entries=entries), ensure_ascii=False, indent=2), encoding='utf-8')

def preview():
    out = Image.new('RGB', (1056, 620), (22, 30, 40))
    draw = ImageDraw.Draw(out)
    for row, name in enumerate(('sun', 'night', 'maw', 'slash', 'impact')):
        image = Image.open(OUT / 'VFX' / f'{name}.png')
        draw.text((8, row * 120 + 44), name.upper(), fill=(217, 215, 200))
        for col, index in enumerate((1, 3, 5, 7, 9)):
            count = 8 if name in ('slash', 'impact') else 12
            index = min(index, count - 1)
            frame = image.crop((index * 96, 0, (index+1)*96, 96)).resize((112,112), Image.Resampling.NEAREST)
            out.paste(frame, (100 + col * 184, row * 120), frame)
    (ROOT / 'docs/evidence/screenshots').mkdir(parents=True, exist_ok=True)
    out.save(ROOT / 'docs/evidence/screenshots/free-vfx-families.png')

def main():
    VENDOR.mkdir(parents=True, exist_ok=True)
    for source, target in [('MeleeCharacter.zip', 'hormelz_melee-character.zip'), ('kenney_particle-pack.zip', 'kenney_particle-pack.zip')]:
        path = VENDOR / target
        if not path.exists():
            shutil.copyfile(Path('C:/Users/Lenovo/Downloads') / source, path)
    OUT.mkdir(parents=True, exist_ok=True)
    clips = retarget_ca01()
    vfx = effects()
    blessing_manifest()
    preview()
    print(json.dumps(dict(ca01Clips=len(clips), ca01Frames=sum(c['count'] for c in clips),
                          effectClips=len(vfx), effectFrames=sum(c['count'] for c in vfx), blessings=18)))

if __name__ == '__main__':
    main()
