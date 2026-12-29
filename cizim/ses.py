"""Programın tek sesini üretir (uygulama/vur.wav): bardağın masaya vurması. Hesapla yapılır, kayıt yok; bardak ve masa sönümlü sinüslerdir.
Çalıştırma: python cizim/ses.py (numpy ister)"""
import wave
from pathlib import Path
import numpy as np
H, UYG = 22050, Path(__file__).resolve().parents[1] / 'uygulama'
rng = np.random.default_rng(4)

def tin(f, sn, son, g): t = np.arange(int(sn * H)) / H; return g * np.sin(2 * np.pi * f * t) * np.exp(-t / son)
def topla(n, L):
    c = np.zeros(int(n * H))
    for bas, x in L: i = int(bas * H); x = x[:len(c) - i]; c[i:i + len(x)] += x
    return c
def cam(g=1): return [(0, tin(f, .5, s, g * a)) for f, s, a in ((2130, .07, .30), (3380, .05, .22), (5210, .035, .14), (7040, .02, .08))]
def masa():
    n = int(.09 * H); g = rng.normal(size=n) * np.exp(-np.arange(n) / H / .012); g = np.convolve(g, np.ones(9) / 9, 'same')
    return [(0, tin(118, .3, .055, .85)), (0, tin(205, .2, .035, .4)), (0, g * .7)]
def yaz(ad, x, tepe):
    x = x / np.abs(x).max() * tepe; k = int(.02 * H); x[-k:] *= np.linspace(1, 0, k)
    with wave.open(str(UYG / ad), 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(H); w.writeframes((x * 32767).astype('<i2').tobytes())
    print(ad, round(len(x) / H, 2), 'sn')

yaz('vur.wav', topla(.55, masa() + cam() + [(.055, .35 * tin(2210, .3, .05, .5))]), .5)
