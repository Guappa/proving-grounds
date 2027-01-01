"""The loops that must hold one level: python tools/sounds/loops.py [name ...]

Motors are laid out from the tones below. The rest are generated clips evened out, so make those again with generate.py first."""
import re
import subprocess
import sys
import tempfile
from pathlib import Path

import numpy

from finish import read, write
from generate import AUDIO
from steady import WELCH, even, lay_out, swing_db, tones_and_noise

RATE = 48000
MOTOR_SECONDS, MOTOR_LUFS = 24, -26
WHINE = ((2, 0.5), (3, 1.0), (4, 0.8), (5, 0.5), (6, 0.35), (8, 0.15))
# name: lowest tone in hertz, its harmonics and their strength, the noise under them (from hertz, to hertz, strength), seed
MOTORS = {
    "CartMotor": (98, ((1, 0.55), (2, 1.0), (3, 0.42), (4, 0.2), (5, 0.09), (6, 0.05)), (90, 420, 3e-4), 9),
    "CartWhine": (98, WHINE, (200, 700, 2e-4), 21),
    "BoatMotor": (73.5, ((1, 0.8), (2, 1.0), (3, 0.55), (4, 0.25), (5, 0.12)), (60, 320, 9e-4), 11),
    "BoatWhine": (73.5, WHINE, (150, 500, 5e-4), 22),
}
# name: seconds, how much of the clip's own tones stays
STEADY = {"CartTyres": (24, 0.3), "BoatWash": (24, 0.3), "Underwater": (24, 1), "MoonAir": (24, 1), "DoorSlide": (12, 0.6)}
# Creaks are what this one is made of, so its own sound stays and only its swell goes.
EVENED = {"ChainSwing": 0.5}


def loudness(samples: numpy.ndarray, rate: int) -> float:
    with tempfile.TemporaryDirectory() as folder:
        path = Path(folder) / "measured.wav"
        write(path, samples, rate)
        told = subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-i", str(path), "-af", "ebur128", "-f", "null", "-"], capture_output=True, text=True, check=True).stderr
    return float(re.findall(r"I:\s+(-?[\d.]+) LUFS", told)[-1])


def at_loudness(samples: numpy.ndarray, rate: int, wanted: float) -> numpy.ndarray:
    return samples * 10 ** ((wanted - loudness(samples, rate)) / 20)


def motor(name: str) -> tuple[numpy.ndarray, int]:
    lowest, harmonics, (low, high, strength), seed = MOTORS[name]
    hertz = numpy.linspace(0, RATE / 2, WELCH // 2 + 1)
    noise = numpy.clip(hertz / low, 0, 1) ** 2 / (1 + (hertz / high) ** 4) * strength
    laid = lay_out([(lowest * times, height) for times, height in harmonics], noise, RATE, MOTOR_SECONDS, seed)
    return at_loudness(laid, RATE, MOTOR_LUFS), RATE


def steady(name: str) -> tuple[numpy.ndarray, int]:
    samples, rate = read(AUDIO / f"{name}.wav")
    seconds, tones_kept = STEADY[name]
    tones, noise = tones_and_noise(samples, rate)
    laid = lay_out([(hertz, height * tones_kept) for hertz, height in tones], noise, rate, seconds, 13)
    return at_loudness(laid, rate, loudness(samples, rate)), rate


def evened(name: str) -> tuple[numpy.ndarray, int]:
    samples, rate = read(AUDIO / f"{name}.wav")
    join = int(EVENED[name] * rate)
    # The end fades into the beginning, so the loop has no seam.
    share = numpy.linspace(0, numpy.pi / 2, join)
    ring = samples[:-join].copy()
    ring[:join] = ring[:join] * numpy.sin(share) + samples[-join:] * numpy.cos(share)
    return at_loudness(even(ring, rate), rate, loudness(samples, rate)), rate


def main() -> None:
    makers = {**dict.fromkeys(MOTORS, motor), **dict.fromkeys(STEADY, steady), **dict.fromkeys(EVENED, evened)}
    for name in sys.argv[1:] or makers:
        if name not in makers:
            sys.exit(f"loops: {name} is not in loops.py. Known: {', '.join(makers)}.")
        samples, rate = makers[name](name)
        write(AUDIO / f"{name}.wav", samples, rate)
        print(f"{name}: {len(samples) / rate:.0f} s, swings {swing_db(samples, rate):.1f} dB, peak {abs(samples).max():.2f}")


if __name__ == "__main__":
    main()
