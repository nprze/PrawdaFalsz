using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace AreYouSure.EditorTools
{
    public static class AYSStage06Install
    {
        const string RendererPath="Assets/Settings/PC_Renderer.asset";
        const string Art="Assets/AreYouSure/Rendering/";

        public static string Install()
        {
            var scene=EditorSceneManager.GetActiveScene();
            if(scene.name!="AreYouSure_VerticalSlice" || EditorApplication.isPlaying)
                throw new InvalidOperationException("Otwórz scenę gry w Edit Mode.");
            var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(Art+"Shaders/AYS_Dithering.shader");
            string noisePath=Art+"AYS_BlueNoise.png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(noisePath);
            importer.sRGBTexture=false;
            importer.mipmapEnabled=false;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.filterMode=FilterMode.Point;
            importer.wrapMode=TextureWrapMode.Repeat;
            importer.SaveAndReimport();

            var feature=renderer.rendererFeatures.OfType<AYSDitheringFeature>().FirstOrDefault();
            if(!feature)
            {
                feature=ScriptableObject.CreateInstance<AYSDitheringFeature>();
                feature.name="AYS · Styl obrazu";
                AssetDatabase.AddObjectToAsset(feature,renderer);
                renderer.rendererFeatures.Add(feature);
                var data=new SerializedObject(renderer);
                var map=data.FindProperty("m_RendererFeatureMap");
                map.arraySize=renderer.rendererFeatures.Count;
                for(int i=0;i<map.arraySize;i++)
                    if(renderer.rendererFeatures[i] && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(renderer.rendererFeatures[i],out _,out long id))
                        map.GetArrayElementAtIndex(i).longValue=id;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            feature.shader=shader;
            feature.blueNoise=AssetDatabase.LoadAssetAtPath<Texture2D>(noisePath);
            feature.SetActive(true);
            feature.Create();
            renderer.SetDirty();
            EditorUtility.SetDirty(feature);
            EditorUtility.SetDirty(renderer);

            var game=UnityEngine.Object.FindFirstObjectByType<AYSGame>();
            if(!game.GetComponent<AYSDisplaySettings>())game.gameObject.AddComponent<AYSDisplaySettings>();
            var readable=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<Renderer>(true))
                .Where(r=>r.sharedMaterials.Any(m=>m && m.shader.name=="AYS_DeviceScreen") ||
                    r.name is "Radio_FrequencyPointer" or "Radio_FrequencyScale" or "S04V_Newspaper_Structure" ||
                    r.name.StartsWith("INT_Newspaper_01_",StringComparison.Ordinal) &&
                    (r.name.Contains("_Columns_") || r.name.Contains("_Masthead") || r.name.Contains("_Section") ||
                     r.name.Contains("_Edition") || r.name.Contains("_Photo_Field") || r.name.Contains("_Continuation")))
                .ToArray();
            foreach(var item in readable)
            {
                item.renderingLayerMask|=AYSDitheringFeature.ReadableLayer;
                EditorUtility.SetDirty(item);
                PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            }
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.resizableWindow=true;
            PlayerSettings.allowFullscreenSwitch=true;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"Render Graph, {readable.Count(r=>r.enabled && r.gameObject.activeInHierarchy)} aktywnych powierzchni treści. Okno resizable={PlayerSettings.resizableWindow}.";
        }
    }
}
