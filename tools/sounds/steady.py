"""Loops that hold one level: a clip's own tones and noise laid out again with no swell and no seam."""
import numpy

WELCH = 32768
TONE_ABOVE_NOISE = 6
TONE_REACH = 6
NOISE_WINDOW = 61
EVEN_SECONDS = 0.35


def average_power(samples: numpy.ndarray) -> numpy.ndarray:
    size = min(WELCH, len(samples))
    around = numpy.concatenate([samples, samples[:size]])
    window = numpy.hanning(size)
    pieces = [numpy.abs(numpy.fft.rfft(around[start : start + size] * window)) ** 2 for start in range(0, len(samples), size // 4)]
    return numpy.mean(pieces, axis=0) / (window**2).sum() / size * 2


def tones_and_noise(samples: numpy.ndarray, rate: int) -> tuple[list[tuple[float, float]], numpy.ndarray]:
    power = average_power(samples)
    half = NOISE_WINDOW // 2
    padded = numpy.pad(power, half, mode="edge")
    noise = numpy.median(numpy.lib.stride_tricks.sliding_window_view(padded, NOISE_WINDOW), axis=1)
    tones, left, hertz = [], power.copy(), rate / (2 * (len(power) - 1))
    while True:
        peak = int(numpy.argmax(left / (noise + 1e-15)))
        if left[peak] < TONE_ABOVE_NOISE * noise[peak] or len(tones) >= 60:
            break
        low, high = max(0, peak - TONE_REACH), peak + TONE_REACH + 1
        extra = numpy.clip(power[low:high] - noise[low:high], 0, None).sum()
        tones.append((peak * hertz, float(numpy.sqrt(2 * extra))))
        left[low:high] = 0
    return tones, noise


def lay_out(tones: list[tuple[float, float]], noise: numpy.ndarray, rate: int, seconds: float, seed: int = 1) -> numpy.ndarray:
    """Every tone runs whole turns in the loop and the noise is made round, so the end is the beginning."""
    count = int(rate * seconds)
    pick = numpy.random.default_rng(seed)
    time = numpy.arange(count) / count
    made = numpy.zeros(count)
    for hertz, height in tones:
        made += height * numpy.sin(2 * numpy.pi * (round(hertz * seconds) * time + pick.random()))
    at = numpy.fft.rfftfreq(count, 1 / rate)
    density = numpy.interp(at, numpy.linspace(0, rate / 2, len(noise)), noise) * (len(noise) - 1) * 2 / count
    made += numpy.fft.irfft(numpy.sqrt(density / 2) * numpy.exp(2j * numpy.pi * pick.random(len(at))) * count, count)
    return even(made - made.mean(), rate)


def levels(samples: numpy.ndarray, rate: int, seconds: float) -> numpy.ndarray:
    """The level round every sample, the loop taken as a ring."""
    count, wide = len(samples), int(rate * seconds)
    total = numpy.cumsum(numpy.concatenate([[0], numpy.concatenate([samples[-wide:], samples, samples[:wide]]) ** 2]))
    middle = numpy.arange(count) + wide
    return numpy.sqrt((total[middle + wide // 2] - total[middle - wide // 2]) / (wide // 2 * 2))


def even(samples: numpy.ndarray, rate: int) -> numpy.ndarray:
    level = levels(samples, rate, EVEN_SECONDS)
    return samples * numpy.sqrt((samples**2).mean()) / numpy.maximum(level, 1e-9)


def swing_db(samples: numpy.ndarray, rate: int, seconds: float = 0.4) -> float:
    level = levels(samples, rate, seconds)
    return float(20 * numpy.log10(level.max() / level.min()))
