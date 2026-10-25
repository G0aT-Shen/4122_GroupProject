"""Retain the approved Night A room recipe (2026-10-20), with no dry EQ or pitch shift.

Source: docs/evidence/current/deity-voice-integration-2026-10-21/parameters/finish_night_samples.py
"""
import math
import numpy as np
from scipy.signal import butter,sosfilt,fftconvolve

def impulse(rate=24000):
    rt60=.60;length=math.ceil((rt60+.080)*rate)
    result=np.zeros(length,dtype=np.float64)
    for delay,gain in ((.027,.48),(.043,.28),(.073,.16)):result[round(delay*rate)]+=gain
    onset=round(.050*rate);time=np.arange(length-onset)/rate
    band=butter(2,[350,6500],btype='bandpass',fs=rate,output='sos')
    diffuse=sosfilt(band,np.random.default_rng(4122400).standard_normal(len(time)))
    diffuse*=np.exp(-math.log(1000)*time/rt60)*np.minimum(time/.018,1)
    fade=round(.030*rate);diffuse[-fade:]*=np.linspace(1,0,fade)
    diffuse*=.34/max(float(np.linalg.norm(diffuse)),1e-12)
    result[onset:]+=diffuse;result=sosfilt(band,result);result[-fade:]*=np.linspace(1,0,fade)
    return result

def apply(dry,mask,rate):
    room=fftconvolve(dry,impulse(rate),mode='full')
    level=float(np.sqrt(np.mean(dry[mask]**2)))
    room_level=float(np.sqrt(np.mean(room[:len(dry)][mask]**2)))
    mixed=np.pad(dry,(0,len(room)-len(dry)))*.88+room*.12*level/max(room_level,1e-12)
    mixed_level=float(np.sqrt(np.mean(mixed[:len(dry)][mask]**2)))
    return mixed,mixed_level
