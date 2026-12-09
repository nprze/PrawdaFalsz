using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AreYouSure.EditorTools
{
    public static class AYSStage03Art
    {
        const string RootPath="Assets/AreYouSure";
        const string ScenePath=RootPath+"/Scenes/AreYouSure_VerticalSlice.unity";
        const string Profiles=RootPath+"/Rendering/Profiles/";

        public static string Apply(bool wholeHouse)
        {
            var scene=EditorSceneManager.GetActiveScene();
            if(scene.path!=ScenePath || EditorApplication.isPlaying)throw new InvalidOperationException("Otwórz główną scenę ARE YOU SURE w Edit Mode.");
            var game=UnityEngine.Object.FindFirstObjectByType<AYSGame>();
            var stage=GameObject.Find("ARE_YOU_SURE").transform;
            var rig=stage.Find("Lighting");
            SetupProfiles(game.style);
            SetupVolume(game.style.volume.sharedProfile);
            ConfigureBedroom(rig);
            SetMaterial("Wallpaper_Beige","#857F70",.175f,.38f);
            SetMaterial("Wallpaper_Olive","#596654",.16f,.48f);
            SetMaterial("Plastic_Cream","#CCC3A3",.23f,.23f);
            SetMaterial("Veneer_Pecan","#8F6748",.24f,.59f);
            SetMaterial("Floor_Parquet","#8C6D54",.19f,.44f);
            var settings=Lightmapping.lightingSettings;
            settings.lightmapResolution=19;
            settings.lightmapMaxSize=2048;
            settings.directSampleCount=32;
            settings.indirectSampleCount=72;
            settings.environmentSampleCount=32;
            settings.minBounces=1;
            settings.maxBounces=3;
            EditorUtility.SetDirty(settings);
            if(wholeHouse)ConfigureRest(rig);
            game.style.Apply(0);
            EditorUtility.SetDirty(game.style);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return wholeHouse ? "Oświetlono cały dom i ustawiono profile" : "Zapisano oświetlenie pokoju wzorcowego";
        }

        static void ConfigureBedroom(Transform rig)
        {
            RenderSettings.ambientSkyColor=Hex("#596F87");
            RenderSettings.ambientEquatorColor=Hex("#475563");
            RenderSettings.ambientGroundColor=Hex("#32363D");
            RenderSettings.ambientIntensity=.82f;
            RenderSettings.reflectionIntensity=.40f;
            Configure(rig,"Gabinet • lampka",new(-.56f,1.116f,-7.33f),new(-.81f,.71f,-7.12f),"#FFD094",1.39f,2.38f,80,true);
            Configure(rig,"Gabinet • ekran",new(-.72f,1.07f,-6.97f),new(-1.28f,.83f,-6.86f),"#ADC9E2",.31f,1.52f,108,false);
            Configure(rig,"Gabinet • wypełnienie",new(-.73f,1.24f,-7.24f),new(-.90f,.71f,-6.63f),"#F4D6AE",.65f,2.15f,99,false,true);
            Configure(rig,"Gabinet • okno",new(-3.31f,1.81f,-8.51f),new(-2.39f,.64f,-6.67f),"#9AB8D6",1.64f,4.16f,73,true);
        }

        static void ConfigureRest(Transform rig)
        {
            var moon=rig.Find("Chłodne niebo").GetComponent<Light>();
            moon.color=Hex("#94B9E0");moon.intensity=.42f;moon.transform.rotation=Quaternion.Euler(25,-123,0);
            RenderSettings.fogColor=Hex("#26374C");RenderSettings.fogStartDistance=15;RenderSettings.fogEndDistance=46;
            Configure(rig,"Salon • lampa stojąca",new(-10.22f,1.15f,-8.25f),new(-9.01f,.39f,-7.68f),"#FFD49E",2.82f,4.25f,112,true);
            Configure(rig,"Salon • światło wnętrza",new(-9.92f,1.32f,-8.11f),new(-9.35f,.86f,-7.55f),"#EED0A6",1.16f,3.35f,131,false,true);
            Configure(rig,"Salon • ekran",new(-5.23f,.95f,-6.59f),new(-6.48f,.73f,-6.54f),"#A9BCD0",.53f,2.5f,107,false);
            if(!rig.Find("Salon • odbicie lampy przy telewizorze"))
            {
                var fill=new GameObject("Salon • odbicie lampy przy telewizorze");
                fill.transform.SetParent(rig,false);fill.AddComponent<Light>();
            }
            Configure(rig,"Salon • odbicie lampy przy telewizorze",new(-6.70f,1.67f,-6.35f),new(-5.04f,.78f,-6.61f),"#D7BA98",.91f,3.55f,112,false,true);
            Configure(rig,"Salon • północne okno",new(-8.84f,1.85f,-8.51f),new(-8.05f,.52f,-6.17f),"#8BADCC",1.38f,4.6f,64,true);
            Configure(rig,"Kuchnia • klosz",new(-8.63f,2.27f,-2.08f),new(-8.19f,.75f,-2.05f),"#FFE0AF",3.15f,4.55f,111,true);
            Configure(rig,"Kuchnia • okap",new(-9.0f,1.50f,-.59f),new(-9f,.83f,-.69f),"#EBC8A3",.95f,1.75f,111,false,true);
            Configure(rig,"Kuchnia • radio",new(-9.85f,1.91f,-2.41f),new(-10.42f,1.02f,-2.82f),"#DED2B5",1.24f,2.85f,84,false,true);
            Configure(rig,"Hol • klosz",new(-4.77f,2.26f,-1.51f),new(-5.0f,.65f,-1.17f),"#FFCF94",2.6f,4.5f,125,true);
            Configure(rig,"Hol • przejście",new(-4.70f,1.78f,-1.53f),new(-3.25f,1.50f,-2.45f),"#E9C29A",.89f,3.55f,92,true,true);
            Configure(rig,"Hol • szyba",new(-4.13f,1.88f,-.37f),new(-4.23f,.76f,-1.73f),"#94BEDE",1.47f,3.75f,65,true);
            Configure(rig,"Łazienka • klosz",new(-1.22f,2.37f,-1.18f),new(-1.44f,.83f,-1.37f),"#E0E7E3",2.35f,3.95f,124,true);
            Configure(rig,"Łazienka • lustro",new(-1.50f,1.78f,-.39f),new(-1.52f,1.01f,-.69f),"#FFF0D7",.64f,1.9f,95,false);
            Configure(rig,"Wejście • kinkiet",new(-6.43f,1.87f,.27f),new(-5.86f,.52f,.39f),"#FFCE91",2.12f,4.1f,102,true);
            Configure(rig,"Ulica • latarnia",new(-2.90f,3.47f,5.51f),new(-4.13f,.61f,3.77f),"#F0D6AA",6.3f,9.25f,84,true);
            Configure(rig,"Ulica • niebieska poświata",new(-7,5.2f,6.8f),new(-4.8f,1.3f,4.13f),"#85AFCF",1.78f,15f,119,false);
            SetMaterial("Hall_Plaster","#89806E",.12f,.42f);
            SetMaterial("PaintedWall","#697361",.17f,.38f);
            SetMaterial("Bath_Plaster","#889899",.18f,.25f);
            SetMaterial("Floor_Tile","#C7B69E",.31f,.29f);
            SetMaterial("Floor_Bath","#899E9D",.37f,.27f);
            SetMaterial("Metal_Stainless","#7A8F96",.43f,.15f);
            SetMaterial("Fabric_Burgundy","#793C40",.08f,.50f);
            SetMaterial("Fabric_Olive","#697257",.07f,.53f);
            SetMaterial("Paper","#E9D9B3",.07f,.42f);
            var lit=Shader.Find("Universal Render Pipeline/Lit");
            foreach(string emitter in new[]{"Emissive","Neighbor_WarmGlass","LED_Green","LED_Red"})
            {
                var material=AssetDatabase.LoadAssetAtPath<Material>(RootPath+"/Art/Materials/M_AYS_"+emitter+".mat");
                if(!material || !lit)continue;
                material.shader=lit;
                material.EnableKeyword("_EMISSION");
                EditorUtility.SetDirty(material);
            }
            var glass=AssetDatabase.LoadAssetAtPath<Material>(RootPath+"/Art/Materials/M_AYS_Glass_MainWindow.mat");
            if(glass)
            {
                var tint=Hex("#B3CAE2");tint.a=.075f;
                glass.SetColor("_BaseColor",tint);glass.SetFloat("_Smoothness",.68f);
                EditorUtility.SetDirty(glass);
            }
        }

        static void Configure(Transform rig,string name,Vector3 position,Vector3 aim,string color,float intensity,float range,float angle,bool shadow,bool baked=false)
        {
            var light=rig.Find(name).GetComponent<Light>();
            light.type=LightType.Spot;
            light.transform.SetPositionAndRotation(position,Quaternion.LookRotation(aim-position));
            light.color=Hex(color);light.intensity=intensity;light.range=range;
            light.spotAngle=angle;light.innerSpotAngle=angle*.48f;
            light.lightmapBakeType=baked ? LightmapBakeType.Baked : LightmapBakeType.Mixed;
            light.shadows=shadow ? LightShadows.Soft : LightShadows.None;
            light.shadowStrength=.89f;light.shadowBias=.095f;light.shadowNormalBias=.22f;
            var extra=new SerializedObject(light.GetUniversalAdditionalLightData());
            var resolution=extra.FindProperty("m_AdditionalLightsShadowResolutionTier");
            if(resolution!=null){resolution.intValue=angle<100 ? 1 : 0;extra.ApplyModifiedPropertiesWithoutUndo();}
            EditorUtility.SetDirty(light);
        }

        static void SetMaterial(string name,string hex,float smoothness,float grain)
        {
            var m=AssetDatabase.LoadAssetAtPath<Material>(RootPath+"/Art/Materials/M_AYS_"+name+".mat");
            if(!m)return;
            m.SetColor("_BaseColor",Hex(hex));m.SetFloat("_Smoothness",smoothness);
            if(m.HasProperty("_DetailAlbedoMapScale"))m.SetFloat("_DetailAlbedoMapScale",grain);
            EditorUtility.SetDirty(m);
        }

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex,out var color);
            return color;
        }

        static void SetupVolume(VolumeProfile volume)
        {
            if(volume.TryGet<Tonemapping>(out var tone))tone.mode.Override(TonemappingMode.Neutral);
            if(volume.TryGet<ColorAdjustments>(out var colors))
            {
                colors.postExposure.Override(.43f);colors.contrast.Override(5);colors.saturation.Override(-3);
            }
            if(volume.TryGet<Bloom>(out var bloom))
            {
                bloom.threshold.Override(1.45f);bloom.intensity.Override(.11f);bloom.scatter.Override(.59f);
            }
            if(volume.TryGet<Vignette>(out var vignette))vignette.intensity.Override(.10f);
            if(volume.TryGet<FilmGrain>(out var grain))grain.intensity.Override(.055f);
            foreach(var component in volume.components)EditorUtility.SetDirty(component);
            EditorUtility.SetDirty(volume);
        }

        static void SetupProfiles(AYSStyle style)
        {
            var names=new[]{"A_Painterly","B_Graphic_Analog","C_Cinematic_Retro"};
            var profiles=new AYSStyleProfile[names.Length];
            for(int i=0;i<names.Length;i++)
            {
                string path=Profiles+names[i]+".asset";
                var profile=AssetDatabase.LoadAssetAtPath<AYSStyleProfile>(path);
                if(!profile)
                {
                    profile=ScriptableObject.CreateInstance<AYSStyleProfile>();
                    AssetDatabase.CreateAsset(profile,path);
                }
                profile.strength=new[]{.92f,1f,.42f}[i];
                profile.softness=new[]{.144f,.037f,.24f}[i];
                profile.contrast=new[]{.65f,.97f,.21f}[i];
                profile.ambient=new[]{1.23f,1.12f,.89f}[i];
                profile.shadowStrength=new[]{.44f,.91f,.59f}[i];
                profile.shadowTint=new[]{new Color(.77f,.93f,1.10f),new Color(.52f,.77f,1.24f),new Color(.81f,.94f,1.04f)}[i];
                profile.midTint=new[]{new Color(.95f,1.01f,.96f),new Color(.97f,1.05f,.99f),new Color(1.02f,1f,.95f)}[i];
                profile.highlightTint=new[]{new Color(1.20f,1.07f,.82f),new Color(1.17f,1.04f,.78f),new Color(1.05f,1.02f,.97f)}[i];
                profile.grain=new[]{.84f,.36f,.25f}[i];
                profile.dither=new[]{.22f,.34f,.03f}[i];
                profile.paletteReduction=new[]{.08f,.58f,0f}[i];
                profile.ink=new[]{.12f,.58f,0f}[i];
                profile.edge=new[]{.15f,.23f,0f}[i];
                profile.edgeWidth=5;
                profiles[i]=profile;
                EditorUtility.SetDirty(profile);
            }
            style.profiles=profiles;
            var data=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
            var feature=data.rendererFeatures.OfType<FullScreenPassRendererFeature>().FirstOrDefault(f=>f.name=="AYS depth and normal ink");
            if(!feature)
            {
                feature=ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
                feature.name="AYS depth and normal ink";
                AssetDatabase.AddObjectToAsset(feature,data);
                data.rendererFeatures.Add(feature);
            }
            var mat=AssetDatabase.LoadAssetAtPath<Material>(Profiles+"InkEdges.mat");
            if(!mat)
            {
                mat=new Material(Shader.Find("Hidden/AreYouSure/InkEdges"));
                AssetDatabase.CreateAsset(mat,Profiles+"InkEdges.mat");
            }
            feature.passMaterial=mat;
            feature.injectionPoint=FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingTransparents;
            feature.requirements=ScriptableRenderPassInput.Depth|ScriptableRenderPassInput.Normal;
            feature.fetchColorBuffer=true;
            feature.Create();
            style.inkFeature=feature;
            data.SetDirty();
            EditorUtility.SetDirty(data);EditorUtility.SetDirty(feature);
        }
    }
}
