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

# --- вторая очередь звуков
t = T(1.0); f0 = 118 + 26 * np.sin(np.pi * np.minimum(t / .8, 1)) - 30 * np.maximum(t - .7, 0) / .3; save("moo", np.minimum(t / .12, 1) * np.minimum((1 - t) / .25, 1).clip(0) * lp(sum(np.sin(k * ph(f0)) / k ** .7 for k in range(1, 14)), 520 + 0 * t[0]), .8)
def bark(p): t = T(.16); return env(t, .008, .045) * (bp(np.sign(np.sin(ph(p + 210 * np.exp(-t * 26)))), 380, 1900) + .3 * bp(noise(t), 700, 2600))
save("bark", mix((0, bark(330)), (.2, bark(300))))
t = T(.9); save("clink", sum(a * np.exp(-t * k) * np.sin(2 * np.pi * f * t) for f, a, k in ((2093, 1, 7), (3322, .8, 9), (4710, .5, 13), (6272, .3, 18), (2790, .4, 8))) + .5 * env(t, .001, .006) * hp(noise(t), 4000), .7)
t = T(.22); save("jump", env(t, .006, .09) * np.sin(ph(240 + 520 * t / .22)))
t = T(.75); save("spring", env(t, .003, .22) * np.sin(ph(210 + 420 * t + 90 * np.sin(2 * np.pi * 24 * t) * np.exp(-t * 4))))
t = T(.6); save("splash", env(t, .01, .14) * (lp(noise(t), 2400) + .5 * bp(noise(t), 2500, 6000)) + .4 * env(np.maximum(t - .12, 0), .004, .05) * (t > .12) * np.sin(ph(500 + 900 * t)))
t = T(1.5); save("ufo", np.sin(np.pi * t / 1.5) * (np.sin(ph(520 + 180 * np.sin(2 * np.pi * 5.5 * t))) + .4 * np.sin(ph(780 + 240 * np.sin(2 * np.pi * 5.5 * t)))), .6)
t = T(1.1); save("alarm", np.minimum((1.1 - t) / .05, 1).clip(0) * lp(np.sign(np.sin(ph(620 + 420 * ((t * 3.6) % 1)))), 3200), .55)
t = T(.16); save("shutter", env(t, .001, .008) * hp(noise(t), 2500) + .8 * env(np.maximum(t - .07, 0), .001, .01) * (t > .07) * hp(noise(t), 1800))
t = T(.5); save("whistle", np.minimum(t / .02, 1) * np.minimum((.5 - t) / .05, 1).clip(0) * np.sin(ph(np.where(t < .2, 1700 + 3200 * t, 2500 - 1800 * (t - .2)))), .6)
t = T(.28); save("cut", env(t, .02, .05) * bp(noise(t), 1800, 6000) * np.linspace(.3, 1, len(t)) + .5 * env(np.maximum(t - .12, 0), .002, .04) * (t > .12) * np.sin(ph(190 - 200 * t)))
save("ring", mix(*[(o + k * .065, bell(m, .09, .8)) for o in (0, .5) for k in range(6) for m in ((88, 92)[k % 2],)]))
save("feat", mix(*[(i * .07, bell(m, .5, .7)) for i, m in enumerate((76, 83, 88, 95))]))

# --- музыка районов (120 BPM) и внезапных танцев (150 BPM, хардбас)
def accordion(m, d, a=1): t = T(d); f = mid(m) * (1 + .003 * np.sin(2 * np.pi * 6 * t)); return a * np.minimum(t / .02, 1) * np.minimum((d - t) / .04, 1).clip(0) * lp(sum(np.sign(np.sin(ph(f * k))) * w for k, w in ((1, .5), (1.006, .5), (2, .3))), 2800)
def saw(m, d, cut, a=1): t = T(d); f = mid(m) * np.ones_like(t); return a * np.minimum(t / .006, 1) * np.minimum((d - t) / .02, 1).clip(0) * lp(sum(np.sin(k * ph(f)) / k for k in range(1, 18)), cut)
def loop(name, beat, bars, body, q=3):
    global B; B = beat; L = int(SR * B * 4 * bars); y = np.zeros(L + 2 * SR); body(y, bars); y[:2 * SR] += y[L:L + 2 * SR]; save(name, np.tanh(y[:L] * 1.05), .8, q)
def polka(y, bars):  # деревня: баян и притопы
    ch = [(57, 60, 64), (52, 56, 59), (52, 56, 59), (57, 60, 64), (62, 65, 69), (57, 60, 64), (52, 56, 59), (57, 60, 64)]; rt = [45, 40, 40, 45, 38, 45, 40, 45]
    tune = [(0, 76), (.5, 76), (1, 74), (1.5, 72), (2, 71), (2.5, 72), (3, 74), (3.5, 71)], [(0, 71), (.5, 72), (1, 74), (2, 76), (2.5, 74), (3, 71)], [(0, 74), (.5, 74), (1, 72), (1.5, 71), (2, 69), (2.5, 71), (3, 72), (3.5, 74)], [(0, 72), (1, 71), (2, 69), (3, 69)]
    for b in range(bars):
        c, o = b % 8, b * 4
        for q4 in range(4):
            add(y, o + q4, kick, .8); add(y, o + q4 + .5, clap, .16); add(y, o + q4, bass(rt[c] + (7 if q4 % 2 else 0)), .5)
            for m in ch[c]: add(y, o + q4 + .5, accordion(m, .16, .16))
        for p, m in tune[b % 4]: add(y, o + p, accordion(m + (12 if b >= 8 and b % 8 < 4 else 0), .24, .22))
def synth(y, bars):  # ночь и космос: арпеджио
    ch = [(45, 57, 60, 64), (41, 57, 60, 65), (48, 55, 60, 64), (43, 55, 59, 62)]
    for b in range(bars):
        c, o = ch[b % 4], b * 4
        for q4 in range(4): add(y, o + q4, kick, .85); add(y, o + q4 + .5, hat, .16); [add(y, o + q4 + k * .25, saw(c[0] - 12 * (k == 0) + 12 * (k == 2), .11, 700 + 60 * b), .30) for k in range(4)]
        for q4 in (1, 3): add(y, o + q4, clap, .2)
        for k in range(16): add(y, o + k * .25, bell(c[1 + k % 3] + 12 * (1 + (k // 3) % 2), .34), .10)
        for m in c[1:]: add(y, o, saw(m, 1.9, 900), .055)
        if b % 8 >= 4: [add(y, o + p, saw(m, .4, 2600), .13) for p, m in (((0, 76), (1.5, 79), (3, 74)), ((0, 77), (1.5, 81), (3, 76)), ((0, 79), (1.5, 76), (3, 72)), ((0, 74), (1.5, 71), (3, 67)))[b % 4]]
def hard(y, bars):  # хардбас: бочка, «тумц» и свисток
    rt = [45, 45, 41, 43]; lead = [(0, 69), (.75, 69), (1.5, 72), (2, 71), (2.75, 69), (3.5, 67)], [(0, 69), (.75, 69), (1.5, 76), (2, 74), (2.75, 72), (3.5, 71)], [(0, 65), (.75, 65), (1.5, 69), (2, 72), (2.75, 69), (3.5, 65)], [(0, 67), (.75, 71), (1.5, 74), (2, 76), (2.75, 74), (3.5, 71)]
    for b in range(bars):
        c, o = b % 4, b * 4
        for q4 in range(4):
            add(y, o + q4, kick, 1.1); add(y, o + q4 + .5, hat, .3); add(y, o + q4 + .5, saw(rt[c], .15, 520), .75); add(y, o + q4 + .5, bass(rt[c], .16), .5); add(y, o + q4 + .75, saw(rt[c] + 12, .07, 900), .25)
            if q4 % 2: add(y, o + q4, clap, .35)
        for p, m in lead[c]: add(y, o + p, saw(m, .2, 3400), .20); add(y, o + p, saw(m + 12, .2, 2600), .09)
loop("music_village", .5, 16, polka); loop("music_night", .5, 16, synth); loop("dance", .4, 8, hard)
print(sorted((f, os.path.getsize(f"{out}/{f}")) for f in os.listdir(out)))
