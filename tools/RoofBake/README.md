# Passage roof visibility

The runtime embeds `Data/roof155.bin` alongside `Data/street.bin`. It reads one page of eight cells on demand. A set bit means the bounds are hidden across the whole camera cell. Solid floor triangles contribute to the test. Areas around stairs and openings can keep lower floors visible. Caster bits cover the shadow volume in the fixed solar direction. Local light checks remain active.

## Rebuild

1. Capture the matching `StreetSurvey.bin` with the QA build described in [StreetBake](../StreetBake/README.md). Regenerate the street table first if the slot order changed. Keep the survey local.
2. Run the following in PowerShell from the source root using .NET 10. Assign the local survey path to `$survey` and use a new file for `$output`.

```powershell
dotnet run -c Release --project tools/RoofBake/RoofBake.csproj -- $survey Data/street.bin $output
```

3. Check unobstructed rays to geometry and swept shadow bounds across the cell volume, including edges, openings and roof corners. Inspect walking and turning in a test raid. Copy the verified file into `Data/roof155.bin` and build the client without the survey define.

The 384 × 384 grid uses `floor(3 * x + 0.5) + 192` on both horizontal axes. The active height band is [10.19, 10.61) m. The 0.34 m camera radius contains the entire cell and a 2 cm safety margin. Missing pages or changed layout, bounds order or sun disable this extra test. The live camera tests still run.

The basement sunlight check in `CellarSun.cs` is separate. Its five shaded stair openings depend on the permanent shadow casters and the fixed sun. Before updating either fingerprint in `Visibility97.cs`, project the permanent casters onto the plane at Y = −0.18 m along that sun. Verify full coverage of mouths 1, 2, 4, 5 and 6 in ShadowCells131 with 0.46 m horizontal padding. Preserve sun shadows if a landing is visible through a stair opening.
