"""Retain the photographed variation while giving the old writing desk a soft sheen."""
from pathlib import Path
from PIL import Image

root = Path(__file__).resolve().parent
Image.open(root / 'roughness.jpg').convert('L').point(
    lambda value: round(162 + value * .25)
).save(root / 'roughness-desk.png')
