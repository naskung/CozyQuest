#!/usr/bin/env python3
"""Cuts downloaded sounds into the game's takes: mono, trimmed, faded, levelled, saved as .ogg, listed in the folder's
manifest.json (the sets VillageBuilder.Audio loads into the sound bank). One tool for every batch of new sounds.

    python3 Documentation/Tools/cut_sounds.py recipe.json

A recipe (JSON):
    {"out": "Assets/CozyQuest/Imported/Freesound",          the folder with Audio/ and manifest.json
     "sets": [{"name": "Bow shot",                           the set's name; its files are "Bow shot 01.ogg"…
               "peak": -1,                                   the takes' loudest point, dB (default -1)
               "takes": [{"src": "dl/394180.mp3"},                       the whole file, its silence trimmed
                         {"src": "dl/384917.mp3", "start": .8, "end": 1.4},   a stretch of it, seconds
                         {"src": "dl/521242.mp3", "hits": 3, "length": .35}]}]}  its loudest hits, each this long

Sources must be checked first (licence on their own page) and credited in the folder's README.md. Needs numpy and
soundfile (libsndfile 1.1+ reads mp3 and writes ogg).
"""
import json, os, sys
import numpy as np
import soundfile as sf

FADE_IN, FADE_OUT = .004, .03


def load(path):
    a, sr = sf.read(path, always_2d=True)
    return a.mean(1), sr


def trim(m, sr, floor_db=-45.0, pad=.01):
    """Drops the silence before and after: below floor_db under the loudest point."""
    env = np.abs(m)
    keep = np.where(env > env.max() * 10 ** (floor_db / 20))[0]
    if len(keep) == 0:
        return m
    a, b = max(0, keep[0] - int(pad * sr)), min(len(m), keep[-1] + int(pad * sr))
    return m[a:b]


def hits(m, sr, count, length, apart=None, pre=.015):
    """The loudest separate hits: windows of `length` seconds starting just before each of the `count` strongest onsets,
    at least `apart` seconds from one another (default: the length)."""
    apart = apart or length
    win = max(1, int(.01 * sr))
    env = np.sqrt(np.convolve(m ** 2, np.ones(win) / win, "same"))
    rise = np.maximum(0, np.diff(env, prepend=env[0]))
    order = np.argsort(rise)[::-1]
    chosen = []
    for i in order:
        if len(chosen) >= count:
            break
        if all(abs(i - c) > apart * sr for c in chosen):
            chosen.append(i)
    takes = []
    for c in sorted(chosen):
        a = max(0, c - int(pre * sr))
        takes.append(m[a:a + int(length * sr)])
    return takes


def finish(m, sr, peak_db):
    """Faded at both ends and levelled to its peak."""
    m = m.copy()
    n_in, n_out = min(len(m), int(FADE_IN * sr)), min(len(m), int(FADE_OUT * sr))
    if n_in: m[:n_in] *= np.linspace(0, 1, n_in)
    if n_out: m[-n_out:] *= np.linspace(1, 0, n_out)
    top = np.abs(m).max()
    return m * (10 ** (peak_db / 20) / top) if top > 0 else m


def cut(recipe):
    out = recipe["out"]
    os.makedirs(os.path.join(out, "Audio"), exist_ok=True)
    manifest_path = os.path.join(out, "manifest.json")
    manifest = json.load(open(manifest_path)) if os.path.exists(manifest_path) else {"sets": []}
    for spec in recipe["sets"]:
        peak = spec.get("peak", -1.0)
        made = []
        for take in spec["takes"]:
            m, sr = load(take["src"])
            if "hits" in take:
                pieces = hits(m, sr, take["hits"], take["length"], take.get("apart"))
            else:
                a, b = take.get("start", 0.0), take.get("end")
                piece = m[int(a * sr): int(b * sr) if b else len(m)]
                pieces = [piece if "start" in take else trim(piece, sr)]
            for p in pieces:
                if "length" in take and "hits" not in take:
                    p = p[: int(take["length"] * sr)]
                name = "%s %02d.ogg" % (spec["name"], len(made) + 1)
                sf.write(os.path.join(out, "Audio", name), finish(trim(p, sr) if "hits" in take else p, sr, peak), sr, format="OGG", subtype="VORBIS")
                made.append(name)
        manifest["sets"] = [s for s in manifest["sets"] if s["name"] != spec["name"]] + [{"name": spec["name"], "files": made}]
        print("%-16s %d takes" % (spec["name"], len(made)))
    json.dump(manifest, open(manifest_path, "w"), indent=1)


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    cut(json.load(open(sys.argv[1])))
