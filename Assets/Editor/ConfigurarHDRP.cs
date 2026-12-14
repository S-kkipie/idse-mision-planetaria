using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Deja el proyecto en HDRP con trazado de rayos (DXR): crea el asset del pipeline, lo activa,
// pasa a espacio de color lineal y a Direct3D 12.
// Unity.exe -batchmode -projectPath <proyecto> -executeMethod ConfigurarHDRP.Ejecutar -quit
public static class ConfigurarHDRP
{
    public const string Dir = "Assets/Render";
    const string RutaAsset = Dir + "/HDRP_MisionPlanetaria.asset";

    [MenuItem("Mision Planetaria/Configurar HDRP + RTX")]
    public static void Ejecutar()
    {
        bool cambio = Asegurar();
        AssetDatabase.SaveAssets();
        Debug.Log("HDRP_CONFIGURADO cambio=" + cambio);
    }

    // Devuelve true si cambio algo que necesita reiniciar el editor (API grafica).
    public static bool Asegurar()
    {
        bool reiniciar = false;
        System.IO.Directory.CreateDirectory(Dir);
        var asset = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(RutaAsset);
        if (!asset)
        {
            asset = ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
            AssetDatabase.CreateAsset(asset, RutaAsset);
        }

        var so = new SerializedObject(asset);
        var rps = so.FindProperty("m_RenderPipelineSettings");
        Poner(rps, "supportRayTracing", true);
        Poner(rps, "supportSSR", true);
        Poner(rps, "supportSSRTransparent", true);
        Poner(rps, "supportSSGI", true);
        Poner(rps, "supportSSAO", true);
        Poner(rps, "supportVolumetrics", true);
        Poner(rps, "supportVolumetricClouds", true);
        Poner(rps, "supportWater", true);
        Poner(rps, "supportScreenSpaceLensFlare", true);
        Poner(rps, "supportLightLayers", false);
        Poner(rps, "hdShadowInitParams.supportScreenSpaceShadows", true);
        // DLSS (reescalado por IA de NVIDIA): se renderiza a menos resolucion y la red neuronal reconstruye la imagen.
        Poner(rps, "dynamicResolutionSettings.enabled", true);
        Poner(rps, "dynamicResolutionSettings.enableDLSS", true);
        Poner(rps, "dynamicResolutionSettings.DLSSUseOptimalSettings", true);
        Poner(rps, "dynamicResolutionSettings.forceResolution", true);
        Numero(rps, "dynamicResolutionSettings.forcedPercentage", 67f);
        Numero(rps, "dynamicResolutionSettings.DLSSPerfQualitySetting", 2);      // MaximumQuality
        Numero(rps, "dynamicResolutionSettings.dynResType", 1);                  // Hardware
        var nombres = rps.FindPropertyRelative("dynamicResolutionSettings.advancedUpscalerNames");
        if (nombres != null && nombres.isArray) { nombres.arraySize = 1; nombres.GetArrayElementAtIndex(0).stringValue = "DLSS"; }
        else Debug.LogWarning("HDRP: no existe advancedUpscalerNames");
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(asset);

        if (GraphicsSettings.defaultRenderPipeline != asset) GraphicsSettings.defaultRenderPipeline = asset;
        int nivel = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            if (QualitySettings.renderPipeline != null) QualitySettings.renderPipeline = null;
        }
        QualitySettings.SetQualityLevel(nivel, false);

        if (PlayerSettings.colorSpace != ColorSpace.Linear) PlayerSettings.colorSpace = ColorSpace.Linear;

        var apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64);
        if (PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64) || apis.Length == 0 || apis[0] != GraphicsDeviceType.Direct3D12)
        {
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D12 });
            reiniciar = true;
        }

        // El asset de ajustes globales de HDRP (lo crea el propio paquete si falta).
        try
        {
            var tipo = typeof(HDRenderPipelineAsset).Assembly.GetType("UnityEngine.Rendering.HighDefinition.HDRenderPipelineGlobalSettings");
            var m = tipo.GetMethod("Ensure", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            m?.Invoke(null, new object[] { true });
        }
        catch (System.Exception e) { Debug.LogWarning("HDRP global settings: " + e.Message); }
        return reiniciar;
    }

    static void Numero(SerializedProperty raiz, string ruta, float valor)
    {
        var p = raiz.FindPropertyRelative(ruta);
        if (p == null) { Debug.LogWarning("HDRP: no existe el ajuste " + ruta); return; }
        if (p.propertyType == SerializedPropertyType.Float) p.floatValue = valor;
        else if (p.propertyType == SerializedPropertyType.Enum) p.enumValueIndex = (int)valor;
        else p.intValue = (int)valor;
    }

    static void Poner(SerializedProperty raiz, string ruta, bool valor)
    {
        var p = raiz.FindPropertyRelative(ruta);
        if (p == null) { Debug.LogWarning("HDRP: no existe el ajuste " + ruta); return; }
        p.boolValue = valor;
    }
}
