"""Musica de Antojitos Neón, version 2 (mas limpia). Reemplaza la parte de musica de synth_tacos.py.

Que se corrigio (en la tablet/cel se oia "con ruido, no nitido"):
- Cada instrumento se cortaba de golpe al final de su sonido (bombo, güiro, acordeon y marimba terminaban
  en 6-24 % de volumen): eso da un "clic" en cada golpe y suena a estatica. Ahora todos terminan con fade.
- El acordeon y el cencerro eran ondas cuadradas puras (zumban y se "rasposean" arriba): ahora son armonicos
  limitados (suenan a lengüeta, sin aspereza).
- El güiro y la tarola eran mucho ruido blanco a todo volumen: ahora mas bajitos y mas suaves.
- Sale en estereo (cada instrumento en su lugar), con un filtro suave arriba y sin saturar.
Salida: WAV estereo 44.1 kHz, 16 bits. uso: python3 musica_v2.py carpeta_salida"""
import sys, os, numpy as np
from scipy.io import wavfile
from scipy.signal import butter, lfilter

SR = 44100
rng = np.random.default_rng(11)
OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)


def t_(d): return np.arange(int(d * SR)) / SR
def band(x, lo, hi):
    b, a = butter(2, [lo / (SR / 2), hi / (SR / 2)], 'band'); return lfilter(b, a, x)
def low(x, hi):
    b, a = butter(2, hi / (SR / 2), 'low'); return lfilter(b, a, x)
def high(x, lo):
    b, a = butter(2, lo / (SR / 2), 'high'); return lfilter(b, a, x)
def noise(n): return rng.standard_normal(n)
def midi(n): return 440.0 * 2 ** ((n - 69) / 12)


def fade(x, ms_in=2.0, ms_out=12.0):
    """Sin clics: entra y sale suavecito."""
    n = len(x); a = max(1, int(ms_in * SR / 1000)); b = max(1, int(ms_out * SR / 1000))
    env = np.ones(n)
    env[:a] = np.linspace(0, 1, a)[:n]
    env[-b:] *= np.linspace(1, 0, min(b, n))
    return x * env


def place(buf, snd, at, pan=0.0):
    """Suma un sonido mono en el buffer estereo (pan -1 izquierda .. 1 derecha). Da la vuelta al final (loop)."""
    i = int(at * SR); n = len(snd)
    idx = (np.arange(n) + i) % buf.shape[1]
    l, r = np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4)
    np.add.at(buf[0], idx, snd * l * 1.414)
    np.add.at(buf[1], idx, snd * r * 1.414)


def harmonics(ph, amps):
    return sum(a * np.sin((k + 1) * ph) for k, a in enumerate(amps))


# ---------- instrumentos ----------
def bajo(f, d, v=1.0):
    t = t_(d + 0.08)
    ph = 2 * np.pi * f * t
    x = np.sin(ph) + 0.3 * np.sin(2 * ph) + 0.08 * np.sin(3 * ph)
    env = np.clip(t / 0.008, 0, 1) * np.where(t < d, np.exp(-t / 0.6), np.exp(-d / 0.6) * np.exp(-(t - d) / 0.03))
    return fade(v * low(x, 700) * env)


def guiro(d=0.12, v=1.0):
    t = t_(d)
    teeth = 0.55 + 0.45 * np.sin(2 * np.pi * 70 * t) ** 2             # dientes del güiro, redondeados
    x = band(noise(len(t)), 3000, 6000) * teeth * np.clip(t / 0.015, 0, 1) * np.exp(-t / (d * 0.5))
    return fade(v * x * 0.22, 3, 25)


def cencerro(v=1.0):
    t = t_(0.2)
    x = np.sin(2 * np.pi * 800 * t) + 0.6 * np.sin(2 * np.pi * 540 * t) + 0.2 * np.sin(2 * np.pi * 1600 * t)
    return fade(v * x * np.exp(-t / 0.045) * 0.16)


def tarola(v=1.0):
    t = t_(0.22)
    x = 0.7 * np.sin(2 * np.pi * 190 * t) * np.exp(-t / 0.04) + low(high(noise(len(t)), 1800), 7000) * 0.55 * np.exp(-t / 0.05)
    return fade(v * x * 0.5, 1, 30)


def bombo(v=1.0):
    t = t_(0.4)
    f = 52 + 80 * np.exp(-t / 0.03)
    return fade(v * np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.15), 1, 40)


def acordeon(f, d, v=1.0):
    t = t_(d + 0.12)
    vib = 1 + 0.004 * np.sin(2 * np.pi * 5.5 * t)
    ph = 2 * np.pi * np.cumsum(f * vib) / SR
    ph2 = 2 * np.pi * np.cumsum(f * 1.003 * vib) / SR                  # dos lengüetas desafinadas = acordeon
    # lengüeta: armonicos que bajan, sin pasar de ~5 kHz (antes onda cuadrada: aspera)
    n = max(1, min(10, int(5000 / f)))
    amps = [1.0 / (k + 1) ** 1.2 for k in range(n)]
    x = 0.5 * harmonics(ph, amps) + 0.5 * harmonics(ph2, amps)
    env = np.clip(t / 0.025, 0, 1) * np.where(t < d, 1, np.exp(-(t - d) / 0.05))
    return fade(v * low(x, 4000) * env * 0.3, 2, 30)


def marimba(f, v=1.0):
    t = t_(0.7)
    x = np.sin(2 * np.pi * f * t) * np.exp(-t / 0.2) + 0.25 * np.sin(2 * np.pi * f * 4 * t) * np.exp(-t / 0.025)
    return fade(v * x * 0.6, 1.5, 60)


def acorde(root, d, v=1.0):
    """Acorde mayor sostenido suave (pad de neon)."""
    t = t_(d)
    x = sum(np.sin(2 * np.pi * midi(root + k) * t) for k in (0, 4, 7, 12))
    env = np.clip(t / 0.2, 0, 1) * np.clip((d - t) / 0.2, 0, 1)
    return v * x * env * 0.07


# ---------- musica ----------
BPM = 100
BEAT = 60 / BPM
PROG = [57, 52, 57, 52, 50, 52, 57, 52]   # La - Mi - La - Mi - Re - Mi - La - Mi


def groove(bars, lead_fn, lead_notes, with_pad=False, lead_pan=0.15):
    total = bars * 4 * BEAT
    buf = np.zeros((2, int(total * SR)))
    for bar in range(bars):
        root = PROG[bar % len(PROG)]
        t0 = bar * 4 * BEAT
        place(buf, bajo(midi(root - 12), BEAT * 0.9), t0)
        place(buf, bajo(midi(root - 5), BEAT * 0.9), t0 + 2 * BEAT)
        place(buf, bajo(midi(root - 12), BEAT * 0.4, 0.8), t0 + 3.5 * BEAT)
        for b in range(4):
            place(buf, guiro(BEAT * 0.45, 0.9 if b % 2 == 0 else 0.7), t0 + b * BEAT, 0.45)
            place(buf, guiro(BEAT * 0.2, 0.5), t0 + (b + 0.5) * BEAT, 0.45)
            place(buf, cencerro(0.5 if b % 2 else 0.7), t0 + (b + 0.5) * BEAT, -0.4)
        place(buf, bombo(0.9), t0); place(buf, bombo(0.7), t0 + 2 * BEAT)
        place(buf, tarola(0.6), t0 + 1 * BEAT, -0.1); place(buf, tarola(0.7), t0 + 3 * BEAT, -0.1)
        if with_pad:
            place(buf, acorde(root, 4 * BEAT), t0, -0.25)
            place(buf, acorde(root, 4 * BEAT) * 0.8, t0 + 0.01, 0.25)
    for (beat, note, dur) in lead_notes:
        if note is None: continue
        snd = lead_fn(midi(note), dur * BEAT) if lead_fn is acordeon else lead_fn(midi(note))
        place(buf, snd, beat * BEAT, lead_pan)
    return buf


def low_loop(c, hi):
    """Filtro que respeta el loop (sin brinco al volver a empezar)."""
    return low(np.concatenate([c[-SR:], c]), hi)[SR:]


def finish(x, peak=0.8):
    x = np.stack([low_loop(c, 11000) for c in x])
    x = x - x.mean(axis=1, keepdims=True)
    return (x / (np.max(np.abs(x)) + 1e-9) * peak).astype(np.float32)


def save(name, x):
    wavfile.write(f'{OUT}/{name}.wav', SR, (finish(x).T * 32767).astype(np.int16))


MELODIA = [
    (0, 69, 1), (1, 73, 1), (2, 76, 1.5), (3.5, 73, 0.5),
    (4, 71, 1), (5, 68, 1), (6, 71, 2),
    (8, 69, 0.5), (8.5, 71, 0.5), (9, 73, 1), (10, 76, 1), (11, 78, 1),
    (12, 76, 2), (14, 73, 1), (15, 71, 1),
    (16, 74, 1), (17, 78, 1), (18, 81, 1.5), (19.5, 78, 0.5),
    (20, 76, 1), (21, 73, 1), (22, 71, 2),
    (24, 73, 0.5), (24.5, 76, 0.5), (25, 78, 1), (26, 76, 1), (27, 73, 1),
    (28, 71, 1), (29, 68, 1), (30, 69, 2),
]

partida = groove(8, acordeon, MELODIA)
eco = np.stack([np.roll(low_loop(c, 2500), int(0.18 * SR)) for c in partida])[::-1]   # eco corto de calle, cruzado
save('musica_partida', partida + 0.12 * eco)

MARIMBA = [(b, n, 0) for (b, n, _) in MELODIA[::2]] + [(b + 0.5, n + 7, 0) for (b, n, _) in MELODIA[1::3]]
save('musica_menu', groove(8, marimba, MARIMBA, with_pad=True, lead_pan=-0.1))
