"""Shared PixelFX production helpers; retired trial and backup export entry points removed."""
from pathlib import Path

import argparse, hashlib, json, math

import shutil

from PIL import Image, ImageDraw, ImageChops, ImageEnhance, ImageFilter

ROOT = Path(__file__).resolve().parents[1]

RES = ROOT / 'Assets/_Project/Resources'

UPSTREAM = '5294518ce7c72e48b6100a744596e0acf57f2826'

URL = 'https://github.com/patch-gg/pixelfx'

NEAREST = Image.Resampling.NEAREST

def read(p): return json.loads(p.read_text(encoding='utf-8-sig'))

def write(p, data): p.write_text(json.dumps(data, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')

class Library:

    def __init__(self, folder):

        self.index = read(folder/'index.json')

        self.frames = {}

        self.bounds = {}

        self.focus_bounds = {}

        for name,s in self.index.items():

            sheet = Image.open(folder/(name+'.png')).convert('RGBA')

            frames=[]; box=None

            for i in range(s['count']):

                x=i%s['columns']*s['width']; y=i//s['columns']*s['height']

                f=sheet.crop((x,y,x+s['width'],y+s['height']))

                frames.append(f)

                b=f.getchannel('A').point(lambda a:255 if a>=48 else 0).getbbox()

                if b: box=b if box is None else (min(box[0],b[0]),min(box[1],b[1]),max(box[2],b[2]),max(box[3],b[3]))

            self.frames[name]=frames

            self.bounds[name]=box or (0,0,s['width'],s['height'])

            focus=None

            for f in frames[:5]:

                b=f.getchannel('A').point(lambda a:255 if a>=150 else 0).getbbox()

                if b: focus=b if focus is None else (min(focus[0],b[0]),min(focus[1],b[1]),max(focus[2],b[2]),max(focus[3],b[3]))

            self.focus_bounds[name]=focus or self.bounds[name]



    def sample(self, name, u, box=None, loop=False):

        frames=self.frames[name]; s=self.index[name]

        # Skip the empty t=0 release frame; the game already supplies the windup.

        active=[i for i,f in enumerate(frames) if f.getchannel('A').getextrema()[1]>32]

        first,last=(active[0],active[-1]) if active else (0,len(frames)-1)

        i=int(first+max(0,min(.999,u))*(last-first))

        return frames[i].crop(box or self.bounds[name])



    def fit(self, name, u, size, extent=None, angle=0, flip=False, loop=False, focus=False):

        w,h=size; f=self.sample(name,u,box=self.focus_bounds[name] if focus else None,loop=loop)

        if flip: f=f.transpose(Image.Transpose.FLIP_TOP_BOTTOM)

        if angle: f=f.rotate(angle,resample=NEAREST,expand=True)

        ew,eh=extent or (w-12,h-12)

        k=min(ew/f.width,eh/f.height)

        f=f.resize((max(1,round(f.width*k)),max(1,round(f.height*k))),NEAREST)

        out=Image.new('RGBA',(w,h)); out.alpha_composite(f,((w-f.width)//2,(h-f.height)//2))

        return out
