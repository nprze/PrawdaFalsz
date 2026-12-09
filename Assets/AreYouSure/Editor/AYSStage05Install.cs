using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AreYouSure.EditorTools
{
    public static class AYSStage05Install
    {
        const string Base="Assets/AreYouSure";
        const string Stage04=Base+"/Art/Stage04";
        const string Stage05=Base+"/Art/Stage05";
        const string Fbx=Stage05+"/Stage05_Visuals.fbx";
        const string ScenePath=Base+"/Scenes/AreYouSure_VerticalSlice.unity";

        [Serializable] sealed class Manifest { public Entry[] assets; public Surface[] materials; }
        [Serializable] sealed class Entry { public string node; public string[] old; }
        [Serializable] sealed class Surface { public string name,map; public float[] color; public float rough,metal,emission,normal,trans; }

        static readonly Dictionary<string,float> meanSmoothness=new()
        {
            {"Walnut",.29f},{"Veneer",.50f},{"BakPlastic",.33f},{"Woven",.12f},{"BrushedMetal",.46f},
            {"PrintPaper",.09f},{"Plaster",.10f},{"Wallpaper",.12f},{"Enamel",.57f},{"GlazedTile",.55f}
        };

        public static string Prepare()
        {
            var maps=Directory.GetFiles(Stage05+"/Maps","*.png");
            foreach(var path in maps)
            {
                var name=path.Replace('\\','/');
                if(AssetImporter.GetAtPath(name) is not TextureImporter tex)continue;
                bool normal=name.EndsWith("_Normal.png",StringComparison.Ordinal);
                tex.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
                tex.sRGBTexture=name.EndsWith("_Base.png",StringComparison.Ordinal);
                tex.mipmapEnabled=true;tex.streamingMipmaps=false;tex.filterMode=FilterMode.Trilinear;
                tex.anisoLevel=name.Contains("Woven")?4:8;tex.wrapMode=TextureWrapMode.Repeat;
                tex.maxTextureSize=2048;tex.textureCompression=TextureImporterCompression.CompressedHQ;
                tex.SaveAndReimport();
            }
            if(AssetImporter.GetAtPath(Fbx) is not ModelImporter importer)throw new FileNotFoundException(Fbx);
            importer.generateSecondaryUV=true;
            importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation=ModelImporterMaterialLocation.InPrefab;
            importer.importNormals=ModelImporterNormals.Import;
            importer.importTangents=ModelImporterTangents.CalculateMikk;
            importer.importCameras=false;importer.importLights=false;importer.importAnimation=false;
            importer.SaveAndReimport();
            return maps.Length+" map materiałowych i FBX Stage 05 przygotowano do importu";
        }

        public static string Install()
        {
            var scene=EditorSceneManager.GetActiveScene();
            if(scene.path!=ScenePath || EditorApplication.isPlaying)throw new InvalidOperationException("Otwórz główną scenę w Edit Mode.");
            var house=GameObject.Find("ARE_YOU_SURE").transform;
            if(house.Find("Stage 05 • wyposażenie"))throw new InvalidOperationException("Stage 05 jest już podłączony.");
            var active=house.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.ToArray());
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(Stage05+"/Stage05_Manifest.json"));
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
            var holder=(GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(holder,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            var groups=holder.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
            var expected=new[]{Vector3.zero,new Vector3(-11,0,0),new Vector3(0,0,-9),new Vector3(0,2.65f,0)};
            for(int i=0;i<expected.Length;i++)
                if(Vector3.Distance(groups["S05_Datum_"+i].position,expected[i])>.015f)
                    throw new InvalidOperationException("Niezgodne osie środowiska.");
            var materials=manifest.materials.ToDictionary(m=>m.name,SurfaceMaterial);
            int replaced=0,sections=0;
            foreach(var item in manifest.assets)
            {
                var section=groups[item.node];
                bool npc=item.node.StartsWith("S05G_NPC_",StringComparison.Ordinal);
                foreach(var renderer in section.GetComponentsInChildren<MeshRenderer>())
                {
                    if(renderer.sharedMaterials.Any(m=>!m || !materials.ContainsKey(m.name)))
                        throw new InvalidOperationException("Brak materiału siatki "+renderer.name);
                    renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>materials[m.name]).ToArray();
                    bool sheer=renderer.sharedMaterials.Any(m=>m.renderQueue>=3000);
                    bool moving=npc || renderer.name.StartsWith("S05_FanRotor",StringComparison.Ordinal);
                    if(moving || sheer)
                    {
                        renderer.receiveGI=ReceiveGI.LightProbes;
                        if(sheer)renderer.shadowCastingMode=ShadowCastingMode.Off;
                    }
                    else
                    {
                        renderer.receiveGI=ReceiveGI.Lightmaps;
                        GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,StaticEditorFlags.ContributeGI|StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic);
                    }
                    renderer.lightProbeUsage=LightProbeUsage.BlendProbes;
                    renderer.reflectionProbeUsage=ReflectionProbeUsage.BlendProbes;
                    sections++;
                }
                foreach(var old in item.old)
                    foreach(var stale in active[old])
                      foreach(var r in stale.GetComponentsInChildren<Renderer>(true))
                      {
                          r.enabled=false;
                          replaced++;
                      }
            }
            holder.name="Stage 05 • wyposażenie";
            holder.transform.SetParent(house,true);
            BindMonitorMask(active);
            var game=UnityEngine.Object.FindFirstObjectByType<AYSGame>();
            var hud=UnityEngine.Object.FindFirstObjectByType<AYSHud>();
            var audio=UnityEngine.Object.FindFirstObjectByType<AYSAudio>();
            var oldNpc=GameObject.Find("NPC • rozmowa na chodniku");
            foreach(var r in oldNpc.GetComponentsInChildren<MeshRenderer>(true))r.enabled=false;
            var ambience=holder.AddComponent<AYSStage05Atmosphere>();
            ambience.hud=hud;hud.atmosphere=ambience;ambience.audioRig=audio;
            ambience.marta=BindPerson(groups,"Marta");
            ambience.kamil=BindPerson(groups,"Kamil");
            ambience.fanRotor=FindNode(groups,"S05_FanRotor");
            ambience.fanWorldAxis=new Vector3(-Mathf.Sin(.26f),0,Mathf.Cos(.26f));
            audio.deskFan=ambience.fanRotor;
            audio.street=(ambience.marta.root.position+ambience.kamil.root.position)*.5f+Vector3.up;
            BindMixer(audio);
            var radio=game.stations.First(s=>s.source==Source.Radio);
            CorrectRadio(radio);
            CorrectLighting();
            int tuned=TuneExistingMaterials();
            if(game.style.volume && game.style.volume.sharedProfile)
            {
                var profile=game.style.volume.sharedProfile;
                if(!profile.TryGet<ColorAdjustments>(out var grading))grading=profile.Add<ColorAdjustments>();
                grading.saturation.Override(-7);
                EditorUtility.SetDirty(grading);EditorUtility.SetDirty(profile);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{manifest.assets.Length} grup i {sections} sekcji, {replaced} starych rendererów zasłon ukryto, dostrojono {tuned} materiałów";
        }

        static void BindMonitorMask(Dictionary<string,Transform[]> active)
        {
            const string meshName="S04V_CRT_Monitor_Structure";
            var imported=AssetDatabase.LoadAssetAtPath<GameObject>(Stage04+"/Stage04_Visuals.fbx").GetComponentsInChildren<MeshRenderer>()
                .Single(x=>x.name==meshName);
            var renderer=active[meshName].Single().GetComponent<MeshRenderer>();
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(Stage04+"/Stage04_Manifest.json"));
            var materialLookup=manifest.materials.ToDictionary(x=>x.name);
            renderer.sharedMaterials=imported.sharedMaterials.Select(m=>SurfaceMaterial(materialLookup[m.name])).ToArray();
        }

        static Transform FindNode(Dictionary<string,Transform> nodes,string name)
        {
            if(nodes.TryGetValue(name,out var exact))return exact;
            return nodes.First(p=>p.Key.StartsWith(name+".",StringComparison.Ordinal) && p.Key.Length==name.Length+4).Value;
        }

        static AYSStage05Atmosphere.Person BindPerson(Dictionary<string,Transform> nodes,string name)
        {
            string n="S05_"+name+"_";
            return new AYSStage05Atmosphere.Person
            {
                root=nodes["S05G_NPC_"+name],chest=FindNode(nodes,n+"Chest"),head=FindNode(nodes,n+"Head"),
                leftArm=FindNode(nodes,n+"Upper_L"),rightArm=FindNode(nodes,n+"Upper_R"),
                leftElbow=FindNode(nodes,n+"Elbow_L"),rightElbow=FindNode(nodes,n+"Elbow_R")
            };
        }

        static void CorrectRadio(AYSStation station)
        {
            var old=station.tuningKnob;
            var mesh=old.GetComponentsInChildren<MeshRenderer>().Single(r=>r.enabled);
            var direction=Vector3.ProjectOnPlane(mesh.bounds.center-old.position,Vector3.up).normalized;
            if(direction.sqrMagnitude<.9f)throw new InvalidOperationException("Brak kierunku osi radia.");
            var axis=new GameObject("Radio_TuningPivot").transform;
            axis.SetParent(old.parent);
            axis.SetPositionAndRotation(old.position,Quaternion.LookRotation(direction,Vector3.up));
            mesh.transform.SetParent(axis,true);
            station.tuningKnob=axis;
            station.pointerTravelAxis=station.frequencyPointer.parent.InverseTransformDirection(Vector3.Cross(Vector3.up,direction));
            EditorUtility.SetDirty(station);
        }

        static Material SurfaceMaterial(Surface spec)
        {
            var old=AssetDatabase.LoadAssetAtPath<Material>(Stage04+"/Materials/"+spec.name+".mat");
            if(old)return old;
            string path=Stage05+"/Materials/"+spec.name+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!material)
            {
                material=new Material(Shader.Find(spec.trans>.1f?"Universal Render Pipeline/Lit":"AYS_Stylized_Surface")){name=spec.name};
                AssetDatabase.CreateAsset(material,path);
            }
            var tint=new Color(spec.color[0],spec.color[1],spec.color[2],spec.trans>.1f?.73f:1f);
            material.SetColor("_BaseColor",tint);
            material.SetFloat("_Metallic",spec.metal);
            material.SetFloat("_Smoothness",1-spec.rough);
            if(spec.emission>.01f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor",tint*spec.emission);
            }
            if(spec.trans>.1f)
            {
                material.SetFloat("_Surface",1);material.SetFloat("_ZWrite",0);
                material.SetFloat("_SrcBlend",(int)BlendMode.SrcAlpha);material.SetFloat("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_SrcBlendAlpha",(int)BlendMode.One);material.SetFloat("_DstBlendAlpha",(int)BlendMode.OneMinusSrcAlpha);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");material.SetOverrideTag("RenderType","Transparent");
                material.renderQueue=(int)RenderQueue.Transparent;
                material.SetShaderPassEnabled("ShadowCaster",false);material.SetShaderPassEnabled("DepthOnly",false);
            }
            if(!string.IsNullOrEmpty(spec.map))ApplyMaps(material,spec.map,1-spec.rough,spec.normal);
            EditorUtility.SetDirty(material);
            return material;
        }

        static int TuneExistingMaterials()
        {
            int changed=0;
            foreach(var folder in new[]{Stage04+"/Materials",Base+"/Art/Materials"})
            foreach(var guid in AssetDatabase.FindAssets("t:Material",new[]{folder}))
            {
                var m=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if(!m || !m.HasProperty("_Smoothness") || m.shader.name=="AYS_DeviceScreen")continue;
                string n=m.name.ToLowerInvariant();
                var src=m.GetTexture("_BaseMap");
                string family=src && src.name.EndsWith("_Base",StringComparison.Ordinal)?src.name.Split('_')[0]:"";
                if(n.Contains("veneer") || n.Contains("walnutdrawer"))family="Veneer";
                if(n.Contains("walnutframe") || n.Contains("oak") && family=="Walnut")family="Walnut";
                float smooth=m.GetFloat("_Smoothness");
                float metal=m.HasProperty("_Metallic")?m.GetFloat("_Metallic"):0;
                float bump=m.HasProperty("_BumpScale")?m.GetFloat("_BumpScale"):.15f;
                switch(family)
                {
                    case "Walnut": smooth=n.Contains("floor")?.39f:n.Contains("top")?.30f:.23f;bump=.15f;metal=0;break;
                    case "Veneer":smooth=n.Contains("drawer")?.44f:.36f;bump=.13f;metal=0;break;
                    case "Wallpaper":smooth=.105f;bump=.14f;metal=0;break;
                    case "Plaster":smooth=.085f;bump=.14f;metal=0;break;
                    case "Woven":smooth=n.Contains("welt")?.14f:.092f;bump=.16f;metal=0;break;
                    case "PrintPaper":smooth=.075f;bump=.105f;metal=0;break;
                    case "BakPlastic":smooth=n.Contains("rubber")?.16f:n.Contains("graphite")?.25f:.31f;bump=.15f;metal=0;break;
                    case "BrushedMetal":smooth=n.Contains("pale")?.53f:n.Contains("copper")?.46f:.37f;bump=.12f;metal=.76f;break;
                    case "Enamel":smooth=n.Contains("black")?.48f:n.Contains("sage")?.44f:.54f;bump=.14f;metal=0;break;
                    case "GlazedTile":smooth=n.Contains("floor")?.36f:n.Contains("porcelain")?.53f:.48f;bump=.12f;metal=0;break;
                    default:
                        if(n.Contains("glass"))smooth=.83f;
                        else if(n.Contains("wall")||n.Contains("plaster")){smooth=.09f;metal=0;}
                        else if(n.Contains("fabric")||n.Contains("paper")){smooth=.10f;metal=0;}
                        else if(n.Contains("plastic")){smooth=.30f;metal=0;}
                        else if(n.Contains("wood")||n.Contains("laminate")){smooth=.29f;metal=0;}
                        else if(n.Contains("stainless")){smooth=.36f;metal=.75f;}
                        else if(n.Contains("chrome")){smooth=.67f;metal=.88f;}
                        else continue;
                        break;
                }
                if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metal);
                m.SetFloat("_Smoothness",smooth);
                if(meanSmoothness.ContainsKey(family))ApplyMaps(m,family,smooth,bump);
                if(m.HasProperty("_BaseColor") && m.renderQueue<3000 && n.Contains("wall") && !n.Contains("brass"))
                {
                    var c=m.GetColor("_BaseColor");
                    var clean=new Color(c.grayscale,c.grayscale,c.grayscale,c.a);
                    m.SetColor("_BaseColor",Color.Lerp(c,clean,.11f));
                }
                EditorUtility.SetDirty(m);
                changed++;
            }
            return changed;
        }

        static void ApplyMaps(Material m,string family,float smooth,float normal)
        {
            string path=Stage05+"/Maps/"+family;
            m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path+"_Base.png"));
            m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path+"_Normal.png"));
            m.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path+"_Mask.png"));
            m.SetFloat("_Smoothness",smooth/meanSmoothness[family]);
            m.SetFloat("_BumpScale",normal);
            m.EnableKeyword("_NORMALMAP");
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            if(m.HasProperty("_DetailAlbedoMapScale"))m.SetFloat("_DetailAlbedoMapScale",.105f);
            if(family=="Walnut"||family=="Veneer"||family=="Woven")
            {
                uint hash=2166136261;
                foreach(char ch in m.name)hash=(hash^ch)*16777619;
                m.SetTextureOffset("_BaseMap",new Vector2((hash&255)/255f,((hash>>8)&255)/255f));
            }
        }

        static void BindMixer(AYSAudio rig)
        {
            const string asset=Stage05+"/HouseAudio.mixer";
            var mixer=AssetDatabase.LoadAssetAtPath<AudioMixer>(asset);
            var names=new[]{"Ambience","Footsteps","Devices","UI","Dialogue","Exterior"};
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
            if(!mixer)
            {
                var type=typeof(AudioImporter).Assembly.GetType("UnityEditor.Audio.AudioMixerController") ??
                    AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("UnityEditor.Audio.AudioMixerController")).First(t=>t!=null);
                mixer=(AudioMixer)type.GetMethod("CreateMixerControllerAtPath",flags).Invoke(null,new object[]{asset});
                var master=type.GetProperty("masterGroup",flags).GetValue(mixer);
                var create=type.GetMethod("CreateNewGroup",flags);
                var attach=type.GetMethod("AddChildToParent",flags);
                foreach(string name in names)
                {
                    var group=create.Invoke(mixer,new object[]{name,false});
                    attach.Invoke(mixer,new[]{group,master});
                }
                EditorUtility.SetDirty(mixer);
                AssetDatabase.SaveAssets();
            }
            AudioMixerGroup Group(string n)=>mixer.FindMatchingGroups(n).Single(g=>g.name==n);
            rig.ambienceBus=Group("Ambience");rig.footstepsBus=Group("Footsteps");rig.devicesBus=Group("Devices");
            rig.uiBus=Group("UI");rig.dialogueBus=Group("Dialogue");rig.exteriorBus=Group("Exterior");
            EditorUtility.SetDirty(rig);
        }

        static void CorrectLighting()
        {
            var lights=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).ToDictionary(x=>x.name);
            void Aim(string name,Vector3 p,Vector3 goal,float kelvin,float intensity,float range,float angle)
            {
                var l=lights[name];
                l.transform.SetPositionAndRotation(p,Quaternion.LookRotation(goal-p));
                l.useColorTemperature=true;l.colorTemperature=kelvin;l.color=Color.white;
                l.intensity=intensity;l.range=range;l.spotAngle=angle;l.innerSpotAngle=angle*.57f;
                EditorUtility.SetDirty(l);
            }
            Aim("Gabinet • lampka",new(-.543f,1.127f,-7.373f),new(-.719f,.743f,-6.933f),2740,1.42f,2.51f,88);
            Aim("Salon • lampa stojąca",new(-10.224f,1.147f,-8.251f),new(-9.45f,.48f,-7.73f),2850,3.07f,4.4f,118);
            Aim("Kuchnia • klosz",new(-8.52f,2.193f,-2.12f),new(-8.098f,.75f,-1.89f),3100,3.36f,4.28f,107);
            Aim("Kuchnia • okap",new(-9.165f,1.514f,-.552f),new(-9.10f,.85f,-.78f),3450,.87f,1.62f,105);
            Aim("Hol • klosz",new(-4.77f,2.345f,-1.51f),new(-4.91f,.38f,-1.26f),2910,2.92f,4.31f,114);
            Aim("Łazienka • lustro",new(-1.497f,1.765f,-.327f),new(-1.50f,.82f,-.58f),3720,.85f,1.92f,97);
            Aim("Ulica • latarnia",new(-2.891f,3.534f,5.528f),new(-4.04f,.16f,4.05f),3430,7.15f,8.2f,79);
            lights["Gabinet • ekran"].intensity=.21f;
            lights["Salon • ekran"].intensity=.44f;
            lights["Chłodne niebo"].intensity=.25f;
            lights["Ulica • niebieska poświata"].intensity=.54f;
            RenderSettings.ambientIntensity=.70f;
            RenderSettings.reflectionIntensity=.37f;
            RenderSettings.fogColor=new Color(.082f,.122f,.181f);
            var sky=RenderSettings.skybox;
            if(sky && sky.HasProperty("_Zenith"))
            {
                sky.SetColor("_Zenith",new Color(.020f,.034f,.060f));
                sky.SetColor("_Horizon",new Color(.066f,.094f,.137f));
                sky.SetColor("_Ground",new Color(.023f,.031f,.050f));
                EditorUtility.SetDirty(sky);
            }
        }
    }
}
