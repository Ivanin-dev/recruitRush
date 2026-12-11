"""Own music for Recruit Rush: original tunes, synthesized with the standard library only.

Usage: python make-music.py OUT_DIR, then encode the WAVs to Assets/_Project/Audio/Music/Music{Lobby,Run,Boss,Win,Lose}.ogg
(ffmpeg -c:a libvorbis -q:a 6; "battle" is MusicRun).
"""
import array, math, random, sys, wave

SR = 32000
TAU = 2 * math.pi
NAMES = {'C': 0, 'D': 2, 'E': 4, 'F': 5, 'G': 7, 'A': 9, 'B': 11}
SINE = [math.sin(TAU * i / 4096) for i in range(4096)]


def freq(note):
    semi = NAMES[note[0]] + note.count('#') - note[1:].count('b')
    return 440.0 * 2 ** ((semi + 12 * (int(note[-1]) + 1) - 69) / 12)


def env(i, n, attack, release, decay=0.0, sustain=1.0):
    t = i / SR
    if t < attack:
        return t / attack
    left = (n - i) / SR
    level = sustain + (1 - sustain) * math.exp(-(t - attack) / decay) if decay else 1.0
    return level * min(1.0, left / release)


def wind(f, dur, bright, attack, vibrato=0.0, detune=0.004, blat=1.6, release=0.07):
    """Additive brass: harmonics open up during the attack, like a lip-driven horn."""
    n = int((dur + release) * SR)
    out = [0.0] * n
    top = min(14, int(SR * 0.45 / f))
    control = 64
    for voice, d in enumerate((1 - detune, 1 + detune)):
        phase = [random.random() * 4096 for _ in range(top)]
        for start in range(0, n, control):
            t = start / SR
            cut = bright * (1 + (blat - 1) * math.exp(-t / 0.07)) * min(1.0, 0.35 + t / (attack * 2))
            wob = 1 + (vibrato * math.sin(TAU * 5.3 * t + voice) if t > 0.18 else 0.0)
            scoop = 1 - 0.012 * math.exp(-t / 0.03)
            step = f * d * wob * scoop * 4096 / SR
            amps = [(1 / h) / (1 + (h / cut) ** 4) for h in range(1, top + 1)]
            span = range(start, min(n, start + control))
            levels = [env(i, n, attack, release, 0.25, 0.8) for i in span]
            for h in range(top):
                a, p, s = amps[h], phase[h], step * (h + 1)
                if a < 0.004:
                    phase[h] = p + s * len(levels)
                    continue
                for k, i in enumerate(span):
                    out[i] += SINE[int(p) & 4095] * a * levels[k]
                    p += s
                phase[h] = p
    return out


def trumpet(f, dur):
    return wind(f, dur * 0.9, 6.5, 0.025, vibrato=0.006, blat=2.0)


def horn(f, dur):
    return wind(f, dur * 0.85, 2.6, 0.045, vibrato=0.003, blat=1.3)


def stab(f, dur):
    return wind(f, min(dur, 0.2), 3.0, 0.015, blat=1.5, release=0.05)


def tuba(f, dur):
    return wind(f, min(dur * 0.8, 0.45), 2.2, 0.02, detune=0.002, blat=1.8)


def trombone(f, dur):
    return wind(f, dur * 0.8, 4.2, 0.02, detune=0.006, blat=2.2)


def fife(f, dur):
    n = int((dur * 0.9 + 0.05) * SR)
    out, p = [], 0.0
    for i in range(n):
        t = i / SR
        p += f * (1 + 0.007 * math.sin(TAU * 5.8 * t)) * 4096 / SR
        s = SINE[int(p) & 4095] + 0.18 * SINE[int(2 * p) & 4095] + 0.07 * SINE[int(3 * p) & 4095]
        out.append((s + random.uniform(-0.05, 0.05)) * env(i, n, 0.025, 0.05))
    return out


def glock(f, dur):
    n = int(1.1 * SR)
    out = []
    for i in range(n):
        t = i / SR
        out.append((math.sin(TAU * f * t) * math.exp(-t * 4) + 0.35 * math.sin(TAU * f * 2.76 * t) * math.exp(-t * 11)
                    + 0.1 * math.sin(TAU * f * 5.4 * t) * math.exp(-t * 22)) * min(1.0, t / 0.002))
    return out


def timpani(f, dur):
    n = int(0.9 * SR)
    out, low = [], 0.0
    for i in range(n):
        t = i / SR
        bend = 1 + 0.06 * math.exp(-t / 0.03)
        s = (math.sin(TAU * f * bend * t) + 0.5 * math.sin(TAU * f * 1.5 * t) * math.exp(-t * 4)
             + 0.25 * math.sin(TAU * f * 1.98 * t) * math.exp(-t * 7)) * math.exp(-t * 4.2)
        low += (random.uniform(-1, 1) - low) * 0.12
        out.append(s + low * math.exp(-t * 40) * 1.5)
    return out


def snare(decay=0.075):
    n = int(decay * 5 * SR)
    out, low = [], 0.0
    for i in range(n):
        t = i / SR
        x = random.uniform(-1, 1)
        low += (x - low) * 0.22
        out.append((x - low) * math.exp(-t / decay) * 0.8 + math.sin(TAU * 188 * t) * math.exp(-t / 0.045) * 0.5)
    return out


def kick():
    n = int(0.45 * SR)
    out, p = [], 0.0
    for i in range(n):
        t = i / SR
        p += (48 + 70 * math.exp(-t / 0.03)) / SR
        out.append(math.sin(TAU * p) * math.exp(-t / 0.13) * min(1.0, t / 0.003))
    return out


def cymbal(decay=0.55):
    n = int(decay * 3.5 * SR)
    out, a, b = [], 0.0, 0.0
    for i in range(n):
        t = i / SR
        x = random.uniform(-1, 1)
        a += (x - a) * 0.5
        high = x - a
        b += (high - b) * 0.7
        out.append((high - b * 0.4) * math.exp(-t / decay) * min(1.0, t / 0.004))
    return out


class Song:
    def __init__(self, bpm, beats, tail=3.0):
        self.beat = 60.0 / bpm
        self.length = int(beats * self.beat * SR)
        size = self.length + int(tail * SR)
        self.left, self.right = array.array('f', [0.0]) * size, array.array('f', [0.0]) * size
        self.cache = {}

    def put(self, samples, at, gain, pan):
        i = int(at * self.beat * SR)
        gl, gr = gain * math.cos((pan + 1) * math.pi / 4), gain * math.sin((pan + 1) * math.pi / 4)
        left, right = self.left, self.right
        for k, s in enumerate(samples[:len(left) - i]):
            left[i + k] += s * gl
            right[i + k] += s * gr

    def note(self, voice, name, at, beats, gain, pan=0.0):
        key = (voice.__name__, name, round(beats, 3))
        if key not in self.cache:
            self.cache[key] = voice(freq(name), beats * self.beat)
        self.put(self.cache[key], at, gain, pan)

    def hit(self, make, at, gain, pan=0.0, *args):
        # a few takes of each drum, so repeats do not sound stamped
        key = (make.__name__, args, random.randrange(3))
        if key not in self.cache:
            self.cache[key] = make(*args)
        self.put(self.cache[key], at, gain * random.uniform(0.9, 1.1), pan)

    def line(self, voice, text, start, gain, pan=0.0, transpose=1):
        at = start
        for token in text.split():
            name, beats = token.split(':')
            beats = float(beats)
            if name != 'r':
                for part in name.split('+'):
                    part = part[:-1] + str(int(part[-1]) + transpose - 1)
                    self.note(voice, part, at, beats, gain, pan)
            at += beats
        return at

    def save(self, path, loop, wet=0.2):
        out = []
        for channel, offset in ((self.left, 0), (self.right, 23)):
            dry = list(channel)
            if loop:
                for i in range(self.length, len(dry)):
                    dry[i - self.length] += dry[i]
                dry = dry[:self.length]
                signal = dry + dry  # the second pass carries the reverb of the end into the start
            else:
                signal = dry
            echo = reverb(signal, offset)
            if loop:
                echo = echo[len(dry):]
            out.append([d + wet * e for d, e in zip(dry, echo)])
        peak = max(max(map(abs, c)) for c in out)
        drive = 1.5
        frames = array.array('h')
        for l, r in zip(*out):
            frames.append(int(math.tanh(l / peak * drive) / math.tanh(drive) * 29000))
            frames.append(int(math.tanh(r / peak * drive) / math.tanh(drive) * 29000))
        with wave.open(path, 'wb') as w:
            w.setnchannels(2)
            w.setsampwidth(2)
            w.setframerate(SR)
            w.writeframes(frames.tobytes())
        print(path, round(len(out[0]) / SR, 1), 's')


def reverb(x, offset):
    mix = [0.0] * len(x)
    for delay, feedback in ((1117, 0.78), (1277, 0.76), (1423, 0.74), (1601, 0.72)):
        buf = [0.0] * (delay + offset)
        i, low = 0, 0.0
        for k, s in enumerate(x):
            y = buf[i]
            low += (y - low) * 0.6
            buf[i] = s + low * feedback
            mix[k] += y * 0.25
            i = (i + 1) % len(buf)
    for delay in (347, 113):
        buf = [0.0] * delay
        i = 0
        for k, s in enumerate(mix):
            y = buf[i]
            buf[i] = s + y * 0.5
            mix[k] = y - s * 0.5
            i = (i + 1) % delay
    return mix


CHORDS = {
    'F': ('F', 'A3+C4', 'C'), 'C': ('C', 'G3+C4', 'G'), 'Bb': ('Bb', 'Bb3+D4', 'F'), 'Dm': ('D', 'A3+D4', 'A'),
    'Gm': ('G', 'Bb3+D4', 'D'), 'C7': ('C', 'Bb3+E4', 'G'), 'Eb': ('Eb', 'G3+Bb3', 'Bb'), 'F7': ('F', 'A3+Eb4', 'C'),
    'A': ('A', 'A3+C#4', 'E'),
}


def oompah(song, chords, gain_bass, gain_chord, stab_voice=stab):
    """Tuba on the beat (root, fifth), horns off the beat: the walking floor of a march."""
    for bar, name in enumerate(chords):
        root, upper, fifth = CHORDS[name]
        at = bar * 4
        for beat, bass in ((0, root), (2, fifth)):
            song.note(tuba, bass + '2', at + beat, 1, gain_bass)
        for beat in (1, 3):
            for part in upper.split('+'):
                song.note(stab_voice, part, at + beat, 0.5, gain_chord, 0.35)


def drums(song, bars, drive, every=8):
    for bar in range(bars):
        at = bar * 4
        for beat in (0, 2):
            song.hit(kick, at + beat, 0.9 * drive)
        pattern = [0, 1, 1.5, 2, 3, 3.5] if bar % 4 != 3 else [0, 1, 1.5, 2, 2.5, 2.75, 3, 3.25, 3.5, 3.75]
        for p in pattern:
            song.hit(snare, at + p, (0.34 if p in (1, 3) else 0.19) * drive, -0.15)
        if every and bar % every == 0:
            song.hit(cymbal, at, 0.28 * drive, 0.2)


def lobby(path):
    chords = ['F', 'F', 'Bb', 'F', 'Dm', 'Gm', 'C7', 'C7', 'F', 'F', 'Bb', 'F', 'Bb', 'F', 'C7', 'F']
    song = Song(100, 64)
    a = ('C4:1 F4:1 A4:1.5 G4:.5 F4:1 A4:1 C5:2 D5:1.5 C5:.5 Bb4:1 D5:1 C5:3 r:1 '
         'D5:1.5 C5:.5 A4:1 F4:1 Bb4:1.5 A4:.5 G4:1 Bb4:1 A4:1 G4:1 E4:1 F4:1 G4:3 C4:1 ')
    b = ('C4:1 F4:1 A4:1.5 G4:.5 F4:1 A4:1 C5:2 D5:1.5 C5:.5 Bb4:1 D5:1 C5:3 r:1 '
         'D5:1 F5:1 D5:1 Bb4:1 C5:1.5 Bb4:.5 A4:1 F4:1 G4:1 A4:1 G4:1 E4:1 F4:3 r:1')
    song.line(horn, a + b, 0, 0.55, -0.2)
    song.line(glock, b, 32, 0.13, 0.4, transpose=2)
    oompah(song, chords, 0.42, 0.13)
    for bar in range(16):
        at = bar * 4
        song.hit(kick, at, 0.45)
        for p in (1, 2.5, 3, 3.5) if bar % 4 == 3 else (1, 3):
            song.hit(snare, at + p, 0.13, -0.15)
    song.save(path, loop=True, wet=0.26)


def battle(path):
    chords = ['Bb', 'Bb', 'F7', 'Bb', 'Eb', 'Bb', 'C7', 'F7', 'Bb', 'Bb', 'F7', 'Bb', 'Eb', 'Bb', 'F7', 'Bb']
    song = Song(124, 64)
    a = ('F4:.75 F4:.25 Bb4:1 Bb4:.5 C5:.5 D5:1 F5:1.5 Eb5:.5 D5:1 Bb4:1 C5:1 A4:.75 Bb4:.25 C5:1 Eb5:1 D5:3 F4:1 '
         'G4:.75 A4:.25 Bb4:1 Eb5:1 G5:1 F5:1.5 D5:.5 Bb4:1 D5:1 E5:1 D5:.75 C5:.25 Bb4:1 G4:1 F4:2 F5:.5 Eb5:.5 C5:.5 A4:.5 ')
    b = ('F4:.75 F4:.25 Bb4:1 Bb4:.5 C5:.5 D5:1 F5:1.5 Eb5:.5 D5:1 Bb4:1 C5:1 A4:.75 Bb4:.25 C5:1 Eb5:1 D5:3 F5:1 '
         'G5:1.5 F5:.5 Eb5:1 G5:1 F5:1.5 Eb5:.5 D5:1 F5:1 Eb5:1 C5:1 A4:1 C5:1 Bb4:2 Bb4:1 r:1')
    song.line(trumpet, a + b, 0, 0.5, -0.15)
    song.line(trombone, b, 32, 0.2, 0.25, transpose=0)
    # fife answers over the second half
    song.line(fife, 'r:4 r:4 r:4 F5:.25 G5:.25 A5:.25 Bb5:.25 D6:1 F5:2 r:4 r:4 r:4 D6:.5 Bb5:.5 F5:.5 D5:.5 Bb5:2', 32, 0.11, 0.45)
    oompah(song, chords, 0.5, 0.17)
    drums(song, 16, 1.0)
    song.save(path, loop=True, wet=0.18)


def boss(path):
    roots = ['D', 'D', 'D', 'Eb', 'D', 'D', 'Bb', 'A'] * 2
    song = Song(138, 64)
    for bar, root in enumerate(roots):
        at = bar * 4
        fifth = {'D': 'A', 'Eb': 'Bb', 'Bb': 'F', 'A': 'E'}[root]
        for k, name in enumerate([root, root, fifth, root, root, root, fifth, 'C' if root == 'D' else fifth]):
            song.note(trombone, name + '2', at + k * 0.5, 0.45, 0.34 if k % 4 == 0 else 0.24, 0.2)
        for beat in (0, 2):
            song.note(tuba, root + '1', at + beat, 1, 0.45)
        song.note(timpani, root + '2', at, 1, 0.42, -0.3)
        for p in ((2.5, 3, 3.5) if bar % 2 else (2.5,)):
            song.note(timpani, fifth + '2', at + p, 0.5, 0.26, -0.3)
        for p in range(16):
            song.hit(snare, at + p * 0.25, 0.2 if p in (4, 12) else 0.075, -0.1, 0.045)
        for beat in (0, 1, 2, 3):
            song.hit(kick, at + beat, 0.62)
        if bar % 8 == 0:
            song.hit(cymbal, at, 0.34, 0.25, 0.8)
    theme = ('D4:1.5 F4:.5 A4:2 Bb4:1.5 A4:.5 F4:2 D4:1.5 F4:.5 A4:1 D5:1 Eb5:3 D5:1 '
             'D5:1.5 C5:.5 A4:2 F4:1 G4:1 A4:2 Bb4:1.5 D5:.5 F5:2 E5:2 C#5:2 ')
    song.line(horn, theme, 0, 0.55, -0.2, transpose=1)
    song.line(trumpet, theme, 32, 0.4, -0.2)
    song.line(horn, theme, 32, 0.4, -0.35, transpose=0)
    for bar, chord in enumerate(['D4+F4+A4'] * 3 + ['Eb4+G4+Bb4'] + ['D4+F4+A4'] * 2 + ['D4+F4+Bb4', 'C#4+E4+A4']):
        for p in (1.5, 3.5):
            song.line(stab, chord + ':.5', 32 + bar * 4 + p, 0.12, 0.4)
    song.save(path, loop=True, wet=0.2)


def win(path):
    song = Song(132, 8, tail=2.5)
    song.line(trumpet, 'F4:.333 F4:.333 F4:.334 Bb4:1 F4:.5 Bb4:.5 D5:.5 F5:3.5', 0, 0.55, -0.15)
    song.line(horn, 'r:1 D4+F4:1 r:.5 D4+F4:.5 F4+Bb4:.5 Bb3+D4+F4:3.5', 0, 0.3, 0.3)
    song.line(tuba, 'r:1 Bb2:1 r:.5 F2:.5 F2:.5', 0, 0.5)
    song.line(trombone, 'r:3.5 Bb2+F3:3.5', 0, 0.3)
    for p in (0, .333, .666):
        song.hit(snare, p, 0.25, -0.1)
    for p in range(8):
        song.hit(snare, 2.5 + p * 0.125, 0.08 + p * 0.022, -0.1, 0.04)
    for p in (1, 3.5):
        song.hit(kick, p, 0.8)
        song.note(timpani, 'Bb2', p, 1, 0.5, -0.3)
    song.hit(cymbal, 3.5, 0.45, 0.2, 0.9)
    song.line(glock, 'r:3.5 Bb5:.25 D6:.25 F6:.25 Bb6:1', 0, 0.16, 0.4)
    song.save(path, loop=False, wet=0.24)


def lose(path):
    song = Song(84, 6, tail=2.0)
    song.line(horn, 'D4:.75 C#4:.75 C4:.75 B3:3', 0, 0.6, -0.15)
    song.line(trombone, 'Bb3:.75 A3:.75 Ab3:.75 G3:3', 0, 0.28, 0.25)
    song.line(tuba, 'G2:.75 F#2:.75 F2:.75 G1:2', 0, 0.55)
    song.note(timpani, 'G2', 2.25, 1, 0.65, -0.2)
    song.hit(kick, 2.25, 0.9)
    for p in range(10):
        song.hit(snare, p * 0.225, 0.11 - p * 0.008, -0.1, 0.05)
    song.save(path, loop=False, wet=0.3)


if __name__ == '__main__':
    out = sys.argv[1]
    for make in (lobby, battle, boss, win, lose):
        random.seed(make.__name__)
        make(f'{out}/{make.__name__}.wav')
