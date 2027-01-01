# python tools/sounds/generate.py [name ...]
import json
import subprocess
import sys
from pathlib import Path

from finish import finish_takes, silent

WORLD = Path(__file__).resolve().parents[2]
MANIFEST = Path(__file__).with_name("sounds.json")
AUDIO = WORLD / "Assets/TestField/Audio/Everywhere"
KIT_SOUND = WORLD / "page/node_modules/altspacevr-kit/tools/sound.py"


def take_files(name: str, sound: dict) -> list[Path]:
    takes = sound.get("takes", 1)
    return [AUDIO / (f"{name}{take + 1}.wav" if takes > 1 else f"{name}.wav") for take in range(takes)]


def make(sound: dict, out: Path, tool: Path) -> None:
    command = [sys.executable, str(tool), "sfx", sound["prompt"], str(out), "--seconds", str(sound["seconds"]),
               "--influence", str(sound.get("influence", 0.4)), "--kind", sound["kind"]]
    if sound.get("loop"):
        command.append("--loop")
    subprocess.run(command, check=True)


def main() -> None:
    sounds = json.loads(MANIFEST.read_text(encoding="utf-8"))
    wanted = sys.argv[1:] or list(sounds)
    unknown = [name for name in wanted if name not in sounds]
    if unknown:
        sys.exit(f"generate: {', '.join(unknown)} not in {MANIFEST.name}. Add a prompt there first.")
    if not KIT_SOUND.exists():
        sys.exit(f"generate: {KIT_SOUND} is missing. Run  npm ci  in page/ first.")
    AUDIO.mkdir(parents=True, exist_ok=True)
    for name in wanted:
        takes = take_files(name, sounds[name])
        # a take that sounds is kept: delete the file to make it again
        missing = [out for out in takes if not out.exists() or silent(out)]
        for out in missing:
            make(sounds[name], out, KIT_SOUND)
        if missing and sounds[name]["kind"] == "oneshot":
            finish_takes(takes, sounds[name].get("cut_below_hz"))


if __name__ == "__main__":
    main()
