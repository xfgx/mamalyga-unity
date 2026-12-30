#!/usr/bin/env python3
"""Все звуки и музыка «Мамалыги» синтезируются здесь (сторонних сэмплов нет). usage: make_audio.py <outdir>  (numpy, scipy, ffmpeg)"""
import sys, os, subprocess, numpy as np
from scipy.signal import butter, sosfilt
from scipy.io import wavfile
SR = 44100; out = sys.argv[1]; os.makedirs(out, exist_ok=True); rng = np.random.default_rng(7)
T = lambda d: np.arange(int(SR * d)) / SR
def env(t, a, d): return np.minimum(t / a, 1) * np.exp(-np.maximum(t - a, 0) / d)
def bp(x, lo, hi): return sosfilt(butter(2, [lo, hi], "band", fs=SR, output="sos"), x)
def lp(x, f): return sosfilt(butter(2, f, "low", fs=SR, output="sos"), x)
def hp(x, f): return sosfilt(butter(2, f, "high", fs=SR, output="sos"), x)
def ph(f): return 2 * np.pi * np.cumsum(f) / SR
noise = lambda t: rng.standard_normal(len(t))
mid = lambda m: 440 * 2 ** ((m - 69) / 12)
def mix(*parts):
    L = max(int(o * SR) + len(x) for o, x in parts); y = np.zeros(L)
    for o, x in parts: i = int(o * SR); y[i:i + len(x)] += x
    return y
def bell(m, d=.5, a=1):
    t = T(d); f = mid(m); return a * env(t, .002, d * .28) * (np.sin(2 * np.pi * f * t + 1.2 * np.exp(-t * 18) * np.sin(2 * np.pi * 3.01 * f * t)) + .25 * np.sin(4 * np.pi * f * t) * np.exp(-t * 12))
def marimba(m, d=.35, a=1):
    t = T(d); f = mid(m); return a * (env(t, .002, .11) * np.sin(2 * np.pi * f * t) + .35 * env(t, .001, .03) * np.sin(2 * np.pi * 3.9 * f * t) + .08 * env(t, .001, .008) * noise(t))
def brass(m, d, a=1):
    t = T(d); f = mid(m) * (1 + .004 * np.sin(2 * np.pi * 5.5 * t)); s = sum(np.sin(k * ph(f)) / k for k in range(1, 9))
    return a * .5 * np.minimum(t / .03, 1) * np.minimum((d - t) / .06, 1).clip(0) * lp(s, 2600)
def save(name, x, peak=.85, q=4):
    x = x / (np.abs(x).max() + 1e-9) * peak; k = min(len(x), 200); x[-k:] *= np.linspace(1, 0, k)
    p = f"{out}/{name}.wav"; wavfile.write(p, SR, (x * 32767).astype(np.int16))
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", p, "-c:a", "libvorbis", "-q:a", str(q), f"{out}/{name}.ogg"], check=True); os.remove(p)

t = T(.12); save("pop", env(t, .002, .03) * np.sin(ph(380 + 900 * np.exp(-t * 55) * 0 + 700 * t / .12)))
save("coin", mix((0, bell(84, .28, .8)), (.045, bell(91, .32, 1))))
save("good", mix(*[(i * .055, bell(m, .55, .8)) for i, m in enumerate((72, 76, 79, 84, 88))]))
save("bad", mix(*[(i * .11, brass(m, .16, 1)) for i, m in enumerate((58, 54, 50))]))
t = T(.38); e = np.sin(np.pi * t / .38) ** 2; n0 = noise(t); save("whoosh", e * (bp(n0, 300, 900) * (1 - t / .38) + bp(n0, 900, 3200) * (t / .38)))
t = T(.5); save("boing", env(t, .004, .16) * np.sin(ph(170 + 190 * t / .5 + 60 * np.sin(2 * np.pi * 17 * t) * np.exp(-t * 5))))
t = T(.28); save("thud", env(t, .002, .06) * np.sin(ph(60 + 130 * np.exp(-t * 34))) + .25 * env(t, .001, .02) * lp(noise(t), 1200))
t = T(.24); save("punch", env(t, .001, .05) * np.sin(ph(80 + 260 * np.exp(-t * 48))) + .9 * env(t, .001, .025) * bp(noise(t), 700, 3500))
t = T(.13); save("beep", np.minimum(t / .004, 1) * np.minimum((.13 - t) / .01, 1).clip(0) * np.sign(np.sin(2 * np.pi * 1480 * t)) * .4 + .6 * np.sin(2 * np.pi * 1480 * t) * np.minimum((.13 - t) / .01, 1).clip(0))
t = T(.3); save("error", np.minimum((.3 - t) / .02, 1).clip(0) * lp(np.sign(np.sin(2 * np.pi * 148 * t)) + np.sign(np.sin(2 * np.pi * 157 * t)), 1800), .7)
t = T(.05); save("tap", env(t, .001, .009) * np.sin(2 * np.pi * 900 * t), .6)
save("notif", mix((0, bell(88, .3)), (.11, bell(83, .45))))
t = T(1.1); save("cannon", env(t, .002, .22) * np.sin(ph(38 + 150 * np.exp(-t * 16))) * 1.3 + env(t, .001, .16) * lp(noise(t), 1500) + .3 * env(t, .01, .4) * lp(noise(t), 400))
save("win", mix((0, brass(67, .13)), (.14, brass(67, .13)), (.28, brass(67, .13)), (.42, brass(72, .34)), (.42, brass(76, .34, .7)), (.78, brass(70, .2)), (.78, brass(74, .2, .7)), (1.0, brass(72, .8)), (1.0, brass(76, .8, .8)), (1.0, brass(79, .8, .7)), *[(1.0 + i * .06, bell(m, .5, .5)) for i, m in enumerate((84, 88, 91, 96))]))
def tromb(m, d, sl):
    t = T(d); f = mid(m) * 2 ** (sl * t / d / 12) * (1 + .012 * np.sin(2 * np.pi * 6 * t) * (t > .15)); s = sum(np.sin(k * ph(f)) / k for k in range(1, 8)); return np.minimum(t / .03, 1) * np.minimum((d - t) / .05, 1).clip(0) * lp(s, 1500)
save("fail", mix((0, tromb(58, .3, 0)), (.32, tromb(57, .3, 0)), (.64, tromb(56, .3, 0)), (.96, tromb(55, .95, -1.2))))
t = T(.16); save("gulp", env(t, .012, .05) * np.sin(ph(150 + 260 * (t / .16) ** 2)))
t = T(.5); save("crack", sum(env(np.maximum(t - o, 0), .001, .02) * (t >= o) * hp(noise(t), 1800) for o in (0, .03, .07, .15, .21, .3)) + .4 * env(t, .001, .1) * bp(noise(t), 2500, 7000))
t = T(.9); save("coo", (np.exp(-((t - .15) / .07) ** 2) * .7 + np.exp(-((t - .45) / .16) ** 2)) * np.sin(ph(430 + 60 * np.exp(-((t - .4) / .12) ** 2) + 22 * np.sin(2 * np.pi * 27 * t))))
t = T(1.4); save("roll", (.45 + .55 * t / 1.4) * sum(env(np.maximum(t - k * .045, 0), .001, .03) * (t >= k * .045) for k in range(31)) * bp(noise(t), 180, 3800))
t = T(.6); save("horn", np.minimum(t / .01, 1) * np.minimum((.6 - t) / .04, 1).clip(0) * ((t < .18) | (t > .26)) * lp(sum(np.sign(np.sin(2 * np.pi * f * t)) for f in (392, 494)), 2600), .7)
# голос комментатора: шесть слогов с формантами — «бу-бу-бу»
for i, (f1, f2) in enumerate(((730, 1090), (570, 840), (300, 870), (530, 1840), (270, 2290), (640, 1190))):
    t = T(.095); src = np.sign(np.sin(ph(128 + 10 * np.sin(2 * np.pi * 6 * t) - 60 * t))) + .1 * noise(t)
    save(f"voice{i}", np.minimum(t / .012, 1) * np.minimum((.095 - t) / .03, 1).clip(0) * (bp(src, f1 * .82, f1 * 1.2) + .6 * bp(src, f2 * .88, f2 * 1.13) + .15 * lp(src, 300)), .7)

# музыка: 120 BPM, 16 тактов, прыгучая маримба + бас + бочка; бит используется игрой (город качается в такт)
B = .5; bars = 16; L = int(SR * B * 4 * bars); y = np.zeros(L + SR); y2 = np.zeros(L + SR)
def add(buf, beat, x, a=1.0): i = int(beat * B * SR); buf[i:i + len(x)] += a * x
t = T(.3); kick = env(t, .002, .09) * np.sin(ph(48 + 120 * np.exp(-t * 38)))
t = T(.16); clap = sum(env(np.maximum(t - o, 0), .001, .03) * (t >= o) for o in (0, .011, .022)) * bp(noise(t), 900, 3800)
t = T(.05); hat = env(t, .001, .012) * hp(noise(t), 7000)
def bass(m, d=.24):
    t = T(d); f = mid(m); return env(t, .005, .12) * lp(np.sin(2 * np.pi * f * t) + .5 * np.sign(np.sin(2 * np.pi * f * t)), 700)
chords = [(60, 64, 67), (67, 71, 74), (69, 72, 76), (65, 69, 72)]; roots = [36, 43, 45, 41]
mel = {0: [(0, 79), (.5, 76), (1.5, 79), (2, 84), (3, 83), (3.5, 79)], 1: [(0, 74), (.5, 79), (1.5, 74), (2, 83), (3, 81), (3.5, 79)],
       2: [(0, 76), (.5, 81), (1.5, 76), (2, 84), (2.5, 83), (3, 81), (3.5, 76)], 3: [(0, 77), (.5, 81), (1, 84), (2, 81), (3, 79), (3.5, 77)]}
for bar in range(bars):
    c, b0, sec = bar % 4, bar * 4, bar // 4
    for q in range(4):
        add(y2, b0 + q, kick, .95); add(y, b0 + q + .5, hat, .16); add(y, b0 + q + .25, hat, .06); add(y, b0 + q + .75, hat, .08)
        if q % 2 and sec > 0: add(y, b0 + q, clap, .17)
        add(y, b0 + q + .5, bass(roots[c] + (12 if q == 3 else 0)), .55)
        for m in chords[c]: add(y, b0 + q + .5, marimba(m, .22), .15)
    if sec != 2:
        for (o, m) in mel[c]: add(y, b0 + o, marimba(m), .34)
    if sec >= 2:
        for k in range(8): add(y, b0 + k * .5, bell(chords[c][k % 3] + 24, .3), .07 if sec == 2 else .045)
    if sec == 3 and c == 3:
        for k in range(8): add(y, b0 + 2 + k * .25, clap, .05 + .02 * k)
m = y + y2; m[:SR] += m[L:L + SR]; m = np.tanh(m[:L] * 1.1); save("music", m, .8, 3)
print(sorted((f, os.path.getsize(f"{out}/{f}")) for f in os.listdir(out)))
