# Underground rendering checks

The camera controller uses the seven basement stair entrances as conservative visibility portals. Each frame is treated as open. Objects crossing the slab stay in the regular visibility pass. For objects fully above it, the controller tests the whole bounding box against the range of possible sightlines through each opening. It tests a larger swept volume for shadows using the fixed sun direction. Nearby casters around shafts and the shared structural depth meshes stay available. The previous visibility system is restored at the shaft approaches.

The checks link the two runtime classes directly. They use the Unity managed vector types from the local game and an equivalent numerical sun direction. No BepInEx client or game profile is required. Run from the repository root with .NET 10.

```powershell
dotnet run -c Release --project tools/SubgradeChecks "-p:GameRoot=D:\SPT Gaming"
```

The check samples paths through each doorway starting from the actual opening dimensions in `Data/acousticLinks.tsv`. Each ray crosses the shaft footprint near floor level. It verifies retention of the visible target, a caster capable of shading that target and a caster projecting into the shaft. Other cases include position reuse, crouching, disabling the optimization and an object crossing the slab.

The method assumes the seven stair shafts are the only basement openings onto the upper scene, with opaque floors elsewhere. When adding a connection, updating stair dimensions or changing the fixed sun, review `ShadowCells131`, `Subgrade132` and this test together. Rebuild the visibility table when static blocking surfaces change. Run visual tests near the doors in both directions. The geometric tests do not cover the appearance of materials, shadows from moving light sources or frame pacing.
