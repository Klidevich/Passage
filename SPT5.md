# Passage 0.8.7 on SPT 5.0.1

This branch builds the client and the loot server mod for the Windows x64, IL2CPP version of SPT. The map uses the original internal ID `passazh` and the existing mod GUID `com.klidedemana.passage`. Keep your 4.x installation separate.

## Requirements

- SPT 5.0.1 (`e29211c`) with EFT 1.3.5.1.48982 and Unity 6000.5.7f1. Launch the client once to populate `BepInEx/interop`.
- Install both the client and server from [CustomMapLoader 2.0.0](https://github.com/ReplayDEVYT/TushonkaMappingSDK/releases/tag/2.0.0). Both components are distributed separately from Passage. The SPT 5 test build of the loader (1.10.0) is also supported.
- .NET 10 SDK, Git, Python 3.11 or newer and `UnityPy==1.25.4`.
- A clean [TushonkaMappingSDK checkout](https://github.com/ReplayDEVYT/TushonkaMappingSDK/tree/033b527ba28908ae962da89d72622154215090f1) at `033b527ba28908ae962da89d72622154215090f1` for the reader source files. This is separate from the loader port.
- The original [Passage-0.8.3.zip](https://github.com/Klidevich/Passage/releases/download/v0.8.3-beta/Passage-0.8.3.zip) release with SHA-256 `5e6bd6b5ad8ad70bdf0057b4f3ca260c0d72a552dce02ca28825a23f973a0750` for the map assets, audio, metadata and plans.

## Interior placement and visibility

The client loads the 434 new interior placements from the `P165_` rows in `Data/scene-links.tsv`. Each row references an asset in the local EFT installation. Keep this table and `Data/anchors63.tsv` in sync with the runtime DLL when testing or updating the map.

On the supported client, search the raid log for `P165 placed=434/434`, `failed=0` and `interiors=484/484`. The placement count includes multipart models, so the renderer count is higher. The middle skybridge should have a clear central lane in both directions. Check that the closed cabinets on the west bridge are still visible through a magnified optic.

## Game audio

Passage resolves its door and environmental sounds from the local EFT installation when the map loads. The client uses the SDK audio reader and Unity's audio loader. The release archive contains no exported EFT sound banks.

On the supported client, the BepInEx log should show `Passage EFT audio doors=134/134 day/night=7 wind=35 rain=21 local=54 missing=0`. The roof pass disables four of those door components, leaving 130 active. If the log lists missing clips, check the installed EFT build before reporting the clip names and the door location.

## Build from the repository root

```powershell
python -m venv .build/venv
.build/venv/Scripts/python.exe -m pip install UnityPy==1.25.4
```

Substitute your paths in the commands below. Build the Unity 6 bundles first. Then `build501.py` generates the scene readers in `.build/readers`, compiles both .NET projects, stages the map in `.build/spt501` and checks each payload file after packing. Use `--stage-only` for local tests. Use `--reuse-readers` only after a full build with unchanged reader inputs.

The output is `dist/Passage-0.8.7-SPT-5.0.1.zip` and a matching `.sha256` file. Follow [Installation](README.md#installation) to deploy. The build leaves the game folder untouched.

## Build the Unity 6 scene from source

Use the Unity 6 SDK project from the matching loader branch with the local packages installed and TMP Essentials imported. Set `UNITY_EDITOR` to Unity 6000.5.7f1. The SDK193 checkout above still supplies the source for the generated readers. Choose a new short job path outside the Unity project.

```powershell
$job = 'D:\PassageNative501'
$unitySdk = 'D:\TushonkaMappingSDK-5.0.1\Unity\TushonkaMappingSDK'
$py = '.build/venv/Scripts/python.exe'
& $py -B tools/SPT5/prepare_unity6.py --sdk-project $unitySdk --job $job
if ($LASTEXITCODE) { throw 'Scene staging failed' }
$argsUnity = "-batchmode -quit -projectPath `"$job/.build/Unity`" -buildTarget Win64 " +
    "-executeMethod PassazhBuild.Build -logFile `"$job/export.log`""
$p = Start-Process -FilePath $env:UNITY_EDITOR -ArgumentList $argsUnity -WindowStyle Hidden -Wait -PassThru
if ($p.ExitCode) { throw 'See export.log' }
& $py -B tools/SPT5/build501.py --game D:\BE --sdk D:\Source\SDK193 --release D:\Releases\Passage-0.8.3.zip --unity6-bundles "$job/.build/bundles/maps"
if ($LASTEXITCODE) { throw 'Package validation failed' }
```

This path builds the level and scene bundles in Unity 6, checks the exported map data against the authored release and packages the new runtime and loot server. It preserves 580 loose-loot positions and 150 search locations. Individual raids can activate a subset.

The runtime registers local volumetric lights with the active camera's RenderStack feature. It follows the game's quality setting. Thirteen large props have 27 separate mesh colliders for ballistic and visibility checks, including three transparent panes. Their original movement blockers stay in place.

## What changes during the build

The client embeds the street and rooftop visibility data from `Data/street.bin` and `Data/roof155.bin`. See [StreetBake](tools/StreetBake/README.md) and [RoofBake](tools/RoofBake/README.md) for regeneration instructions.

The packager applies three navigation tiles from `Data/yard160.bin` for stairwell S7 and the bus stop. It checks each original tile before replacement. If the navigation geometry changes, rebuild the affected tiles before packaging. The window check also requires both mesh variants for ОК049, ОК053 and ОК121. The scene keeps its original broken panes and collider bindings.

Passage uses the Factory Day render profile and real-time shadows on SPT 5.0.1. Staging disconnects the old lighting asset in a disposable copy before Unity imports it. The original Unity 2022 source stays intact. The SDK keeps the spatial audio bake and the map's visibility data. The game supplies the sun.

The packager requires `--unity6-bundles` and reads the serialized scene. It rejects a missing Factory Day marker, duplicate sun, mixed or baked lamps, lightmaps, shadow masks and legacy probe data. A successful export still needs an in-game check at the basement stairs and through the windows.

At runtime the mod resolves the original assets from the player's installed game. `Data/sources501.tsv` binds the previous map references to the new levels, object IDs and names. The placement corrections in `PassagePose501.cs` account for differences in donor orientation. For another game build, revalidate these bindings, shaders and interop signatures before distributing any changes.

## Smoke test

Check the warehouse steps, the two S7 landings and the bus stop. Look through the broken windows at the tailor's shop, the photo studio and the upstairs office lobby. Walk from the yard to the roof, watching the edge of the shadow as you cross each threshold.

Use a disposable solo profile. Choose Passage at 15:28, deploy, check the selected search locations, inspect a door from both sides, and return to the menu. Check the game output, BepInEx log and server log for exceptions, missing scripts, patrol linkage, audio initialization and loot reconciliation. Run a second raid before testing unrelated maps. The number of active containers and loose items varies by raid.
