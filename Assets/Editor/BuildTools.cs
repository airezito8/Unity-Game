using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Gera a cena principal, configura o projeto e faz o build para Windows.</summary>
public static class BuildTools
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("Operation Blackout/Configurar projeto")]
    public static void Setup()
    {
        CreateScene();
        ConfigurePlayer();
        ConfigureGraphics();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[FPS] Projeto configurado. Cena: " + ScenePath);
    }

    [MenuItem("Operation Blackout/Jogar")]
    public static void PlayGame()
    {
        if (!File.Exists(ScenePath)) CreateScene();
        EditorSceneManager.OpenScene(ScenePath);
        EditorApplication.isPlaying = true;
    }

    public static void CreateScene()
    {
        Directory.CreateDirectory("Assets/Scenes");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var go = new GameObject("FPS Game");
        go.AddComponent<GameBootstrap>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true)
        };
    }

    public static void ConfigurePlayer()
    {
        PlayerSettings.companyName = "Blackout Studio";
        PlayerSettings.productName = "Operation Blackout";
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, "com.blackoutstudio.operationblackout");

        SetActiveInputHandlerBoth();
    }

    static void SetActiveInputHandlerBoth()
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (assets == null || assets.Length == 0) return;

        var so = new SerializedObject(assets[0]);
        var prop = so.FindProperty("activeInputHandler");
        if (prop != null && prop.intValue != 2)
        {
            prop.intValue = 2; // 0 = antigo, 1 = novo, 2 = ambos
            so.ApplyModifiedProperties();
            Debug.Log("[FPS] Active Input Handling definido como Both.");
        }
    }

    static void ConfigureGraphics()
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
        if (assets == null || assets.Length == 0) return;

        var so = new SerializedObject(assets[0]);
        var arr = so.FindProperty("m_AlwaysIncludedShaders");
        if (arr == null) return;

        string[] names = { "Standard", "Sprites/Default", "Skybox/Procedural", "UI/Default" };
        foreach (var name in names)
        {
            var shader = Shader.Find(name);
            if (shader == null) continue;

            bool found = false;
            for (int i = 0; i < arr.arraySize; i++)
            {
                var el = arr.GetArrayElementAtIndex(i);
                if (el.objectReferenceValue == shader)
                {
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                arr.InsertArrayElementAtIndex(arr.arraySize);
                arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = shader;
            }
        }

        so.ApplyModifiedProperties();
    }

    [MenuItem("Operation Blackout/Build Windows")]
    public static void BuildWindows()
    {
        if (!File.Exists(ScenePath)) CreateScene();
        ConfigureGraphics();

        string outDir = "Build";
        Directory.CreateDirectory(outDir);

        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = Path.Combine(outDir, "OperationBlackout.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log("[FPS] Build concluído: " + report.summary.result + " -> " + options.locationPathName);
        if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }
}
