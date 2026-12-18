"""Render the original 16-bar loop '微流' at 80 bpm. No external samples."""
from pathlib import Path
import wave
import numpy as np

rate = 44100
beat = .75
length = 64 * beat
n = round(rate * length)
mix = np.zeros((n, 2))
rng = np.random.default_rng(147)
tau = np.pi * 2

def note(start, midi, voice, gain, pan=0):
    duration = dict(pad=6.0, bass=3.8, bell=3.8, drop=1.9)[voice]
    t = np.arange(round(duration * rate)) / rate
    f = 440 * 2 ** ((midi - 69) / 12)
    phase = tau * f * t
    if voice == 'pad':
        env = np.sin(np.pi * t / duration) ** 2
        y = env * (.55*np.sin(phase) + .26*np.sin(phase*1.002 + .8) +
                   .28*np.sin(phase*.997 - .6) + .11*np.sin(phase*2.001))
    elif voice == 'bass':
        env = (1 - np.exp(-8*t)) * np.exp(-.57*t)
        y = env * (np.sin(phase) + .16*np.sin(phase*2))
    else:
        env = (1 - np.exp(-100*t)) * np.exp((-1.42 if voice == 'bell' else -3.7)*t)
        y = env * (np.sin(phase + .42*np.sin(2*phase)*np.exp(-6*t)) +
                   .19*np.sin(2.001*phase)*np.exp(-2*t) + .085*np.sin(3.02*phase)*np.exp(-5*t))
    y *= gain * np.minimum(1, (duration-t)/.26)**2
    idx = (round(start * beat * rate) + np.arange(len(t))) % n
    mix[idx] += y[:,None] * np.sqrt([.5 - .5*pan, .5 + .5*pan])

# Warm suspended chords and a five-note motif that changes with each answer.
chords = [
 (38,[54,57,61,64]),(37,[52,57,59,64]),(35,[50,54,57,61]),(31,[50,54,57,59]),
 (40,[52,55,59,62]),(42,[50,57,61,64]),(31,[50,54,59,62]),(33,[52,57,59,62]),
 (38,[54,57,61,64]),(33,[52,57,59,61]),(35,[50,54,57,61]),(42,[52,57,61,66]),
 (31,[50,54,57,59]),(40,[52,55,59,62]),(33,[52,57,59,62]),(33,[52,55,57,61])]
melody = [
 [(0,69),(1.5,73),(2,76)],[(.5,71),(2,69)],[(0,66),(1,69),(2.5,73)],[(.5,71)],
 [(0,67),(1.5,71),(2,74)],[(.5,69),(2,66)],[(0,62),(2,69)],[(1,71),(2.5,73)],
 [(0,74),(1.5,76),(2,78)],[(0,76),(1.5,73),(3,69)],[(.5,71),(2,73)],[(0,69),(2,66)],
 [(0,67),(1,69),(2.5,74)],[(.5,71),(2,67)],[(0,64),(1.5,69),(2,71)],[(.5,73)]]
for i,(bass,chord) in enumerate(chords):
    start = 4*i
    note(start,bass,'bass',.125)
    for j,m in enumerate(chord):
        note(start-1.45+.08*j,m,'pad',.078,[-.52,.32,.6,-.32][j])
    for j,(delay,m) in enumerate(melody[i]):
        note(start+delay,m,'bell',.115 * .82**j, .13*np.sin(i))
    for j,k in enumerate([0,2,1,3]):
        if i in (3,7,15) and j>1: break
        note(start+j+.51,chord[k]+12,'drop',rng.uniform(.016,.031),(-1)**j*.47)
# Circular stereo reflections include the previous phrase's decay at sample zero.
dry = mix.copy()
for secs,amount in [(.272,.092),(.5625,.143),(.81,.054),(1.125,.058),(1.68,.031)]:
    mix += np.roll(dry[:,::-1],round(secs*rate),axis=0)*amount
for idx in range(12):
    mix += np.roll(dry[:,::(-1 if idx%2 else 1)],round(rng.uniform(.036,.17)*rate),axis=0)*.018
mix *= .73 / np.max(np.abs(mix))
assert np.max(np.abs(mix[-1]-mix[0])) < .015
print('seconds',length,'peak dBFS',20*np.log10(np.max(np.abs(mix))),'rms dBFS',20*np.log10(np.mean(mix**2)**.5))
dest = Path(__file__).resolve().parents[1]/'Assets/Resources/VesselOverture.wav'
with wave.open(str(dest),'wb') as out:
    out.setparams((2,2,rate,n,'NONE',''))
    out.writeframes(np.rint(mix*32767).astype('<i2').tobytes())
