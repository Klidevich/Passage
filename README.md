# Passage

**0.8.7 Beta source for SPT 5.0.1** · [Build guide](SPT5.md) · [Install](#installation)

Still playing on SPT 4.1.x? [Download 0.8.3 Beta](https://github.com/Klidevich/Passage/releases/download/v0.8.3-beta/Passage-0.8.3.zip) and follow [the 4.1 installation guide](https://github.com/Klidevich/Passage/blob/5f70c17ffaceac746d9525c495b648f9391aec24/README.md#installation). That build was tested on SPT 4.1.6 and 4.1.7.

Passage is a **150 × 150 m custom map for SPT**. I built it around a real Soviet building.

I left the marked room unlocked for the beta. Tagilla handles access control. He has a **30%** chance of showing up for work.

## What's new in 0.8.7

The shops, offices and basement rooms have new furniture and props. You can vault through the pharmacy window in either direction. On the second floor, the middle skybridge has a clear line of sight. The west bridge still has cover.

The main switch on the roof cuts power to the building for the rest of the raid. Daylight still comes through the windows.

## Installation

Passage 0.8.7 targets **SPT 5.0.1** and EFT 1.3.5.1.48982. Tested in solo play. Fika is untested. Back up your profile before trying the beta.

1. Close the game and server. Open the SPT folder containing `EscapeFromTarkov.exe`, `BepInEx` and `SPT_Runtime`.
2. Install both the client and the server from [CustomMapLoader 2.0.0](https://github.com/ReplayDEVYT/TushonkaMappingSDK/releases/tag/2.0.0). Use the same version on both sides.
3. Extract the `BepInEx` and `SPT_Runtime` folders from `Passage-0.8.7-SPT-5.0.1.zip` into that same SPT folder. When updating, replace the Passage files in both folders, including the placement tables.
4. Start SPT as usual. Look for **Passage** in the raid menu, or **Пассаж** if you play in Russian. Raids start at **15:28**.

The third folder contains both plans, the file list and checksums. Keep it wherever you like.

Both the client and server use the mod GUID `com.klidedemana.passage`. The internal map ID remains `passazh`.

## Who else is here?

- **Killa** has a **40%** chance to spawn on the second floor.
- **Tagilla** stays in the basement.
- With AI amount set to **As Online**, SPT schedules **4–8 PMCs** at the start and eight Scav waves over the hour. The bots get 35 PMC spawns and 40 Scav spawns.

## Maps

### Ground level

You can start at **visitor parking (01A)**, **the photo shop (01B)**, **the boiler control room (02A)**, **the laundry changing room (03A)**, **the rental garage (03B)** or **the bus terminal (04A)**. Each diamond marks a group of five possible starting positions. In 0.8.2, you always start at visitor parking.

[![Passage site overview with six player spawn areas, four extracts and stairwells S1–S7](docs/Passage-Overview.jpg)](docs/Passage-Overview.jpg)

### Downstairs

[![Basement plan showing the utility hub, steam tunnel, passages 41–46 and marked room](docs/Passage-Basement.jpg)](docs/Passage-Basement.jpg)

## Is there any loot?

There are **580 possible loose loot spawns** across the map, including the 16 in the marked room. If you just need a drink, the water by the cart always spawns.

Of the **150 search locations**, 73 are fixed. The game picks another 18–32 each raid. That toolbox you swear was here yesterday? You’re probably right.

Six bodies in the basement are searchable. The body bags are scenery.

## Something broke?

<details>
<summary>Passage is missing from the map list</summary>

Check for `SPT_Runtime/user/mods/CustomMapLoader/CustomMapLoader.dll` and the four JSON files under `SPT_Runtime/user/mods/CustomMapLoader/maps/passazh/`. Check the server startup log for `passazh`.

</details>

<details>
<summary>The raid won’t load, or parts of the map are missing</summary>

Check for an extra folder left by the ZIP extractor. You should have `BepInEx/plugins/Passage/Passage.Runtime.dll` and `SPT_Runtime/user/mods/PassazhLoot/PassazhLoot.dll`.

Under `BepInEx/plugins/CustomMapLoader/bundles/maps/`, look for `passazh.bundle`, `passazh_scenes.bundle` and `passazh_audio/passazh.audiobakedata`. Search `BepInEx/LogOutput.log` for `Passazh ready` and `Passazh local objects loaded`.

</details>

<details>
<summary>How do I uninstall it?</summary>

Close the game and server. Open the ZIP you installed and find `files.json` in the folder with the two plans. Remove only the files it lists. Other maps may still need the shared CustomMapLoader folders.

</details>

Please tell me if you get stuck, see shadows disappear on the stairs or lose frames on the roof or in dark rooms. I’m especially interested in your feedback, what to add, fix, change

[Open an issue](https://github.com/Klidevich/Passage/issues/new) with a screenshot, your map and SPT versions, and the nearest room or stair number. A report like “The railing disappears halfway up S2 when I look back at the club” tells me exactly how to reproduce. For loading problems, include the relevant lines from `BepInEx/LogOutput.log`.

## Credits

- **[Mizmii](https://github.com/ReplayDEVYT)** ([Tushonka Mapping SDK](https://github.com/ReplayDEVYT/TushonkaMappingSDK)) — You’re the reason I started making a custom map in the first place.
- **[chazut](https://github.com/Chazut)** ([COMET](https://github.com/Chazut/COMET)) — Thanks for your guidance and all our conversations.
- **[ODT](https://github.com/odt1)** ([Engine Fixes](https://github.com/odt1/SPT-EngineFixes)) — You’re the best, bro!
- **[Fums](https://github.com/MrFums)** ([Satellite](https://github.com/MrFums/Satellite)) — Thank you for the loot tables! Also you're work inspires me

Passage is an independent community map for SPT.

[Build from source](SPT5.md) · [SDK license](Data/SDK-LICENSE)
