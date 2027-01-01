using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using TarkovSDK.Editor;

public static partial class PassazhBuild
{
    const string Folder = "Assets/Maps/passazh/";
    const string ScenePath = Folder + "passazh.unity";

    public static void Build()
    {
        if (!Application.isBatchMode || (Application.unityVersion != "2022.3.43f1" && Application.unityVersion != "6000.5.7f1"))
            throw new InvalidOperationException("Use batch mode with Unity 2022.3.43f1 for SPT 4 or 6000.5.7f1 for SPT 5.");
#if UNITY_6000_0_OR_NEWER
        if (!Application.dataPath.Replace('\\','/').EndsWith("/.build/Unity/Assets", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Run the Unity 6 build in a staged project.");
#endif
        // Opening a scene unloads unreferenced ScriptableObjects, including the map definition.
        var scene = EditorSceneManager.OpenScene(ScenePath);
        PassazhContacts.Apply(scene);
        PassazhAcousticGraph.Install(scene);
        PassazhWeatherAudio.Apply(scene);
        PassazhSearch.Install(scene);
        PassazhVehicleExtract.Install(scene);
        PassazhSpawns.Install(scene);
        PassazhCover.Install(scene);
#if UNITY_6000_0_OR_NEWER
        UseFactoryDay(scene);
        CheckFactoryScene(scene, "staged", true);
#endif
        var def = AssetDatabase.LoadAssetAtPath<TarkovMapDefinition>(Folder + "passazh.asset");
        if (!def || def.MapId != "passazh" || def.Scenes.Count != 1 ||
            AssetDatabase.GetAssetPath(def.Scenes[0]) != ScenePath)
            throw new InvalidOperationException("Invalid Passazh map definition.");

        var objects = scene.GetRootGameObjects().SelectMany(
            root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        int missing = objects.Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
        int nav = NavMesh.CalculateTriangulation().indices.Length / 3;
        int lights = LightmapSettings.lightmaps.Length;
        Debug.Log($"PASSAZH CHECK objects={objects.Length} missing={missing} nav={nav} lightmaps={lights}");
#if !UNITY_6000_0_OR_NEWER
        if (lights == 0) throw new InvalidOperationException("Missing Unity 2022 lightmaps.");
#endif
        if (missing > 0 || nav == 0)
            throw new InvalidOperationException("Incomplete scene. Check the Unity import log.");

        def.OutputFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../bundles"));
        def.DeployToGame = false;
        def.CreatePackage = false;
        // The SDK prompts to save dirty scenes. In batch mode this copy is disposable.
        EditorUtility.SetDirty(def);
        AssetDatabase.SaveAssets();
        if (scene.isDirty && !EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the working copy.");
        if (!TarkovMapBuilder.Build(def)) throw new InvalidOperationException("SDK build failed.");
        PassazhAcousticGraph.VerifyBake();
        PassazhSearch.VerifyExport(def.OutputFolder);
#if UNITY_6000_0_OR_NEWER
        CheckFactoryScene(EditorSceneManager.OpenScene(ScenePath), "built", true);
#endif
        Debug.Log("PASSAZH 0.8.6 BUILT");
    }
}
