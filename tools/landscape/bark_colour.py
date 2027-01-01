"""The colours of oak bark, shared by the oaks' own pages (oak_wood.py) and the strip distant oaks wear (ground_textures.py)."""
import numpy as np

CRACK, RIDGE, WORN, YOUNG = (60, 52, 43), (112, 102, 88), (126, 117, 103), (106, 97, 83)
MOSS = (92, 104, 60)


def mix(first, second, share):
    share = np.asarray(share)[..., None]
    return np.asarray(first, dtype=float) * (1 - share) + np.asarray(second, dtype=float) * share


def bark_colour(height, hollow, lit, tone, moss, young):
    """`height`, `moss` and `young` run from 0 to 1, `tone` is even noise, `lit` runs from -1 in shade to 1."""
    colour = mix(CRACK, RIDGE, np.clip(height * 1.1, 0, 1))
    colour = mix(colour, WORN, np.clip(height - 0.72, 0, 0.28) * 2.6)
    colour = mix(colour, YOUNG, 0.35 * young)
    colour = mix(colour, MOSS, 0.55 * moss)
    light = (1 + 0.055 * np.clip(tone, -2, 2)) * np.clip(1.04 - 0.75 * hollow, 0.6, 1.04) * (1 + 0.34 * lit)
    warmth = 0.008 * np.clip(tone, -2, 2)[..., None] * np.array((1, 0, -1))
    return np.clip(colour * light[..., None] * (1 + warmth), 0, 255)
