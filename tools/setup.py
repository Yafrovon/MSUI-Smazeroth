"""Build a local Nagrand installation from a user's TBC 2.4.3 client."""
import argparse
import json
import os
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
WORK = ROOT / "_work"


def run(*args):
    print(">", *args, flush=True)
    log = WORK / "setup.log"
    with log.open("ab") as output:
        result = subprocess.run(args, stdout=output, stderr=subprocess.STDOUT)
    if result.returncode:
        print("\n".join(log.read_text(encoding="utf-8", errors="replace").splitlines()[-15:]))
        raise SystemExit(f"Build failed. See {log}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("client", type=Path, help="Client folder containing Data, or Data itself")
    args = parser.parse_args()
    client = args.client.resolve()
    os.chdir(ROOT)
    if client.name.lower() == "data":
        client = client.parent
    data = client / "Data"
    if not data.is_dir() or not any(data.glob("*.[mM][pP][qQ]")):
        parser.error("Expected a 2.4.3 Data folder containing MPQ archives.")
    if (WORK / "game/hellfire/items.json").exists():
        parser.error("This checkout already has RPG data. Use a fresh clone for the arena setup.")
    saved = WORK / "client.txt"
    if saved.exists() and Path(saved.read_text(encoding="utf-8").strip()).resolve() != client:
        parser.error("This checkout contains another client's cache. Use a fresh clone.")
    try:
        import PIL
    except ImportError:
        parser.error("Install Pillow with python -m pip install Pillow")
    WORK.mkdir(exist_ok=True)
    saved.write_text(client.as_posix(), encoding="utf-8")
    (WORK / "setup.log").write_text("")
    ready = WORK / "arena.ready"
    ready.unlink(missing_ok=True)
    run("dotnet", "build", "godot/Legends.csproj")
    run("dotnet", "build", "src/Legends.Bake", "-c", "Release", "-o", "_work/bin/bake")

    def bake(command, *args):
        run("dotnet", "_work/bin/bake/Legends.Bake.dll", command, data, *args)

    def pack(command, output, *args):
        run("dotnet", "_work/bin/bake/Arpg.PackBuilder.dll", command,
            "--client-data", data, "--output", "_work/" + output, *args, "--force")

    bake("arena", "_work")
    bake("gear", "_work/recipes", "_work/packs/arena-gear")
    coverage = json.loads((WORK / "packs/arena-gear.coverage.json").read_text())
    if coverage["failures"]:
        raise SystemExit("Incomplete equipment. See _work/packs/arena-gear.coverage.json.")
    bake("bodies", "_work/packs/heroes")
    pack("vanilla-creatures", "packs/mounts", "--displays", "14583,14573,14578,10670,18696,14347,14374,14331,17063,14339,4588,4589")
    pack("vanilla-creatures", "packs/spirits", "--displays", "5233,9562,16502,16503,16504,16505,16880,18088,18736,18812,18849,21026")
    pack("vanilla-creatures", "packs/friends", "--displays", "5305,9492,20007,20964,14559,616,169,1912,14255,4162,4449,2346,2281,892,15374,1923,860,15364,1917,19585,21322,1229")
    bake("sounds", "data/sounds.json", "_work/sounds")
    bake("sounds", "data/class-sounds.json", "_work/sounds/classes")
    for tool in ("icons", "effects", "arena"):
        run(sys.executable, "-X", "utf8", f"tools/{tool}.py")
    pack("vanilla-world", "world/nagrand", "--map", "PVPZone05", "--all")
    for path in ("game/misc/FRIZQT__.TTF", "game/things/7031.glb", "game/things/7032.glb",
                 "world/nagrand/world.json", "sounds/alive.json"):
        if not (WORK / path).is_file():
            raise SystemExit(f"Missing {path}. Check the client installation.")
    effects = json.loads((WORK / "game/effects.json").read_text())
    if not effects["models"] or not effects["spells"]:
        raise SystemExit("No spell effects were extracted.")
    ready.write_text("2.4.3\n")
    print("Arena ready. Start Play.cmd.")


if __name__ == "__main__":
    main()
