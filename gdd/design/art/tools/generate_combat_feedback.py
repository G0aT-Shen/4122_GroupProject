"""Synthesized combat SFX used by the current combat profile; no external assets."""
from pathlib import Path
import math,random,wave,struct
ROOT=Path(__file__).resolve().parents[4]
OUT=ROOT/'Assets/_Project/Art/CombatEffects'
OUT.mkdir(parents=True,exist_ok=True)
rng=random.Random(4122)
def sound(name,duration,kind):
    rate=22050;data=[]
    noise=0
    for i in range(int(rate*duration)):
        t=i/rate; u=t/duration
        noise=noise*.65+rng.uniform(-1,1)*.35
        if kind=='swing': val=noise*math.sin(math.pi*u)**2*.5
        elif kind=='dash': val=noise*(1-u)**2*.45
        elif kind=='hit': val=(noise*.6+math.sin(2*math.pi*(130*t-90*t*t))*.4)*math.exp(-u*7)*.65
        else: val=(noise*.45+math.sin(2*math.pi*(95*t-40*t*t))*.55)*math.exp(-u*6)*.65
        val*=min(1,t/.004)
        data.append(struct.pack('<h',int(max(-.8,min(.8,val))*32767)))
    with wave.open(str(OUT/(name+'.wav')),'wb') as f:
        f.setnchannels(1);f.setsampwidth(2);f.setframerate(rate);f.writeframes(b''.join(data))
sound('sfx_cane_swing',.16,'swing')
sound('sfx_cane_impact',.17,'hit')
sound('sfx_dash',.2,'dash')
sound('sfx_brass_breaker',.32,'skill')
print(OUT)
