# Static visibility for Passazh

The checked-in `Data/cells131.bin` is part of the runtime assembly. A normal build needs no capture run. The separate bake tool uses .NET 10. Run commands below from the repository root.

## Rebuilding after layout changes

1. Build the map with the `PASSAGE_CAPTURE` compiler symbol defined **only for Passage.Runtime**. For a prepared project use the usual game and SDK references and add `-p:DefineConstants=PASSAGE_CAPTURE` to the runtime build. Use a disposable SPT instance. Loading Passazh writes or replaces `BepInEx/PassageStatic.bin` once the static scene is assembled. This binary contains only the structural polygons, inflated renderer boxes and shadow modes.
2. Copy the capture outside the repository. Bake and verify against that same file.

```powershell
dotnet run -c Release --project tools/VisibilityBake -- D:\QA\PassageStatic.bin Data/cells131.bin
python -B tools/VisibilityBake/verify.py Data/cells131.bin D:\QA\PassageStatic.bin
```

3. Rebuild the runtime without the symbol. Check the Passage108 log entry for the bound count and layout identifier. A change to the set of blocking surfaces invalidates the entire table. Unmatched object boxes bypass both new optimizations. Rebuild when adding props if their coverage matters.
4. Check camera motion on the stair returns, views through windows, distant casters, the roof and the basement using a clean test profile. The ray test samples individual segments. It does not validate indirect illumination or certify every sightline.

## Method

Volume cells are 4 m across with nine height bands. For a candidate convex face, the bake takes the least occluding slope over the eye box for each edge. Only an inflated target box inside every resulting plane is marked. The face budget bounds bake cost. On three floor planes a second set of blockers is formed from contiguous tiles wholly contained in opaque faces. A hole in the coverage prevents a rectangle from bridging that hole.

Masks follow the spatial order of the captured bounding volume hierarchy. Each compressed page holds eight successive cells, delta coded with XOR. The player decodes a single page on demand. The original precise per-view test still runs as a refinement. A cell transition can take effect while its worker is pending. ShadowCells131 uses a separate mask for remote floors and excludes the seven stair volumes near their openings. The test switches are internal and default to enabled. This system keeps scenery resident and leaves gameplay and audio active.
