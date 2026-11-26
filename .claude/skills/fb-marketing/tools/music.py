"""Saját szerzésű, jogdíjmentes háttérzene short videókhoz (tiszta Python, numpy nélkül).

    python music.py <kimenet.wav> <hossz_mp> [variáns=0]

Könnyed, pozitív "lo-fi pop" alap: pad akkordok + pengetős arpeggio + basszus + halk dob.
A variáns más hangnemet / tempót / akkordmenetet ad, hogy a videók ne szóljanak egyformán.
Videóhoz keverés:  ffmpeg -i video.mp4 -i zene.wav -c:v copy -c:a aac -b:a 160k -shortest ki.mp4
"""
import math, random, struct, sys, wave

SR = 32000

VARIANTS = [
    # (alaphang MIDI, BPM, akkordmenet fokokban (dúr skála), hangulat)
    (60, 100, [0, 4, 5, 3]),   # C – G – Am – F
    (62, 94,  [0, 5, 3, 4]),   # D – Bm – G – A
    (57, 104, [0, 3, 4, 0]),   # A – D – E – A
    (65, 98,  [5, 3, 0, 4]),   # F: Dm – Bb – F – C
    (55, 92,  [0, 4, 3, 4]),   # G – D – C – D
    (64, 102, [0, 5, 3, 4]),   # E – C#m – A – B
    (59, 96,  [3, 4, 0, 5]),   # H: E – F# – H – G#m
    (61, 100, [0, 3, 5, 4]),   # Db – Gb – Bbm – Ab
]
MAJOR = [0, 2, 4, 5, 7, 9, 11]


def mfreq(m):
    return 440.0 * 2 ** ((m - 69) / 12)


def triad(root, degree):
    notes = []
    for k in (0, 2, 4):
        idx = degree + k
        notes.append(root + MAJOR[idx % 7] + 12 * (idx // 7))
    return notes


def render(path, dur, variant=0):
    root, bpm, prog = VARIANTS[variant % len(VARIANTS)]
    rnd = random.Random(variant * 7919 + 13)
    n = int(dur * SR)
    buf = [0.0] * n
    beat = 60.0 / bpm
    bar = beat * 4

    def add_tone(t0, length, freq, amp, attack=0.01, decay=None, harm=(1.0,), detune=0.0):
        i0 = int(t0 * SR)
        i1 = min(n, int((t0 + length) * SR))
        if i0 >= n:
            return
        w = [2 * math.pi * freq * (h_i + 1) * (1 + detune) / SR for h_i in range(len(harm))]
        for i in range(i0, i1):
            t = (i - i0) / SR
            env = min(1.0, t / attack) if attack > 0 else 1.0
            if decay:
                env *= math.exp(-t / decay)
            rel = (i1 - i) / SR
            if rel < 0.05:
                env *= rel / 0.05
            s = 0.0
            for h, ww in zip(harm, w):
                s += h * math.sin(ww * (i - i0))
            buf[i] += amp * env * s

    t = 0.0
    bar_i = 0
    while t < dur:
        deg = prog[bar_i % len(prog)]
        ch = triad(root, deg)
        # pad (két kicsit elhangolt réteg)
        for m in ch:
            add_tone(t, bar, mfreq(m), 0.035, attack=0.35, harm=(1.0, 0.25))
            add_tone(t, bar, mfreq(m), 0.025, attack=0.35, harm=(1.0,), detune=0.004)
        # basszus az 1. és 3. ütésre
        for b in (0, 2):
            add_tone(t + b * beat, beat * 1.6, mfreq(ch[0] - 24), 0.16, attack=0.005, decay=0.45, harm=(1.0, 0.3))
        # pengetős arpeggio nyolcadokban
        pattern = [0, 1, 2, 1, 2, 1, 0, 2] if bar_i % 2 == 0 else [0, 2, 1, 2, 0, 1, 2, 1]
        for k, p in enumerate(pattern):
            m = ch[p] + 12
            if rnd.random() < 0.12:
                continue
            add_tone(t + k * beat / 2, beat * 0.9, mfreq(m), 0.07, attack=0.004, decay=0.22, harm=(1.0, 0.45, 0.15))
        # halk dob: lábdob ütésenként, lábcin offbeatre
        for b in range(4):
            tk = t + b * beat
            i0 = int(tk * SR)
            for i in range(i0, min(n, i0 + int(0.16 * SR))):
                tt = (i - i0) / SR
                f = 110 * math.exp(-tt * 22) + 45
                buf[i] += 0.22 * math.exp(-tt * 18) * math.sin(2 * math.pi * f * tt)
            th = tk + beat / 2
            j0 = int(th * SR)
            for i in range(j0, min(n, j0 + int(0.05 * SR))):
                tt = (i - j0) / SR
                buf[i] += 0.025 * math.exp(-tt * 70) * (rnd.random() * 2 - 1)
        t += bar
        bar_i += 1

    # be- és kiúsztatás, normalizálás
    fi, fo = int(0.6 * SR), int(1.8 * SR)
    for i in range(min(fi, n)):
        buf[i] *= i / fi
    for i in range(min(fo, n)):
        buf[n - 1 - i] *= i / fo
    peak = max(abs(x) for x in buf) or 1.0
    g = 0.55 / peak
    with wave.open(path, 'wb') as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(b''.join(struct.pack('<h', int(max(-1, min(1, x * g)) * 32767)) for x in buf))


if __name__ == '__main__':
    render(sys.argv[1], float(sys.argv[2]), int(sys.argv[3]) if len(sys.argv) > 3 else 0)
    print('Kész:', sys.argv[1])
