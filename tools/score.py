"""Render the original looping Duskroll cues. Requires NumPy and FFmpeg with libvorbis."""
from pathlib import Path
import subprocess
import numpy as np

ART = Path(__file__).resolve().parents[1] / "art"
RATE = 44100
TAU = 2 * np.pi

# Six pulses per bar. The bass moves under a sustained E and a returning bell call.
CHORDS = [
    (40, 55, 59, 66), (36, 55, 59, 64), (38, 54, 57, 64), (33, 52, 59, 60),
    (36, 52, 55, 62), (43, 55, 59, 62), (38, 54, 57, 64), (35, 54, 59, 63),
    (40, 55, 59, 64), (38, 57, 62, 66), (36, 55, 59, 64), (31, 55, 59, 62),
    (33, 52, 57, 60), (36, 55, 59, 64), (35, 54, 59, 64), (35, 54, 59, 63)
]
CALL = [
    [(1, 71, 2.5), (4, 67, 1), (5, 66, 1)], [(0, 64, 4)],
    [(0, 69, 1.5), (2, 66, 2), (4.5, 62, 1)], [(0, 64, 3.5), (5, 59, .8)],
    [(0, 60, 2), (2, 62, 1), (3, 67, 3)], [(0, 71, 4.5)],
    [(1, 69, 1), (2, 67, 1), (3, 66, 2)], [(0, 63, 3)],
    [(0, 64, 2.5), (3, 71, 1), (4, 74, 2)], [(0, 76, 3), (3, 74, 1), (4, 69, 1.5)],
    [(0, 71, 3.5), (4, 67, 1)], [(0, 62, 4)],
    [(0, 64, 1.5), (2, 67, 1), (3, 69, 3)], [(0, 72, 2), (2, 71, 1), (3, 67, 2)],
    [(0, 66, 2), (3, 64, 2)], [(0, 63, 3), (4, 59, 1)]
]


def render(combat, depths=False):
    rng = np.random.default_rng(872 if combat else 691)
    pulse = RATE // 4 if combat else RATE // 3
    count = 40 if combat else 32
    if depths:
        pulse, count = RATE*3//8, 24
    audio = np.zeros((count * 6 * pulse, 2))

    def add(at, samples, pan):
        stereo = samples[:, None] * np.sqrt([1-pan, 1+pan])
        start = round(at * pulse) % len(audio)
        size = min(len(stereo), len(audio)-start)
        audio[start:start+size] += stereo[:size]
        audio[:len(stereo)-size] += stereo[size:]

    def voice(at, key, beats, gain, instrument, pan=0):
        duration = beats * pulse / RATE
        t = np.arange(round((duration + .4) * RATE)) / RATE
        a = TAU * 440 * 2**((key-69)/12) * t
        if instrument == "harp":
            y = (np.sin(a) + .46*np.sin(2.002*a)*np.exp(-4*t) +
                 .19*np.sin(3.01*a)*np.exp(-8*t)) * np.exp(-3.6*t)
            attack = .004
        elif instrument == "bell":
            y = (np.sin(a)+.26*np.sin(2.006*a)+.09*np.sin(4.13*a)) * np.exp(-2.1*t)
            attack = .009
        elif instrument == "reed":
            a += .19*np.sin(TAU*4.8*t)*np.minimum(t*3, 1)
            y = np.sin(a)+.18*np.sin(2*a)+.095*np.sin(3*a)
            attack = .055
        else:
            y = (.6*np.sin(a)+.4*np.sin(a*1.004)+.28*np.sin(2*a)+.12*np.sin(3*a))
            attack = .095 if instrument == "bass" else .32
        env = np.minimum(t/attack, 1) * np.clip((duration+.4-t)/.4, 0, 1)**2
        add(at, y*env*gain, pan)

    for bar in range(count):
        if depths:
            # A slow, uneven call from the submerged schoolhouse, answered across the channel.
            bass, third, top = [
                (38,53,64),(34,53,62),(43,58,65),(36,55,62),
                (38,53,60),(41,57,64),(31,53,58),(33,52,61)
            ][bar%8]
            at = bar*6
            voice(at,bass,5.8,.24,"bass")
            voice(at,third,5.8,.13,"strings",-.55)
            voice(at+.5,top,5.3,.085,"strings",.55)
            for beat, pitch in [(0,bass+12),(2.5,third),(4,top)]:
                voice(at+beat,pitch,2.1,.17,"harp",-.38)
            calls = [
                [(0,69),(1.5,76),(4,72)], [(1,70),(4.5,65)],
                [(.5,74),(3,77)], [(0,67),(2,64),(3.5,62)],
                [(2,65),(3,69),(5,72)], [(.5,76),(3,69)],
                [(1,70),(2.5,65),(4,62)], [(1,61),(4.5,64)]
            ]
            for beat, pitch in calls[bar%8]:
                voice(at+beat,pitch,2.4,.23,"bell",.32)
                if 8<=bar<16:
                    voice(at+beat+1,pitch-12,1.3,.12,"reed",-.48)
                if bar>=16:
                    voice(at+beat+2,pitch+12,1.5,.085,"bell",-.33)
            continue
        idx = (bar + (8 if combat else 0)) % 16
        root, *notes = CHORDS[idx]
        at = 6 * bar
        voice(at, root, 5.8, .27, "bass")
        for n, note in enumerate(notes):
            voice(at, note, 5.8, .085, "strings", (n-1)*.55)
        phrase = [0, 1, 2, 3, 2, 1] if bar%2 == 0 else [1, 2, 3, 1, 0, 2]
        for step, i in enumerate(phrase):
            if not combat and bar < 8 and step in (2, 4):
                continue
            voice(at+step, [root+12, *notes][i]+(12 if bar%8 in (5, 6) else 0),
                  3, .20 if step%3 == 0 else .135, "harp", -.33 if step%2 else .28)
        if bar < 32:
            for delay, key, length in CALL[idx]:
                voice(at+delay, key+(12 if bar < 16 and not combat else 0), length,
                      .21, "bell" if bar < 16 and not combat else "reed", .12)
                if bar >= 16 and idx%4 == 0:
                    voice(at+delay, key+12, length, .10, "bell", -.4)
        if combat:
            for beat in (0, 2.5, 3, 5):
                voice(at+beat, root + (7 if beat == 5 else 0), .62, .19, "harp")
            for step in ([0, 3, 4.5, 5] if bar%4==3 else [0, 3, 5]):
                t = np.arange(RATE//2)/RATE
                pitch = 60 if step==0 else 105
                drum = np.sin(TAU*(pitch*t+2.5*(1-np.exp(-38*t))))*np.exp(-13*t)
                drum += rng.normal(0,.2,len(t))*np.exp(-64*t)
                add(at+step, drum*(.4 if step==0 else .24), 0)
            for step in (1, 2, 4, 5.5):
                t = np.arange(RATE//7)/RATE
                add(at+step, np.diff(rng.normal(0,.026,len(t)+1))*np.exp(-46*t), -.32)

    # Circular delays preserve tails across the loop seam.
    for seconds, amount in [(.083, .11), (.149, .08), (.303, .10), (.52, .065)]:
        audio += amount * np.roll(audio[:, ::-1], round(RATE*seconds), axis=0)
    audio *= .8/np.max(np.abs(audio))
    name = "roll-call" if depths else "ten-watches" if combat else "ferry-lights"
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(RATE),
                    "-ac", "2", "-i", "-", "-c:a", "libvorbis", "-q:a", "4",
                    str(ART / (name + ".ogg"))], input=audio.astype("<f4").tobytes(), check=True)


if __name__ == "__main__":
    render(False)
    render(True)
    render(False, depths=True)
