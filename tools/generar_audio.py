"""Genera la musica y efectos de MISION PLANETARIA (sintesis propia, sin licencias externas).
Uso: python3 tools/generar_audio.py  -> escribe WAV en Assets/Resources/Audio/"""
import os, wave
import numpy as np

SR = 44100
OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Resources", "Audio")
rng = np.random.default_rng(2150)

def nota(n):  # n = semitonos desde A4
    return 440.0 * 2 ** (n / 12)

def t_(seg):
    return np.arange(int(seg * SR)) / SR

def env(n, a=0.01, r=0.1):
    e = np.ones(n)
    na, nr = int(a * SR), int(r * SR)
    if na: e[:na] = np.linspace(0, 1, na)
    if nr: e[-nr:] *= np.linspace(1, 0, nr)
    return e

def osc(f, seg, forma="sin"):
    t = t_(seg)
    ph = 2 * np.pi * f * t
    if forma == "sin": return np.sin(ph)
    if forma == "tri": return 2 / np.pi * np.arcsin(np.sin(ph))
    if forma == "saw": return 2 * ((f * t) % 1) - 1
    if forma == "sq":  return np.sign(np.sin(ph))

def lowpass(x, k):  # filtro simple de un polo, k en (0,1]
    y = np.empty_like(x); acc = 0.0
    for i, v in enumerate(x):
        acc += k * (v - acc); y[i] = acc
    return y

def eco(x, seg=0.35, fb=0.4, rep=4):
    y = x.copy(); d = int(seg * SR)
    for i in range(1, rep + 1):
        y[d * i:] += x[:-d * i] * fb ** i if d * i < len(x) else 0
    return y

def poner(buf, x, inicio):
    i = int(inicio * SR); j = min(len(buf), i + len(x))
    buf[i:j] += x[:j - i]

def guardar(nombre, x, loop=False, vol=0.8):
    if loop:  # cola circular para que el loop no corte
        cola = int(1.5 * SR)
        x[:cola] += x[-cola:] * np.linspace(1, 0, cola) if len(x) > 2 * cola else 0
    x = x / (np.max(np.abs(x)) + 1e-9) * vol
    pcm = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    with wave.open(os.path.join(OUT, nombre + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())
    print(f"{nombre}.wav  {len(x)/SR:.1f}s")

def pad(acorde, seg):
    x = sum(osc(nota(n), seg, "tri") + 0.5 * osc(nota(n) * 1.003, seg, "saw") for n in acorde)
    return lowpass(x, 0.03) * env(len(x), 1.2, 1.2)

# --- Musica del menu: pads espaciales + arpegio con eco (Am - F - C - G), 4 x 8 s ---
def musica_menu():
    seg_ac = 8.0
    acordes = [[-12, -9, -5, 0], [-16, -12, -9, -4], [-9, -5, -2, 3], [-14, -10, -7, -2]]
    total = np.zeros(int(seg_ac * len(acordes) * SR) + SR * 2)
    for i, ac in enumerate(acordes):
        poner(total, pad(ac, seg_ac + 1.5) * 0.35, i * seg_ac)
        paso = 0.5
        for k in range(int(seg_ac / paso)):
            n = ac[k % 4] + 12 + (12 if k % 8 >= 4 else 0)
            s = osc(nota(n), 0.45, "sin") * env(int(0.45 * SR), 0.005, 0.4)
            poner(total, s * 0.25, i * seg_ac + k * paso)
    total = eco(total, 0.375, 0.45, 5)
    return total[: int(seg_ac * len(acordes) * SR)]

# --- Musica de Mercurio: pulso de bajo, arpegio rapido, percusion suave (100 bpm, 16 compases) ---
def musica_nivel():
    bpm = 100; negra = 60 / bpm; compas = 4 * negra
    prog = [[-21, -12, -9, -5], [-17, -8, -5, -1], [-24, -12, -8, -5], [-19, -10, -7, -3]]
    n_comp = 16
    total = np.zeros(int(n_comp * compas * SR) + SR * 2)
    for c in range(n_comp):
        ac = prog[(c // 2) % 4]; t0 = c * compas
        if c % 2 == 0: poner(total, pad([n + 12 for n in ac[1:]], 2 * compas + 1) * 0.18, t0)
        for k in range(8):  # bajo en corcheas
            b = osc(nota(ac[0]), negra / 2, "saw")
            b = lowpass(b, 0.08) * env(len(b), 0.005, 0.08)
            poner(total, b * 0.35, t0 + k * negra / 2)
        if c >= 4:  # arpegio en semicorcheas
            for k in range(16):
                n = ac[1:][k % 3] + 12 + (12 if (k // 4) % 2 else 0)
                s = osc(nota(n), negra / 4, "sq") * env(int(negra / 4 * SR), 0.002, 0.05)
                poner(total, lowpass(s, 0.25) * 0.09, t0 + k * negra / 4)
        for k in range(4):  # bombo y hihat
            kick = np.sin(2 * np.pi * np.cumsum(np.linspace(120, 40, int(0.18 * SR))) / SR) * env(int(0.18 * SR), 0.001, 0.15)
            poner(total, kick * 0.6, t0 + k * negra)
            hh = rng.standard_normal(int(0.04 * SR)) * env(int(0.04 * SR), 0.001, 0.035)
            poner(total, (hh - lowpass(hh, 0.3)) * 0.12, t0 + k * negra + negra / 2)
    return eco(total, negra * 0.75, 0.3, 3)[: int(n_comp * compas * SR)]

def jingle(notas, dur, forma="tri"):
    total = np.zeros(int((len(notas) * dur + 1.5) * SR))
    for i, n in enumerate(notas):
        largo = dur * (3 if i == len(notas) - 1 else 1.2)
        s = sum(osc(nota(m), largo, forma) for m in ([n] if np.isscalar(n) else n))
        poner(total, s * env(int(largo * SR), 0.01, largo * 0.6), i * dur)
    return eco(total, 0.2, 0.3, 3)

def ruido(seg): return rng.standard_normal(int(seg * SR))

def sfx_propulsor():  # loop de motor: ruido grave filtrado + zumbido
    x = lowpass(ruido(2.0), 0.05) * 3 + osc(55, 2.0, "saw") * 0.15
    x *= 1 + 0.1 * osc(9, 2.0)
    return x

def sfx_combustible():
    x = np.zeros(int(0.5 * SR))
    for i, n in enumerate([0, 4, 7, 12]):
        poner(x, osc(nota(n + 12), 0.15, "sin") * env(int(0.15 * SR), 0.003, 0.12), i * 0.06)
    return x

def sfx_muestra():
    x = np.zeros(int(0.9 * SR))
    for i, n in enumerate([7, 12, 16, 19, 24]):
        poner(x, (osc(nota(n + 12), 0.4, "sin") + 0.3 * osc(nota(n + 24), 0.4)) * env(int(0.4 * SR), 0.002, 0.35), i * 0.07)
    return eco(x, 0.12, 0.35, 3)

def sfx_choque():
    n = int(0.7 * SR)
    golpe = np.sin(2 * np.pi * np.cumsum(np.linspace(90, 30, n)) / SR) * env(n, 0.001, 0.6)
    return golpe + lowpass(ruido(0.7), 0.2) * env(n, 0.001, 0.65) * 1.5

def sfx_aterrizaje():
    return jingle([[0, 4], [5, 9], [7, 11], [12, 16, 19]], 0.12, "tri")

os.makedirs(OUT, exist_ok=True)
guardar("musica_menu", musica_menu(), loop=True, vol=0.7)
guardar("musica_mercurio", musica_nivel(), loop=True, vol=0.7)
guardar("musica_victoria", jingle([0, 4, 7, [0, 4, 7, 12], [5, 9, 12], [7, 11, 14], [12, 16, 19, 24]], 0.22), vol=0.8)
guardar("musica_derrota", jingle([7, 6, 5, [-12, -9, -5, 0]], 0.4, "saw"), vol=0.6)
guardar("sfx_propulsor", sfx_propulsor(), loop=True, vol=0.5)
guardar("sfx_combustible", sfx_combustible(), vol=0.8)
guardar("sfx_muestra", sfx_muestra(), vol=0.8)
guardar("sfx_choque", sfx_choque(), vol=0.9)
guardar("sfx_aterrizaje", sfx_aterrizaje(), vol=0.8)
