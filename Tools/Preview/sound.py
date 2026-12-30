"""Сводит звук прогона: python3 sound.py <папка предпросмотра> <видео> <итог.mp4>. Клипы — из Resources/Audio, моменты — из sounds.tsv."""
import subprocess, sys, pathlib
import numpy as np

SR = 44100; run, video, out = map(pathlib.Path, sys.argv[1:4]); lib = pathlib.Path(__file__).resolve().parents[2] / "MamalygaUnity/Assets/Resources/Audio"; cache = {}
def clip(n):
    if n not in cache: cache[n] = np.frombuffer(subprocess.run(["ffmpeg", "-v", "error", "-i", str(lib / f"{n}.ogg"), "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True).stdout, np.float32)
    return cache[n]
dur = float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", str(video)], capture_output=True, text=True, check=True).stdout); mix = np.zeros(int(dur * SR) + SR, np.float32)
for line in (run / "sounds.tsv").read_text().splitlines():
    t, n, vol, pitch, loop = line.split("\t"); c = clip(n); i = int(float(t) * SR); p = float(pitch)
    if loop == "1": c = np.tile(c, len(mix) // len(c) + 1)[: len(mix) - i]
    elif p != 1: c = np.interp(np.arange(0, len(c), p), np.arange(len(c)), c).astype(np.float32)
    c = c[: max(0, len(mix) - i)]; mix[i : i + len(c)] += c * float(vol)
print(f"пик {np.abs(mix).max():.2f}, выше 1.0: {(np.abs(mix) > 1).mean() * 100:.2f}% отсчётов, RMS {np.sqrt((mix ** 2).mean()):.3f}")
wav = np.tanh(mix * 0.9).astype(np.float32).tobytes(); subprocess.run(["ffmpeg", "-y", "-v", "error", "-i", str(video), "-f", "f32le", "-ar", str(SR), "-ac", "1", "-i", "-", "-c:v", "copy", "-c:a", "aac", "-b:a", "160k", "-shortest", str(out)], input=wav, check=True)
