# Passage street visibility

The normal runtime build embeds `Data/street.bin`. It reads one eight-cell page on demand. A bit set in that page means the target may be hidden in every horizontal direction at this location. The existing coarse PVS and live visibility tests stay active.

The street layer covers camera heights from 0.90 m inclusive to 2.14 m exclusive on a 144 × 144 grid. Coordinates are in Unity world metres. Cell centres run from −72 to +71 on X and Z. Round each coordinate with `floor(value + 0.5)`. The 360° table is independent of yaw. Only the main perspective camera with the normal near plane can select a cell. Ambiguous and missing bounds skip this extra test. Local lights with shadows can veto a solar cut.

## Rebuild

1. Use a QA copy with the exact Passage layout, runtime data and fixed daytime sun. Capture a survey by adding `-p:DefineConstants=PASSAGE_SURVEY` to the client build and entering the map. This writes `BepInEx/StreetSurvey.bin` in the QA installation. Keep the survey local. Exclude that define in normal builds.
2. From the repository root, run these commands with .NET 10. Set `$survey` to the local survey path and `$work` to a separate working directory. Check each exit code. The first pass is CPU intensive.

```powershell
dotnet build tools/StreetBake/Screen.csproj -c Release
if ($LASTEXITCODE) { throw 'StreetBake build failed' }
$tool = 'tools/StreetBake/bin/Release/net10.0/Screen.dll'
foreach ($step in 'bake', 'guard', 'verify', 'chart') {
    dotnet $tool $step $survey $work
    if ($LASTEXITCODE) { throw "StreetBake failed at $step" }
}
```

3. Keep `dense.bin` in the working directory. Use only the guarded `street.bin` in `Data`. Build the runtime without the survey define. Confirm the layout and the `street` and `streetDepth` binding counts in the client log.
4. Compare repeated no-bot raids at the entrance, yard, alley, east, west and basement. Check open doors, views through windows, movement across cell boundaries, shadows cast from outside the frame, optics and transitions to stairs. Recheck after changes to meshes, materials, bounds, lights, the sun direction or the camera envelope.

## Method and limits

The depth pass tests four overlapping projections per eye, three heights at each corner and two at the centre. It intersects the results and keeps the neighbouring cells' open lines of sight. Shadow volumes include both the source and the swept bounds down to the foundations. The guard pass traces extra rays against the original opaque triangles, protects narrow sightlines in both directions and leaves geometry beyond 100 m to the older visibility checks.

Verification traces 2,500,000 independently sampled rays against the same scene geometry. The process exits with code 1 if it finds a clear ray to a hidden target and lists those rays in `street.bin.misses`. A zero count is a sampling result. Check the game visually as well. The chart measures first hits at two heights, every 45° up to 180 m. An empty field means there was no hit against the selected static occluders. Each chart ray is diagnostic only.
