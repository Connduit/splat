"""Original Splat arrangements. Deterministic additive synthesis, no input samples.
Run from the project root with Python, NumPy and FFmpeg (libvorbis).
"""
from pathlib import Path
import numpy as np
import subprocess

rate=44100
tau=np.pi*2
rng=np.random.default_rng(836)
# tonic MIDI, beat, bass motion by bar, upper-register answer, voice
pieces={
    'menu': (38,.91,[0,0,5,3,0,-2,-5,0],[7,15,14,7,12,10,5,2],'bell'),
    'haven': (43,.76,[0,5,0,7,3,5,-2,0],[12,7,9,3,14,10,7,5],'lute'),
    'crypt': (36,1.12,[0,0,1,0,5,3,1,0],[12,7,1,10,3,1,7,0],'bell'),
    'woods': (41,.83,[0,7,5,0,3,-2,0,5],[7,10,5,9,3,12,7,2],'reed'),
    'depths': (33,.71,[0,0,3,1,0,-2,1,0],[7,6,0,12,3,1,7,6],'iron'),
    'ice': (40,1.04,[0,5,7,0,3,0,5,-2],[14,19,12,7,10,15,14,5],'glass'),
    'crown': (38,.84,[0,3,5,0,-2,3,7,5],[12,10,7,3,5,8,7,2],'horn'),
    'abyss': (35,.96,[0,6,1,0,-2,1,6,0],[13,6,12,1,10,6,5,1],'rift'),
    'combat': (38,.55,[0,0,5,3,0,1,3,-2],[7,3,10,5,12,7,1,3],'lute'),
    'pressure': (36,.46,[0,1,0,3,5,1,0,-2],[7,8,12,1,7,3,1,10],'iron'),
    'boss': (33,.53,[0,3,1,0,5,6,3,1],[7,12,15,8,5,3,7,1],'horn'),
    'pinnacle': (35,.43,[0,6,5,1,0,3,1,-2],[12,6,13,10,7,3,1,6],'rift'),
    'escape': (43,.84,[0,5,7,3,5,0,7,0],[7,12,14,15,10,7,5,12],'glass'),
    'defeat': (38,1.14,[0,0,-2,3,1,0,0,0],[10,7,3,5,1,0,-5,0],'reed')
}
def add(track,at,wave):
    start=round(at*rate)%len(track)
    n=min(len(wave),len(track)-start)
    track[start:start+n]+=wave[:n]
    if n<len(wave): track[:len(wave)-n]+=wave[n:]

def voice(track,at,seconds,hz,kind,volume):
    t=np.arange(round(seconds*rate))/rate
    angle=tau*hz*t
    env=np.minimum(1,t/.015)*np.minimum(1,(seconds-t)/.09)
    if kind in ('pad','horn','reed','rift'):
        phase=angle+.09*np.sin(tau*4.17*t)
        tone=np.sin(phase)+.36*np.sin(phase*2.003)+.16*np.sin(phase*3.001)
        if kind=='rift': tone+=.47*np.sin(phase*1.413)
        if kind=='horn': tone+=.27*np.sin(phase*4)
        if kind=='reed': tone+=.34*np.sin(phase*3)
        env*=np.sin(np.pi*t/seconds)**1.4
    elif kind=='drum':
        tone=np.sin(angle+10*(1-np.exp(-42*t)))+.28*np.sin(angle*1.51)
        env*=np.exp(-8*t)
    else:
        ratio={'bell':2.68,'glass':3.01,'lute':2,'iron':1.42}[kind]
        tone=np.sin(angle)+.48*np.sin(angle*ratio)*np.exp(-3*t)+.22*np.sin(angle*4.02)*np.exp(-6*t)
        env*=np.exp(-t*(4 if kind=='lute' else 1.9))
    add(track,at,volume*tone*env)

def write(group,name,x,peak):
    # Circular delays preserve continuity across loop boundaries.
    x=x+.26*np.roll(x,int(rate*.379))+.14*np.roll(x,int(rate*.703))
    x=x-np.mean(x)
    x=x*(peak/np.max(np.abs(x)))
    path=Path('Audio')/group/(name+'.ogg')
    subprocess.run(['ffmpeg','-loglevel','error','-y','-f','f32le','-ar',str(rate),'-ac','1','-i','-',
                    '-c:a','libvorbis','-q:a','6',str(path)],input=x.astype('<f4').tobytes(),check=True)
    decoded=np.frombuffer(subprocess.check_output(['ffmpeg','-loglevel','error','-i',str(path),'-f','f32le','-']),'<f4')
    print(name,len(decoded)/rate,np.max(abs(decoded)),abs(decoded[0]-decoded[-1]),flush=True)
    assert np.max(abs(decoded))<peak*1.35 and abs(decoded[0]-decoded[-1])<.012

for name,(key,beat,bass,answer,kind) in pieces.items():
    track=np.zeros(round(beat*32*rate))
    def note(pos,n,d,v,k):
        voice(track,pos*beat,d*beat,440*2**((key+n-69)/12),k,v)
    for bar,root in enumerate(bass):
        start=bar*4
        note(start-.8,root,6,.55,'pad')
        note(start+.12,root+7,4.8,.25,'pad')
        note(start+1.5,12+answer[bar],3.4,.51,kind)
        if bar%3!=0 and name!='defeat':
            note(start+3,answer[(bar+3)%8]+12,2.1,.3,'glass' if kind=='rift' else 'lute')
        if name in ('combat','pressure','boss','pinnacle','depths','crown'):
            for offset in ([0,1.5,2.5,3] if beat<.54 else [0,2.5]):
                voice(track,(start+offset)*beat,.72,56+offset*13,'drum',.87 if offset==0 else .47)
            note(start+.5,root+12,1.5,.45,'lute')
            note(start+2,root+19,1.7,.36,'iron')
    write('Music',name,track,.15)

# Sparse resonant events over slowly moving, pitched air. No broadband noise bed.
for z,name in enumerate(['crypt','woods','depths','ice','crown','abyss','haven']):
    track=np.zeros(rate*(19+z))
    low=[87,131,47,197,98,73,146][z]
    for i in range(9):
        voice(track,2.5*i,6,low*(1+(i%3)*.5),'rift' if z==5 else 'pad',.11)
    for j in range([7,15,18,7,12,9,22][z]):
        at=rng.uniform(0,len(track)/rate)
        pitch=rng.uniform(.86,1.12)
        hz=[810,1850,53,720,138,227,176][z]*pitch
        dur=[.43,.27,.52,1.3,.31,2.1,.16][z]
        kind=['glass','reed','drum','glass','iron','rift','drum'][z]
        voice(track,at,dur,hz,kind,.13 if z==1 else .28)
        if z in (0,1,5): voice(track,at+.18,dur,hz*1.03,kind,.09)
        if z in (2,6) and j%5==0: voice(track,at+.23,.63,435*pitch,'iron',.22)
    write('Ambience',name,track,.064)
