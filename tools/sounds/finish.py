import wave
from pathlib import Path

import numpy

ONSET_BELOW_PEAK_DB = 26
KEEP_BEFORE_ONSET_SECONDS = 0.004
FADE_IN_SECONDS = 0.002
FADE_OUT_SECONDS = 0.04
WINDOW_SECONDS = 0.005
LOUDEST_SECONDS = 0.1


def read(path: Path) -> tuple[numpy.ndarray, int]:
    with wave.open(str(path), "rb") as handle:
        samples = numpy.frombuffer(handle.readframes(handle.getnframes()), dtype=numpy.int16)
        return samples.astype(numpy.float64) / 32768, handle.getframerate()


def write(path: Path, samples: numpy.ndarray, rate: int) -> None:
    with wave.open(str(path), "wb") as handle:
        handle.setnchannels(1)
        handle.setsampwidth(2)
        handle.setframerate(rate)
        handle.writeframes(numpy.clip(numpy.round(samples * 32768), -32768, 32767).astype(numpy.int16).tobytes())


def silent(path: Path) -> bool:
    return not read(path)[0].any()


def loudest(samples: numpy.ndarray, window: int) -> numpy.ndarray:
    padded = numpy.concatenate([samples**2, numpy.zeros(max(0, window - len(samples)))])
    return numpy.sqrt(numpy.convolve(padded, numpy.ones(window) / window, "valid"))


def cut_low(samples: numpy.ndarray, rate: int, below_hz: float) -> numpy.ndarray:
    spectrum = numpy.fft.rfft(samples)
    frequencies = numpy.fft.rfftfreq(len(samples), 1 / rate)
    spectrum *= numpy.clip((frequencies - below_hz * 0.7) / (below_hz * 0.3), 0, 1)
    return numpy.fft.irfft(spectrum, len(samples))


def trimmed(samples: numpy.ndarray, rate: int) -> numpy.ndarray:
    levels = loudest(samples, int(WINDOW_SECONDS * rate))
    onset = int(numpy.argmax(levels > levels.max() * 10 ** (-ONSET_BELOW_PEAK_DB / 20)))
    kept = samples[max(0, onset - int(KEEP_BEFORE_ONSET_SECONDS * rate)) :].copy()
    fade_in, fade_out = int(FADE_IN_SECONDS * rate), int(FADE_OUT_SECONDS * rate)
    kept[:fade_in] *= numpy.linspace(0, 1, fade_in)
    kept[-fade_out:] *= numpy.linspace(1, 0, fade_out)
    return kept


# a hit has to sound the moment it lands, and one take must not stand out of the others
def finish_takes(paths: list[Path], cut_below_hz: float | None) -> None:
    takes = []
    for path in paths:
        samples, rate = read(path)
        takes.append((path, trimmed(cut_low(samples, rate, cut_below_hz) if cut_below_hz else samples, rate), rate))
    levels = [loudest(samples, int(LOUDEST_SECONDS * rate)).max() for _, samples, rate in takes]
    for (path, samples, rate), level in zip(takes, levels):
        write(path, samples * min(levels) / level, rate)
