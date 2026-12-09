using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace AreYouSure.EditorTools
{
    public static class AYSStage04Install
    {
        const string Base="Assets/AreYouSure";
        const string Patch=Base+"/Art/Stage04";
        const string Model=Patch+"/Stage04_Visuals.fbx";
        const string Scene=Base+"/Scenes/AreYouSure_VerticalSlice.unity";

        [Serializable] sealed class Manifest { public Entry[] assets; public Surface[] materials; }
        [Serializable] sealed class Entry { public string name,room,node; public string[] old; public Hook[] hooks; }
        [Serializable] sealed class Hook { public string mesh,original,pivot; }
        [Serializable] sealed class Surface { public string name,map; public float[] color; public float rough,metal,emission,normal,trans; }

        public static string PrepareImport()
        {
            var files=Directory.GetFiles(Patch+"/Maps","*.png");
            foreach(var file in files)
            {
                var name=file.Replace('\\','/');
                if(AssetImporter.GetAtPath(name) is not TextureImporter tex)continue;
                var normal=name.EndsWith("_Normal.png");
                tex.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
                tex.sRGBTexture=!normal && name.EndsWith("_Base.png");
                tex.mipmapEnabled=true;tex.wrapMode=TextureWrapMode.Repeat;tex.anisoLevel=4;
                tex.textureCompression=TextureImporterCompression.Compressed;tex.maxTextureSize=2048;
                tex.SaveAndReimport();
            }
            if(AssetImporter.GetAtPath(Model) is not ModelImporter importer)throw new FileNotFoundException(Model);
            importer.generateSecondaryUV=true;
            importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation=ModelImporterMaterialLocation.InPrefab;
            importer.importNormals=ModelImporterNormals.Import;
            importer.importTangents=ModelImporterTangents.CalculateMikk;
            importer.importCameras=false;importer.importLights=false;importer.importAnimation=false;
            importer.SaveAndReimport();
            return $"FBX zaimportowany z UV lightmap; {files.Length} map skompresowanych z mipmapami";
        }

        public static string Install()
        {
            var scene=EditorSceneManager.GetActiveScene();
            if(scene.path!=Scene || EditorApplication.isPlaying)throw new InvalidOperationException("Otwórz główną scenę w Edit Mode.");
            var house=GameObject.Find("ARE_YOU_SURE").transform;
            var installed=house.Find("Stage 04 • wyposażenie");
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(Patch+"/Stage04_Manifest.json"));
            var entries=manifest.assets.Where(e=>!installed || !installed.Find(e.node)).ToArray();
            if(entries.Length==0)return "Wszystkie grupy są już w scenie.";
            var oldNodes=house.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.ToArray());
            var carrier=PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model)) as GameObject;
            if(!carrier)throw new InvalidOperationException("FBX nie jest dostępny.");
            PrefabUtility.UnpackPrefabInstance(carrier,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            try
            {
                var imported=carrier.GetComponentsInChildren<Transform>(true).ToDictionary(t=>t.name);
                AssertDatums(imported);
                var materials=manifest.materials.ToDictionary(m=>m.name,CreateSurface);
                var disconnected=new List<string>();
                var selected=new List<Renderer>();
                foreach(var e in entries)
                {
                    if(!imported.TryGetValue(e.node,out var root))throw new InvalidOperationException("Brak grupy "+e.node);
                    foreach(var mr in root.GetComponentsInChildren<MeshRenderer>())
                    {
                        mr.sharedMaterials=mr.sharedMaterials.Select(m=>m && materials.TryGetValue(m.name,out var replacement)?replacement:m).ToArray();
                        bool glass=mr.sharedMaterials.Any(m=>m && m.renderQueue>=3000);
                        mr.receiveGI=glass?ReceiveGI.LightProbes:ReceiveGI.Lightmaps;
                        mr.lightProbeUsage=LightProbeUsage.BlendProbes;
                        mr.reflectionProbeUsage=ReflectionProbeUsage.BlendProbes;
                        if(glass)mr.shadowCastingMode=ShadowCastingMode.Off;
                        else GameObjectUtility.SetStaticEditorFlags(mr.gameObject,StaticEditorFlags.ContributeGI|StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic);
                    }
                    foreach(var old in e.old)
                    {
                        if(oldNodes.TryGetValue(old,out var found))
                            foreach(var original in found)selected.AddRange(original.GetComponentsInChildren<Renderer>(true));
                        else disconnected.Add(e.name+"/"+old);
                    }
                    foreach(var hook in e.hooks)
                        if(!oldNodes.ContainsKey(hook.original))throw new InvalidOperationException("Brak aktywnego punktu "+hook.original);
                }
                int overrideCount=0;
                var retained=new HashSet<Renderer>();
                foreach(var e in entries)
                    foreach(var hook in e.hooks)
                    {
                        var original=oldNodes[hook.original][0];
                        var piece=imported[hook.mesh];
                        if(hook.original.EndsWith("_Screen",StringComparison.Ordinal) || hook.original=="Radio_FrequencyPointer")
                        {
                            bool screen=hook.original.EndsWith("_Screen",StringComparison.Ordinal);
                            if(!screen)original.position=imported[hook.pivot].position;
                            RetargetMesh(original,piece,screen);
                            retained.Add(original.GetComponent<Renderer>());
                        }
                        else if(hook.original.Contains("Door_"))
                            RetargetDoor(original,piece,imported[hook.pivot]);
                        else
                        {
                            original.position=imported[hook.pivot].position;
                            piece.SetParent(original,true);
                            MarkMovable(piece);
                        }
                        overrideCount++;
                    }
                foreach(var mr in selected.Distinct())
                    if(mr && !retained.Contains(mr))mr.enabled=false;
                ApplySharedHouseMaps();
                if(installed)
                {
                    foreach(var e in entries)imported[e.node].SetParent(installed,true);
                    UnityEngine.Object.DestroyImmediate(carrier);
                }
                else
                {
                    carrier.name="Stage 04 • wyposażenie";
                    carrier.transform.SetParent(house,true);
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
                return $"{entries.Length} grup; {overrideCount} wiązań; wyłączono {selected.Distinct().Count()} starych rendererów; niedopasowania {disconnected.Count}: {string.Join(", ",disconnected)}";
            }
            catch
            {
                if(carrier)UnityEngine.Object.DestroyImmediate(carrier);
                throw;
            }
        }

        static void AssertDatums(Dictionary<string,Transform> nodes)
        {
            var expected=new[]{Vector3.zero,new Vector3(-11,0,0),new Vector3(0,0,-9),new Vector3(0,2.65f,0)};
            for(int i=0;i<expected.Length;i++)
                if(Vector3.Distance(nodes["S04D_"+i].position,expected[i])>.015f)
                    throw new InvalidOperationException("Zła oś importu FBX przy punkcie "+i+" / "+nodes["S04D_"+i].position);
        }

        static Material CreateSurface(Surface spec)
        {
            string path=Patch+"/Materials/"+spec.name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m)
            {
                m=new Material(Shader.Find(spec.trans>.1f || spec.emission>.31f?"Universal Render Pipeline/Lit":"AYS_Stylized_Surface"));
                m.name=spec.name;
                AssetDatabase.CreateAsset(m,path);
            }
            var c=new Color(spec.color[0],spec.color[1],spec.color[2],spec.trans>.7f?.065f:spec.trans>.1f?.24f:1);
            m.SetColor("_BaseColor",c);m.SetFloat("_Metallic",spec.metal);m.SetFloat("_Smoothness",1-spec.rough);
            if(spec.emission>.01f)
            {
                m.SetColor("_EmissionColor",c*spec.emission);m.EnableKeyword("_EMISSION");
            }
            if(spec.trans>.1f)
            {
                m.SetFloat("_Surface",1);m.SetFloat("_Blend",0);m.SetFloat("_Mode",3);m.SetFloat("_Cull",2);
                m.SetFloat("_SrcBlend",(int)BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha",(int)BlendMode.One);m.SetFloat("_DstBlendAlpha",(int)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite",0);m.SetOverrideTag("RenderType","Transparent");
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.renderQueue=(int)RenderQueue.Transparent;
                m.SetShaderPassEnabled("ShadowCaster",false);m.SetShaderPassEnabled("DepthOnly",false);
            }
            if(!string.IsNullOrEmpty(spec.map))ApplyMaps(m,spec.map,Vector2.one,spec.normal);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void ApplyMaps(Material m,string family,Vector2 tiling,float normal)
        {
            string map=Patch+"/Maps/"+family;
            m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(map+"_Base.png"));
            m.SetTextureScale("_BaseMap",tiling);
            m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(map+"_Normal.png"));
            m.SetFloat("_BumpScale",normal);m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(map+"_Mask.png"));
            m.SetFloat("_Smoothness",1);m.EnableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(m);
        }

        static void ApplySharedHouseMaps()
        {
            foreach(var job in new[]{
                ("Wallpaper_Beige","Wallpaper",new Vector2(2.35f,1.45f),.19f),
                ("Wallpaper_Olive","Wallpaper",new Vector2(2.35f,1.45f),.17f),
                ("Hall_Plaster","Plaster",new Vector2(2.8f,1.6f),.16f),
                ("PaintedWall","Plaster",new Vector2(2.8f,1.6f),.16f),
                ("Facade_Plaster","Plaster",new Vector2(3.0f,2),.20f),
                ("Floor_Parquet","Walnut",new Vector2(1,.70f),.16f),
                ("Floor_Wood","Walnut",new Vector2(1,.70f),.16f),
                ("Floor_Hall","GlazedTile",Vector2.one,.12f),
                ("Floor_Tile","GlazedTile",Vector2.one,.13f),
                ("Floor_Bath","GlazedTile",Vector2.one,.13f),
                ("Kitchen_Tile_Wall","GlazedTile",new Vector2(2,2),.12f),
                ("Bath_Tile_Wall","GlazedTile",new Vector2(2,2),.11f),
                ("Curtain_Linen","Woven",new Vector2(2,3),.15f),
                ("Coat_Olive_Twill","Woven",new Vector2(2,2),.16f),
                ("Coat_Blue_Twill","Woven",new Vector2(2,2),.16f)})
            {
                var material=AssetDatabase.LoadAssetAtPath<Material>(Base+"/Art/Materials/M_AYS_"+job.Item1+".mat");
                if(material && material.shader.name=="AYS_Stylized_Surface")ApplyMaps(material,job.Item2,job.Item3,job.Item4);
            }
        }

        static void RetargetMesh(Transform original,Transform piece,bool preserveScreen)
        {
            var current=original.GetComponent<MeshFilter>();
            if(!current)current=original.gameObject.AddComponent<MeshFilter>();
            var mr=original.GetComponent<MeshRenderer>();
            if(!mr)mr=original.gameObject.AddComponent<MeshRenderer>();
            var source=piece.GetComponent<MeshFilter>().sharedMesh;
            var copy=UnityEngine.Object.Instantiate(source);
            copy.name="S04 live visual "+original.name;
            var local=original.worldToLocalMatrix*piece.localToWorldMatrix;
            var normalTransform=local.inverse.transpose;
            copy.vertices=copy.vertices.Select(v=>local.MultiplyPoint3x4(v)).ToArray();
            copy.normals=copy.normals.Select(n=>normalTransform.MultiplyVector(n).normalized).ToArray();
            copy.RecalculateTangents();copy.RecalculateBounds();
            AssetDatabase.CreateAsset(copy,Patch+"/Materials/"+original.name+"_LiveMesh.asset");
            current.sharedMesh=copy;
            if(!preserveScreen)mr.sharedMaterials=piece.GetComponent<MeshRenderer>().sharedMaterials;
            MarkMovable(original);
            UnityEngine.Object.DestroyImmediate(piece.gameObject);
        }

        static void RetargetDoor(Transform original,Transform piece,Transform pivot)
        {
            var relative=pivot.worldToLocalMatrix*piece.localToWorldMatrix;
            piece.SetParent(original,false);
            piece.localPosition=relative.GetColumn(3);piece.localRotation=relative.rotation;piece.localScale=relative.lossyScale;
            MarkMovable(piece);
        }

        static void MarkMovable(Transform obj)
        {
            GameObjectUtility.SetStaticEditorFlags(obj.gameObject,0);
            if(obj.TryGetComponent<MeshRenderer>(out var mr))
            {
                mr.receiveGI=ReceiveGI.LightProbes;mr.lightProbeUsage=LightProbeUsage.BlendProbes;
                mr.reflectionProbeUsage=ReflectionProbeUsage.BlendProbes;
            }
        }
    }
}
