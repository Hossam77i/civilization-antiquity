using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class FixUrpPipeline
{
    public static void Run()
    {
        var urpType = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset, Unity.RenderPipelines.Universal.Runtime");
        var rendererDataType = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalRendererData, Unity.RenderPipelines.Universal.Runtime");
        if (urpType == null || rendererDataType == null) { Debug.LogError("URP types not found"); return; }
        var create = urpType.GetMethod("Create", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
        var rendererData = ScriptableObject.CreateInstance(rendererDataType);
        var asset = create.Invoke(null, new object[] { rendererData }) as RenderPipelineAsset;
        if (!AssetDatabase.IsValidFolder("Assets/Settings")) AssetDatabase.CreateFolder("Assets", "Settings");
        string rendererPath = "Assets/Settings/URP-Renderer.asset";
        string path = "Assets/Settings/URP-Mobile.asset";
        AssetDatabase.CreateAsset(rendererData, rendererPath);
        AssetDatabase.CreateAsset(asset, path);
        GraphicsSettings.defaultRenderPipeline = asset;
        QualitySettings.renderPipeline = asset;
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = asset;
        }
        QualitySettings.SetQualityLevel(QualitySettings.GetQualityLevel(), true);
        AssetDatabase.SaveAssets();
        Debug.Log("URP_OK " + path);
    }
}
