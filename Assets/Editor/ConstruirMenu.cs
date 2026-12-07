using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Unity.exe -batchmode -quit -projectPath <proyecto> -executeMethod ConstruirMenu.Ejecutar
// Regenera todas las escenas (Menu, 8 niveles y Estacion de recarga), las registra y compila Build/MisionPlanetaria.exe
public static class ConstruirMenu
{
    const string RutaMenu = "Assets/Scenes/Menu.unity";

    [MenuItem("Mision Planetaria/Regenerar escenas y compilar")]
    public static void Ejecutar()
    {
        System.IO.Directory.CreateDirectory("Assets/Scenes");
        var escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var go = new GameObject("Menu");
        go.AddComponent<MenuPrincipal>();
        go.AddComponent<Capturador>();
        EditorSceneManager.SaveScene(escena, RutaMenu);

        ConstruirNiveles.ConstruirTodo();

        var escenas = new List<string> { RutaMenu };
        foreach (var e in ConstruirNiveles.Escenas) escenas.Add(ConstruirNiveles.Ruta(e));
        escenas.Add(ConstruirNiveles.Ruta(EstadoMision.EscenaRecarga));
        escenas.Add(ConstruirNiveles.Ruta(EstadoMision.EscenaBase));
        EditorBuildSettings.scenes = escenas.ConvertAll(e => new EditorBuildSettingsScene(e, true)).ToArray();

        PlayerSettings.productName = "Mision Planetaria";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        AssetDatabase.SaveAssets();

        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = escenas.ToArray(),
            locationPathName = "Build/MisionPlanetaria.exe",
            target = BuildTarget.StandaloneWindows64,
        });
        Debug.Log("BUILD_RESULT " + r.summary.result);
        if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }
}
