"""Build Passage using a clean copy of Tushonka Mapping SDK. Does not install into SPT."""
from pathlib import Path
import argparse, csv, gzip, hashlib, json, math, os, shutil, subprocess, sys, zipfile

ROOT = Path(__file__).resolve().parent
TEMP = ROOT / ".build"
PRJ = TEMP / "Unity"
DIST = ROOT / "dist"
SDK_COMMIT = "033b527ba28908ae962da89d72622154215090f1"
UNITY = "2022.3.43f1"
VERSION = "0.8.3"
PREFIX = "Passage-" + VERSION
SDK_FILES = ("Audio", "Files", "Index", "Models", "Scripts", "TypeTrees")
PLUGIN_FILES = ("anchors63.tsv", "placement.json", "requests.txt", "scene-links.tsv",
                "SDK-LICENSE", "surface63.tsv", "wet63.tsv")
BUNDLES = ("passazh.bundle", "passazh_scenes.bundle", "passazh_audio/passazh.audiobakedata")

def require(condition, message):
    if not condition:
        raise RuntimeError(message)

def read(file):
    return json.loads(file.read_bytes())

def sha(file):
    with file.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()

def run(*cmd, cwd=ROOT):
    subprocess.run([str(x) for x in cmd], cwd=cwd, check=True)

def write_json(path, data):
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

def materialize():
    assets = PRJ / "Assets"
    for entry in read(ROOT / "Packed/index.json"):
        target = (assets / entry["file"]).resolve()
        require(target.is_relative_to(assets.resolve()), "Invalid packed path")
        target.parent.mkdir(parents=True, exist_ok=True)
        for part in entry["parts"]:
            source = (ROOT / "Packed" / part).resolve()
            require(source.is_relative_to((ROOT / "Packed").resolve()), "Invalid part name")
            # Each file is stored as one independent gzip stream.
            require(len(entry["parts"]) == 1, "Unsupported split stream")
            with gzip.open(source, "rb") as compressed, target.open("xb") as expanded:
                shutil.copyfileobj(compressed, expanded, 1024 * 1024)
        require(target.stat().st_size == entry["length"] and sha(target) == entry["sha256"],
                "Corrupt Unity asset " + entry["file"])

def prepare(sdk):
    commit = subprocess.check_output(["git", "-C", str(sdk), "rev-parse", "HEAD"], text=True).strip()
    require(commit == SDK_COMMIT, "Use Tushonka Mapping SDK tag 1.9.3 at " + SDK_COMMIT)
    src = sdk / "Unity/TushonkaMappingSDK"
    require((src / "Assets/TarkovSDK/Editor/TarkovMapBuilder.cs").is_file(), "Missing SDK project")
    require(not PRJ.exists() and not (TEMP / "readers").exists() and not (TEMP / "bundles").exists(),
            "Use a fresh checkout or move the previous .build folder aside before rebuilding.")
    TEMP.mkdir(exist_ok=True)
    for name in ("Packages", "ProjectSettings", "Assets/TarkovSDK", "Assets/Resources"):
        shutil.copytree(src / name, PRJ / name)
    for name in ("TarkovSDK.meta", "Resources.meta"):
        shutil.copy2(src / "Assets" / name, PRJ / "Assets" / name)
    shutil.copytree(ROOT / "Assets", PRJ / "Assets", dirs_exist_ok=True)
    for script in sorted((ROOT / "tools").glob("Passazh*.cs")):
        shutil.copy2(script, PRJ / "Assets/Editor")
    # Keep the editor's static footprints and the client's support sizes identical.
    shutil.copy2(ROOT / "Runtime/Contact104.cs", PRJ / "Assets/Editor")
    materialize()
    readers = TEMP / "readers"
    readers.mkdir()
    for key in SDK_FILES:
        name = "TarkovGame" + key + ".cs"
        text = (src / "Assets/TarkovSDK/Editor" / name).read_text(encoding="utf-8-sig")
        if key == "Index":
            declaration = "public sealed class GameSceneTree"
            require(text.count(declaration) == 1, "Unsupported SDK scene reader")
            text = text.replace(declaration, "public sealed partial class GameSceneTree")
        (readers / name).write_text(text, encoding="utf-8", newline="\n")
    run("git", "apply", "--no-index", "--directory=.build/readers", "tools/TarkovGameModels.patch",
        "tools/TarkovGameFiles.patch")
    require("Normal27" in (readers / "TarkovGameModels.cs").read_text(encoding="utf-8"),
            "The local SDK reader patch was not applied")

def unity_build(editor):
    log = TEMP / "unity.log"
    print("Unity import and SDK build. Log:", log, flush=True)
    run(editor, "-batchmode", "-nographics", "-quit", "-projectPath", PRJ, "-buildTarget",
        "Win64", "-executeMethod", "PassazhBuild.Build", "-logFile", log)
    data = log.read_text(encoding="utf-8-sig", errors="replace")
    require(f"PASSAZH {VERSION} BUILT" in data and "Shader error in" not in data and "error CS" not in data,
            "Incomplete Unity build. Inspect " + str(log))
    print(next(s for s in data.splitlines() if s.startswith("PASSAZH CHECK")))

def runtime(game):
    for project in ("Runtime/Passage.csproj", "Server/PassazhLoot.csproj"):
        run("dotnet", "build", project, "-c", "Release", "-p:GameRoot=" + str(game),
            "--nologo", "-v:q")

def check_loot(points):
    require(len({x["Id"] for x in points}) == len(points) == 580, "Unexpected or duplicate loot markers")
    prefix = "Passage b:11-"
    room = {x["Id"][len(prefix):].split()[0]: x for x in points if x["Id"].startswith(prefix)}
    require(sum(bool(p['AlwaysSpawn']) for p in points) == 1 and
            abs(sum(float(p['Probability']) for p in points) - 75) < .005, "Unexpected loot budget")
    for p in points:
        require(p["Items"] and 0 < p["Probability"] <= 1 and p["UseGravity"],"Bad loose point " + p["Id"])
    # These are CML weights calibrated for the 580-point pool.
    rates = {'A': (3, 0.88468), 'B': (2, 0.70983), 'C': (4, 0.4384), 'D': (4, 0.18186), 'E': (2, 0.15994), 'F': (1, 0.04641)}
    expected = {group + str(i+1): rate for group, (count, rate) in rates.items() for i in range(count)}
    require(room.keys() == expected.keys() and sum(x["Id"].startswith(prefix) for x in points) == 16,
            "Expected 16 distinct marked room slots")
    for name, point in room.items():
        require(point["Probability"] == expected[name] and not point["AlwaysSpawn"]
                and point["UseGravity"] and not point["RandomRotation"], "Invalid marked spawn " + name)
        options = point["Items"]
        require(options and len({v["Template"] for v in options}) == len(options)
                and all(len(v["Template"]) == 24 and all(c in "0123456789abcdef" for c in v["Template"])
                        and v["Weight"] > 0 and v["StackCount"] > 0 for v in options),
                "Invalid marked loot pool " + name)
    # Match the tabletop and notebook colliders created in PassazhContacts.
    props = {row[3]: row for line in (ROOT / "Data/anchors63.tsv").read_text(encoding="utf-8-sig").splitlines()
             if len(row := line.split("\t")) == 16 and row[3] in ("Watch_0", "Watch_13")}
    for name, anchor in (("D1", "Watch_0"), ("D2", "Watch_0"), ("E1", "Watch_13")):
        row = props[anchor]
        pos = room[name]["Position"]
        x, y, z, yaw, width, depth, height = map(float, row[5:12])
        dx, dz = pos["x"] - x, pos["z"] - z
        c, s = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
        require(abs(dx*c - dz*s) < width/2 and abs(dx*s + dz*c) < depth/2
                and 0 < pos["y"] - (y + height) < .08, f"{name} must land on {anchor}")

def check_exits(exits):
    walking = {"Passage_Square", "Passage_East", "Passage_Rear"}
    vehicle = "Passage_ServiceVEx"
    expected = walking | {vehicle}
    require(len(exits) == read(ROOT / "Server/base.json")["exit_count"] == len(expected)
            and {exit["Name"] for exit in exits} == expected, "Unexpected or duplicate extraction points")
    require(expected <= read(ROOT / "Server/locale.json")["Keys"].keys(), "Missing extraction name")
    for point in exits:
        car = point["Name"] == vehicle
        fields = {"Chance": 100, "ExfiltrationTime": 60 if car else 8,
                  "PlayersCount": 4 if car else 0, "Count": 5000 if car else 0}
        fields.update({key + "PVE": value for key, value in list(fields.items())})
        fields.update(EntryPoints="Main", ExfiltrationType="SharedTimer" if car else "Individual",
                      PassageRequirement="TransferItem" if car else "None",
                      Id="5449016a4bdc2d6f028b456f" if car else "", RequirementTip="EXFIL_Item" if car else "")
        for key, value in fields.items():
            require(point.get(key) == value, f"Unexpected {key} for {point['Name']}")

def check_spawns(points, settings):
    # Each launch uses one of these alternatives, not all five slots of a group.
    with (ROOT / "Assets/Editor/starts.tsv").open(encoding="utf-8-sig", newline="") as src:
        layout = list(csv.DictReader(src, delimiter="\t"))
    starts = {s["id"]: s for s in layout}
    require(len(layout) == len(starts) == len(points) == 105 and
            {pt["Id"] for pt in points} == set(starts), "Spawn IDs differ from the scene plan")
    position = lambda pt: tuple(pt["Position"][a] for a in "xyz")
    players = [pt for pt in points if pt["Categories"] == ["Player"]]
    require(len(players) == 30 and all(pt["Sides"] == ["Pmc"] and pt["Infiltration"] == "Main"
                                       for pt in players), "Invalid solo entrances")
    groups = {}
    for pt in points:
        row = starts[pt["Id"]]
        seed = tuple(float(row[k]) for k in "xyz")
        require(pt["Categories"] == [row["role"]] and row["name_ru"] and row["landmark"]
                and math.dist(seed, position(pt)) < .43
                and abs((pt["Rotation"] - float(row["yaw"]) + 180) % 360 - 180) < .1,
                "Invalid start " + pt["Id"])
        if row["role"] == "Player":
            group = groups.setdefault(row["area"], {})
            require(all(math.dist(position(pt), other) >= 1.4 for other in group.values()),
                    "Overlapping alternatives " + pt["Id"])
            group[row["slot"]] = position(pt)
    require(len(groups) == 6 and all(set(group) == set("12345") for group in groups.values()),
            "Expected six labelled groups of five")
    positions = []
    for category, sides, count, distance in (("BotPmc", ["All"], 35, 35), ("Bot", ["Savage"], 40, 26)):
        chosen = [pt for pt in points if pt["Categories"] == [category]]
        require(len(chosen) == count, "Unexpected number of " + category + " starts")
        for pt in chosen:
            pos = position(pt)
            require(pt["BotZoneName"] == "ZoneMain" and pt["Sides"] == sides
                    and all(math.dist(pos, position(entry)) >= distance for entry in players)
                    and all(math.dist(pos, v) >= 5 for v in positions),
                    "Invalid spawn " + pt["Id"])
            positions.append(pos)
    bosses = settings["BossLocationSpawn"]
    require(len(bosses) == 6 and {x["BossName"]: x["BossChance"] for x in bosses
            if x["BossName"].startswith("boss")} == {"bossKilla": 40, "bossTagilla": 30},
            "Unexpected boss configuration")
    # Keep EFT's start-wave flags for profile loading and squad placement.
    # PassazhBossFloors schedules character creation on the playable raid clock.
    require(all(b["Time"] == -1 and b["Delay"] == 0 and not b["RandomTimeSpawn"]
                and b["BossZone"] == "ZoneMain" and not b["TriggerName"] for b in bosses),
            "Unexpected timing or trigger for a starting group")
    for role in ("pmcUSEC", "pmcBEAR"):
        squads = [x for x in bosses if x["BossName"] == role]
        require(sorted((x["BossChance"], x["BossEscortAmount"]) for x in squads) ==
                [(75, "0,0,0,1"), (100, "1")] and all(
                    x["Time"] == -1 and x["BossZone"] == "ZoneMain" and x["BossEscortType"] == role
                    and not x["TriggerName"] and not x["Supports"] for x in squads),
                "Unexpected start groups for " + role)
    waves = settings["waves"]
    require(settings["OldSpawn"] and settings["OfflineOldSpawn"] and
            not settings["NewSpawn"] and not settings["OfflineNewSpawn"] and len(waves) == 8,
            "Expected eight scheduled Scav waves only")
    end = min(settings["BotStop"], 60 * settings["EscapeTimeLimitPVE"])
    previous = -2
    for i, wave in enumerate(waves):
        require(wave["number"] == i and wave["WildSpawnType"] == "assault"
                and wave["BotSide"] == "Savage" and wave["SpawnPoints"] == "ZoneMain"
                and 0 < wave["slots_min"] < wave["slots_max"]
                and previous < wave["time_min"] <= wave["time_max"] < end
                and (wave["time_max"] == -1 if i == 0 else wave["time_min"] > 0),
                "Invalid Scav wave " + str(i))
        previous = wave["time_max"]

def package():
    maps = TEMP / "bundles/maps"
    export = read(maps / "passazh/sdk_export.json")
    require(export["MapId"] == "passazh", "Unexpected SDK map")
    check_exits(export["Exits"])
    check_spawns(export["SpawnPointParams"], read(ROOT / "Server/base.json"))
    bindings = read(ROOT / "Assets/Editor/Bindings.json")
    expected = {b["id"]:b["template"] for b in bindings}
    corpses = {b["anchor"] for b in bindings if b["kind"] == "corpse"}
    require(corpses == {"After_41","W81_09_025","Hub81_15","Late82_14","Late82_13","Late82_15"}
            and all(b["anchor"] != "Watch_25" and b["zone"] != "b:11"
                    and "bagdead" not in b["model"].lower() for b in bindings), "Wrong bodies")
    registered = export["Containers"]
    require(len(registered) == len(expected) == len(bindings) == 150 and
            len(export["ContainerGroups"]) == 4 and
            sum(1 for c in registered if c["AlwaysSpawn"]) == 73 and
            all(c["AlwaysSpawn"] == (not c["Group"]) and c["Probability"] == (.5 if c["Group"] else 1) for c in registered) and
            expected == {c["Id"]:c["Template"] for c in registered}, "Wrong search bindings")
    export["LootSpawns"] = read(ROOT / "Server/LootSpawns.json")
    check_loot(export["LootSpawns"])
    write_json(TEMP / "sdk_export.json", export)
    files = {}
    server = "SPT_Runtime/user/mods/CustomMapLoader/maps/passazh/"
    for name in ("base.json", "locale.json", "menu.json"):
        files[server + name] = ROOT / "Server" / name
    menu = read(ROOT / "Server/menu.json")
    require(menu["TimeSelection"] is False, "Passage only supports the 15:28 raid")
    preview = menu["Preview"]
    require(preview == Path(preview).name and preview.endswith(".png"), "Invalid preview filename")
    files[server + "images/" + preview] = ROOT / "Server/images" / preview
    files[server + "sdk_export.json"] = TEMP / "sdk_export.json"
    files["SPT_Runtime/user/mods/PassazhLoot/PassazhLoot.dll"] = ROOT / "Server/bin/Release/net10.0/PassazhLoot.dll"
    for name in BUNDLES:
        files["BepInEx/plugins/CustomMapLoader/bundles/maps/" + name] = maps / name
    plugin = "BepInEx/plugins/Passage/"
    files[plugin + "Passage.Runtime.dll"] = ROOT / "Runtime/bin/Release/netstandard2.1/Passage.Runtime.dll"
    for name in PLUGIN_FILES:
        files[plugin + name] = ROOT / "Data" / name
    require(len(files) == 17 and all(f.is_file() and f.stat().st_size for f in files.values()),
            "Missing build outputs")
    # Keep the installation manifest limited to the files installed in SPT.
    manifest = TEMP / "files.json"
    write_json(manifest, {name: sha(file) for name, file in sorted(files.items())})
    files["Passage/files.json"] = manifest
    for plan in ("Passage-Overview.jpg", "Passage-Basement.jpg"):
        files["Passage/" + plan] = ROOT / "docs" / plan
    sums = TEMP / "SHA256SUMS.txt"
    sums.write_text("".join(f"{sha(file)}  {name}\n" for name, file in sorted(files.items())),
                    encoding="ascii", newline="\n")
    files["Passage/SHA256SUMS.txt"] = sums
    DIST.mkdir(exist_ok=True)
    package = DIST / (PREFIX + ".zip")
    require(not package.exists(), "Move the existing ZIP before packaging again")
    with zipfile.ZipFile(package, "x", zipfile.ZIP_DEFLATED, compresslevel=5) as archive:
        for name, file in sorted(files.items()):
            archive.write(file, name)
    with zipfile.ZipFile(package) as archive:
        require(set(archive.namelist()) == set(files) and archive.testzip() is None, "ZIP check failed")
    print(f"Verified {len(files)} files:", package)
    print("Archive SHA-256:", sha(package))

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sdk", type=Path, required=True, help="Root of the Tushonka Mapping SDK Git checkout")
    parser.add_argument("--game", type=Path, required=True, help="Local SPT installation with BepInEx")
    parser.add_argument("--unity", type=Path, default=Path(os.environ.get("ProgramFiles", "C:/Program Files")) /
                        "Unity/Hub/Editor" / UNITY / "Editor/Unity.exe")
    parser.add_argument("--prepare-only", action="store_true", help="Create a disposable editor project and stop")
    args = parser.parse_args()
    require(sys.version_info >= (3, 11), "Python 3.11 or newer is required")
    require((args.game / "EscapeFromTarkov_Data/Managed/Assembly-CSharp.dll").exists()
            and (args.game / "BepInEx/core/BepInEx.dll").exists(), "Invalid SPT installation")
    require(args.prepare_only or args.unity.is_file(), "Use --unity to specify Unity.exe")
    prepare(args.sdk.resolve())
    if args.prepare_only:
        print("Prepared project:", PRJ)
        return
    runtime(args.game.resolve())
    unity_build(args.unity.resolve())
    package()

if __name__ == "__main__":
    main()
