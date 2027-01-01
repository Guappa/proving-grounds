"""Cuts one long held honk into a cart's horn: python tools/sounds/horns.py <held honk.wav> <name> [folder] [klaxon|squeezed|soft|two-note]

Writes <name>.wav, the honk of one press, <name>Held.wav, the tone that goes round while it is held, and with a folder
<name>-held.wav instead and <name>-held-example.wav: a press of two seconds as players hear it. All from one recording, so they are the same horn.
A klaxon winds up and down with its motor; a squeezed bulb honks again and again for as long as it is held.
A soft horn swells in and out and is quieter; a two-note one holds its second note, which rings out in the recording and is kept level."""
import sys
from pathlib import Path

import numpy

from finish import LOUDEST_SECONDS, loudest, read, trimmed, write
from generate import AUDIO
from loops import loudness
from steady import even, swing_db

PRESS_SECONDS, PRESS_FADE_SECONDS = 0.34, 0.07
STEADY_FROM_SECONDS, JOIN_SECONDS, SEARCH_SECONDS = 0.25, 0.12, 0.06
ENDS_BELOW_LOUDEST_DB = 14
# Up, down and the join between them.
KLAXON_SECONDS = 0.42, 0.45, 0.04
SQUEEZES = 2, 0.35, 0.8
LUFS, SOFT_LUFS, CEILING = -16, -19, 0.89
SOFT_IN_SECONDS, SOFT_PRESS_SECONDS, SOFT_OUT_SECONDS = 0.04, 0.45, 0.2
TWO_NOTE_PRESS_SECONDS, SECOND_NOTE_SECONDS = 0.62, (0.5, 1.05)
# CartHorn.cs passes from the honk to the steady tone in the same way.
STEADY_AFTER_SECONDS, PASS_SECONDS = 0.18, 1 / 16


def sounding(samples: numpy.ndarray, rate: int) -> numpy.ndarray:
    wide = int(0.03 * rate)
    level = loudest(samples, wide)
    return samples[: int(numpy.nonzero(level > level.max() * 10 ** (-ENDS_BELOW_LOUDEST_DB / 20))[0][-1])]


def wound(samples: numpy.ndarray, rate: int) -> numpy.ndarray:
    """The recording's own way up and its own way down, with most of the long tone between them left out."""
    up, down, join = (int(seconds * rate) for seconds in KLAXON_SECONDS)
    share = numpy.linspace(0, 1, join)
    falls = sounding(samples, rate)[-down:].copy()
    falls[-join:] *= share[::-1]
    met = samples[up - join : up] * numpy.sqrt(1 - share) + falls[:join] * numpy.sqrt(share)
    return numpy.concatenate([samples[: up - join], met, falls[join:]])


def squeezed(samples: numpy.ndarray, rate: int) -> tuple[numpy.ndarray, numpy.ndarray]:
    """The first squeeze, and whole squeezes that go round in the recording's own time."""
    count, least, most = SQUEEZES
    level = loudest(samples, int(0.01 * rate))
    level = level - level.mean()
    apart = range(int(least * rate), int(most * rate), 48)
    period = apart[int(numpy.argmax([float(numpy.dot(level[:-gap], level[gap:])) / (len(level) - gap) for gap in apart]))]
    before = int(0.15 * rate)
    quietest = period * count - before + int(numpy.argmin(loudest(samples, int(0.01 * rate))[period * count - before : period * count]))
    rounds = samples[: period * count].copy()
    rounds[quietest:] *= numpy.linspace(1, 0, len(rounds) - quietest) ** 8
    return samples[: int(period * 0.9)], rounds


def swelled(samples: numpy.ndarray, rate: int) -> numpy.ndarray:
    opened, rise = samples.copy(), int(SOFT_IN_SECONDS * rate)
    opened[:rise] *= numpy.sin(numpy.linspace(0, numpy.pi / 2, rise)) ** 2
    return opened


def second_note(samples: numpy.ndarray, rate: int) -> numpy.ndarray:
    """The second note with its ringing out taken away again, so it can be held."""
    start, end = (int(seconds * rate) for seconds in SECOND_NOTE_SECONDS)
    note = samples[start:end]
    level = numpy.log(loudest(note, int(0.05 * rate)))
    slope, base = numpy.polyfit(numpy.arange(len(level)), level, 1)
    return note / numpy.exp(slope * numpy.arange(len(note)) + base)


def press(samples: numpy.ndarray, rate: int, seconds: float = PRESS_SECONDS, fade_seconds: float = PRESS_FADE_SECONDS) -> numpy.ndarray:
    kept, fade = samples[: int(seconds * rate)].copy(), int(fade_seconds * rate)
    kept[-fade:] *= numpy.cos(numpy.linspace(0, numpy.pi / 2, fade)) ** 2
    return kept


def held(samples: numpy.ndarray, rate: int, steady_from: float = STEADY_FROM_SECONDS) -> numpy.ndarray:
    """The steadiest stretch, joined where its end swings in step with its beginning."""
    join, search, wide = int(JOIN_SECONDS * rate), int(SEARCH_SECONDS * rate), int(0.05 * rate)
    middle = samples[int(steady_from * rate) :]
    head = middle[:join]
    starts = range(len(middle) - join - search, len(middle) - join)
    match = [float(numpy.dot(head, middle[at : at + join]) / (numpy.linalg.norm(middle[at : at + join]) + 1e-9)) for at in starts]
    end = starts[int(numpy.argmax(match))]
    share = numpy.linspace(0, 1, join)
    ring = middle[:end].copy()
    ring[:join] = head * share + middle[end : end + join] * (1 - share)
    return even(ring, rate) if len(ring) > 0.8 * rate else ring


def example(honk: numpy.ndarray, tone: numpy.ndarray, rate: int, seconds: float = 2.0) -> numpy.ndarray:
    count, start, pass_over = int(seconds * rate), int(STEADY_AFTER_SECONDS * rate), int(PASS_SECONDS * rate)
    level = numpy.clip((numpy.arange(count + pass_over) - start) / pass_over, 0, 1)
    level[count:] *= numpy.linspace(1, 0, pass_over)
    laid = numpy.resize(tone, len(level)) * level
    laid[: len(honk)] += honk * (1 - level[: len(honk)])
    return laid


def main() -> None:
    source, name = Path(sys.argv[1]), sys.argv[2]
    folder = Path(sys.argv[3]) if len(sys.argv) > 3 else AUDIO
    samples, rate = read(source)
    samples = trimmed(samples, rate)
    kind = sys.argv[4] if len(sys.argv) > 4 else ""
    is_soft = kind in ("soft", "two-note")
    ends = -KLAXON_SECONDS[1] if kind == "klaxon" else -0.05
    if kind == "squeezed":
        honk, tone = squeezed(samples, rate)
    elif kind == "two-note":
        honk, tone = press(swelled(samples, rate), rate, TWO_NOTE_PRESS_SECONDS, SOFT_OUT_SECONDS), held(second_note(samples, rate), rate, 0)
    else:
        tone = held(sounding(samples, rate)[: int(ends * rate)], rate)
        honk = wound(samples, rate) if kind == "klaxon" else press(swelled(samples, rate), rate, SOFT_PRESS_SECONDS, SOFT_OUT_SECONDS) if is_soft else press(samples, rate)
    loud = loudest(tone, int(LOUDEST_SECONDS * rate)).max()
    honk = honk * loud / loudest(honk, int(LOUDEST_SECONDS * rate)).max()
    gain = 10 ** (((SOFT_LUFS if is_soft else LUFS) - loudness(numpy.resize(tone, 3 * rate), rate)) / 20)
    honk, tone = honk * gain, tone * gain
    most = max(abs(honk).max(), abs(tone).max())
    if most > CEILING:
        honk, tone = honk * CEILING / most, tone * CEILING / most
    write(folder / f"{name}.wav", honk, rate)
    write(folder / f"{name}{"-held" if len(sys.argv) > 3 else "Held"}.wav", tone, rate)
    if len(sys.argv) > 3:
        write(folder / f"{name}-held-example.wav", example(honk, tone, rate), rate)
    print(f"{name}: held {len(tone) / rate:.2f} s, swings {swing_db(tone, rate, 0.1):.1f} dB, peak {max(abs(honk).max(), abs(tone).max()):.2f}")


if __name__ == "__main__":
    main()
