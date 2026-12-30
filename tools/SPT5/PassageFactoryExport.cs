#if UNITY_6000_0_OR_NEWER
// Stage and validate the native daytime lighting during the Unity 6 export.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using TarkovSDK.Editor;

public static partial class PassazhBuild
{
    const string FactoryLighting = Folder + "FactoryDay.lighting";

    static T[] ActiveComponents<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<T>(true))
            .Where(c => !c.transform.root.CompareTag("EditorOnly")).ToArray();

    static void CheckFactoryScene(Scene scene, string stage, bool converted)
    {
        var renderers = ActiveComponents<Renderer>(scene);
        var lamps = ActiveComponents<Light>(scene);
        var groups = ActiveComponents<LightProbeGroup>(scene);
        var reflections = ActiveComponents<ReflectionProbe>(scene);
        var maps = LightmapSettings.lightmaps;
        var probes = LightmapSettings.lightProbes;
        int baked = renderers.Count(r => r.lightmapIndex >= 0);
        int dynamicMaps = renderers.Count(r => r.realtimeLightmapIndex >= 0);
        int enabled = lamps.Count(l => l.isActiveAndEnabled);
        int directional = lamps.Count(l => l.isActiveAndEnabled && l.type == LightType.Directional);
        int masks = maps.Count(m => m.shadowMask);
        int bakedReflections = reflections.Count(p => p.bakedTexture || p.customBakedTexture);
        int shadows = renderers.Count(r => r.shadowCastingMode != ShadowCastingMode.Off);
        int shadowOnly = renderers.Count(r => r.shadowCastingMode == ShadowCastingMode.ShadowsOnly);
        int emissive = renderers.Count(r => r.sharedMaterials.Any(m => m &&
            (m.IsKeywordEnabled("_EMISSION") || (m.HasProperty("_EmissionColor") &&
             m.GetColor("_EmissionColor").maxColorComponent > .001f))));
        int missing = ActiveComponents<Transform>(scene).Sum(t =>
            GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
        int nav = NavMesh.CalculateTriangulation().indices.Length / 3;
        int links = AssetDatabase.GetDependencies(ScenePath, true).Count(path =>
            path.EndsWith("/LightingData.asset", StringComparison.OrdinalIgnoreCase) ||
            Path.GetFileName(path).StartsWith("Lightmap-", StringComparison.OrdinalIgnoreCase));
        Debug.Log($"PASSAZH DAY stage={stage} maps={maps.Length} masks={masks} probes={(probes ? probes.count : 0)} " +
            $"groups={groups.Length} reflections={reflections.Length} bakedReflections={bakedReflections} links={links} bakedRenderers={baked} realtimeMapIndices={dynamicMaps} " +
            $"lights={lamps.Length} enabledLights={enabled} directional={directional} " +
            $"bakedLights={lamps.Count(l => l.lightmapBakeType == LightmapBakeType.Baked)} " +
            $"mixedLights={lamps.Count(l => l.lightmapBakeType == LightmapBakeType.Mixed)} " +
            $"bakedOutputs={lamps.Count(l => l.bakingOutput.isBaked)} emissionCandidates={emissive} " +
            $"renderers={renderers.Length} casters={shadows} shadowsOnly={shadowOnly} missing={missing} nav={nav}");
        if (missing > 0 || nav == 0 || enabled == 0)
            throw new InvalidDataException("Incomplete Passage scene at " + stage);
        if (!converted) return;
        if (TarkovRenderStack.Current(scene) != TarkovRenderStack.FactoryDay || TarkovRenderStack.Error(scene) != null)
            throw new InvalidDataException("Expected one Factory Day marker and no active legacy weather.");
        if (Lightmapping.lightingDataAsset || maps.Length != 0 || masks != 0 || (probes && probes.count > 0)
            || links != 0 || baked != 0 || dynamicMaps != 0 || directional != 0 || groups.Length != 0
            || lamps.Any(l => l.lightmapBakeType != LightmapBakeType.Realtime || l.bakingOutput.isBaked)
            || bakedReflections != 0 || Lightmapping.lightingSettings.bakedGI ||
            Lightmapping.lightingSettings.realtimeGI)
            throw new InvalidDataException("Residual lighting or a second sun at " + stage);
    }

    static void UseFactoryDay(Scene scene)
    {
        TarkovRenderStack.Select(scene, TarkovRenderStack.FactoryDay, true);
        // Clear only the exported copy. Never clear the project-wide GI cache
        // or rewrite the imported LightingDataAsset or its atlas textures.
        var config = AssetDatabase.LoadAssetAtPath<LightingSettings>(FactoryLighting);
        if (!config)
        {
            config = new LightingSettings { bakedGI = false, realtimeGI = false };
            AssetDatabase.CreateAsset(config, FactoryLighting);
        }
        Lightmapping.lightingSettings = config;
        Lightmapping.lightingDataAsset = null;
        LightmapSettings.lightmaps = Array.Empty<LightmapData>();
        LightmapSettings.lightProbes = null;
        RenderSettings.sun = null;
        RenderSettings.skybox = null;
        RenderSettings.customReflectionTexture = null;
        RenderSettings.reflectionIntensity = 0f;
        // Keep runtime reflection volumes, but strip stale fallback cubemaps.
        foreach (var probe in ActiveComponents<ReflectionProbe>(scene))
        {
            if (!probe.bakedTexture && !probe.customBakedTexture) continue;
            probe.bakedTexture = null;
            probe.customBakedTexture = null;
            EditorUtility.SetDirty(probe);
        }
        foreach (var group in ActiveComponents<LightProbeGroup>(scene))
            UnityEngine.Object.DestroyImmediate(group);
        foreach (var renderer in ActiveComponents<Renderer>(scene))
        {
            if (renderer.lightmapIndex < 0 && renderer.realtimeLightmapIndex < 0) continue;
            renderer.lightmapIndex = -1;
            renderer.realtimeLightmapIndex = -1;
            EditorUtility.SetDirty(renderer);
        }
        foreach (var lamp in ActiveComponents<Light>(scene))
        {
            // Bake-only window fillers are not real fixtures. Promoting them
            // to realtime would duplicate the sky and add 173 local lights.
            // These legacy fills have no link to a switch. Six are separate
            // scene roots outside the runtime fixture controller's hierarchy.
            if (lamp.lightmapBakeType == LightmapBakeType.Baked ||
                lamp.name == "27 · bounce" || lamp.name == "28 · Отражённый свет")
            {
                UnityEngine.Object.DestroyImmediate(lamp);
                continue;
            }
            lamp.lightmapBakeType = LightmapBakeType.Realtime;
            lamp.bakingOutput = new LightBakingOutput {
                lightmapBakeType = LightmapBakeType.Realtime,
                occlusionMaskChannel = -1, probeOcclusionLightIndex = -1, isBaked = false
            };
            EditorUtility.SetDirty(lamp);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Could not save the staged Passage scene.");
    }
}
#endif
