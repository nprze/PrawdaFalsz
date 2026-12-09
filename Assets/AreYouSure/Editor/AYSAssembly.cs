using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace AreYouSure.Editor
{
    public static class AYSAssembly
    {
        const string Base="Assets/AreYouSure";
        const string Fbx=Base+"/Art/Models/House.fbx";
        public const string MainScene=Base+"/Scenes/AreYouSure_VerticalSlice.unity";
        [Serializable] sealed class Record { public string exported,original; public string[] slots; }
        [Serializable] sealed class Finish
        {
            public string name;
            public float[] rgb, emissiveColor;
            public float roughness,metallic,transmission,emission;
        }
        [Serializable] sealed class Shot
        {
            public string name;
            public float[] position,forward,up;
            public float lens,scale;
            public bool ortho;
        }
        [Serializable] sealed class Manifest { public Record[] objects; public Finish[] materials; public Shot[] cameras; }
        static Dictionary<string,Transform> nodes;
        static int boxes,meshes,staticCount;
        static Transform root;
        static Vector3 FromBlender(float x,float y,float z)=>new(-x,z,-y);
        static Vector3 FromBlender(float[] v)=>FromBlender(v[0],v[1],v[2]);
        static Transform Node(string name)=>nodes.TryGetValue(name,out var t)?t:null;
        static Color ColorOf(float[] values)=>new(values[0],values[1],values[2],1);

        static void Folder(string path)
        {
            if(AssetDatabase.IsValidFolder(path))return;
            var parent=Path.GetDirectoryName(path).Replace("\\","/");
            Folder(parent);
            AssetDatabase.CreateFolder(parent,Path.GetFileName(path));
        }
        static Transform Group(string name,Transform parent)
        {
            var g=new GameObject(name).transform;
            g.SetParent(parent,false);
            g.rotation=Quaternion.identity;
            return g;
        }
        static T Asset<T>(string path,Func<T> build) where T:UnityEngine.Object
        {
            var value=AssetDatabase.LoadAssetAtPath<T>(path);
            if(value)return value;
            Folder(Path.GetDirectoryName(path).Replace("\\","/"));
            value=build();
            AssetDatabase.CreateAsset(value,path);
            return value;
        }

        [MenuItem("ARE YOU SURE/Assemble Stage 02 scene")]
        public static void Assemble()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode before assembly.");
            var metadata=JsonUtility.FromJson<Manifest>(AssetDatabase.LoadAssetAtPath<TextAsset>(Base+"/Art/Models/HouseManifest.json").text);
            var importer=(ModelImporter)AssetImporter.GetAtPath(Fbx);
            if(!importer.generateSecondaryUV)
            {
                importer.generateSecondaryUV=true;
                importer.secondaryUVHardAngle=74;
                importer.secondaryUVMinLightmapResolution=28;
                importer.SaveAndReimport();
            }
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
            if(!prefab)throw new InvalidOperationException("FBX missing.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScene))
                throw new InvalidOperationException("The generated scene already exists. Keep it as a checkpoint before rebuilding.");

            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
            PrefabUtility.UnpackPrefabInstance(instance,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            instance.name="ARE_YOU_SURE";
            root=instance.transform;
            nodes=new();
            var manifestNames=metadata.objects.ToDictionary(x=>x.exported,x=>x);
            var materials=BuildMaterials(metadata.materials);
            foreach(var t in root.GetComponentsInChildren<Transform>(true))
            {
                if(manifestNames.TryGetValue(t.name,out var info))
                {
                    if(t.TryGetComponent<Renderer>(out var renderer) && info.slots.Length>0)
                    {
                        var old=renderer.sharedMaterials;
                        for(int i=0;i<old.Length;i++)
                        {
                            string id=i<info.slots.Length?info.slots[i]:null;
                            if(id!=null && materials.TryGetValue(id,out var m)) old[i]=m;
                        }
                        renderer.sharedMaterials=old;
                    }
                    t.name=info.original;
                }
                nodes.TryAdd(t.name,t);
            }
            if(Vector3.Distance(Node("AYS_Datum_1").position,FromBlender(11,0,0))>.015f ||
               Vector3.Distance(Node("AYS_Datum_2").position,FromBlender(0,9,0))>.015f ||
               Vector3.Distance(Node("AYS_Datum_3").position,FromBlender(0,0,2.65f))>.015f)
                throw new InvalidOperationException("Unexpected source scale or orientation.");
            foreach(var obj in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(!obj.sharedMaterial || obj.sharedMaterial.shader.name=="Standard" ||
                   obj.sharedMaterial.shader.name=="Hidden/InternalErrorShader")
                {
                    var replaced=obj.sharedMaterials;
                    for(int i=0;i<replaced.Length;i++)
                    {
                        if(replaced[i] && materials.TryGetValue(replaced[i].name,out var mapped)) replaced[i]=mapped;
                        else if(!replaced[i] || replaced[i].shader.name=="Standard" || replaced[i].shader.name=="Hidden/InternalErrorShader")
                            replaced[i]=materials["MAT_Wall_Paint"];
                    }
                    obj.sharedMaterials=replaced;
                }
            }
            boxes=meshes=staticCount=0;
            AddCollisions();
            PlaceStatic();
            foreach(var n in new[]{"Phone","Computer","Television","Radio","Newspaper","Window"})
                SavePrefab(Node(n).gameObject,Base+"/Prefabs/Interactive/"+n+".prefab");
            SavePrefab(Node("ExteriorEnvironment").gameObject,Base+"/Prefabs/Environment/Street.prefab");

            var lighting=Group("Lighting",root);
            var probes=Group("ReflectionProbes",root);
            BuildLights(lighting,probes);
            var sceneStyle=BuildStyle(Group("PostProcessing",root));
            var audio=Group("Audio",root).gameObject.AddComponent<AYSAudio>();
            var systems=Group("GameplaySystems",root);
            var stations=BuildStations(systems);
            var player=BuildPlayer();
            var userInterface=Group("UI",root);
            var game=systems.gameObject.AddComponent<AYSGame>();
            game.player=player;game.style=sceneStyle;game.audioRig=audio;game.stations=stations;
            game.scenario=AssetDatabase.LoadAssetAtPath<TextAsset>(Base+"/Data/Scenarios/Meteoryt.json");
            game.quarry=AssetDatabase.LoadAssetAtPath<Texture2D>(Base+"/Art/Textures/Quarry.png");
            game.spawn=Node("POINT_Player_Start");
            game.spawn.rotation=Quaternion.LookRotation(Vector3.back);
            var hud=userInterface.gameObject.AddComponent<AYSHud>();hud.game=game;
            CreateNpc(systems);
            var review=systems.gameObject.AddComponent<AYSReview>();
            review.game=game;
            review.roof=Node("Roof").gameObject;
            review.ceilings=new[]{Node("Ceilings").gameObject,Node("Hall_Ceiling_Fixtures").gameObject,Node("Production_Ceiling_Fixtures").gameObject};
            review.views=metadata.cameras.Select(c=>new AYSView {name=c.name,position=FromBlender(c.position),forward=FromBlender(c.forward),
                up=FromBlender(c.up),fov=2*Mathf.Atan(11.25f/Mathf.Max(8,c.lens))*Mathf.Rad2Deg,
                orthographic=c.ortho,orthographicSize=c.scale*.55f}).ToArray();
            review.materials=materials.Values.Where(p=>p.shader.name=="AYS_Stylized_Surface").ToArray();
            SetupLightingAsset();
            Folder(Base+"/Scenes");
            if(!EditorSceneManager.SaveScene(scene,MainScene)) throw new InvalidOperationException("Scene save failed.");
            AssetDatabase.SaveAssets();
            var scenes=EditorBuildSettings.scenes.Where(x=>x.path!=MainScene).ToList();
            scenes.Insert(0,new EditorBuildSettingsScene(MainScene,true));
            EditorBuildSettings.scenes=scenes.ToArray();
            SceneView.lastActiveSceneView?.LookAt(new Vector3(-5.3f,1,-4),Quaternion.Euler(49,33,0),17);
            Debug.Log($"AYS assembly ready: {materials.Count} materials, {staticCount} static renderers, {boxes} box colliders, {meshes} mesh colliders.");
        }

        static Dictionary<string,Material> BuildMaterials(Finish[] definitions)
        {
            var list=new Dictionary<string,Material>();
            foreach(var record in definitions)
            {
                string k=record.name.StartsWith("MAT_")?record.name.Substring(4):record.name;
                var name="M_AYS_"+(k=="Wall_Paint"?"PaintedWall":k);
                bool clear=k.StartsWith("Glass") && record.transmission>.15f;
                bool screen=k.StartsWith("Screen");
                var shader=Shader.Find(clear?"Universal Render Pipeline/Lit":screen?"AYS_DeviceScreen":"AYS_Stylized_Surface");
                if(!shader)throw new InvalidOperationException("Shader missing for "+k);
                var mat=Asset(Base+"/Art/Materials/"+name+".mat",()=>new Material(shader));
                mat.shader=shader;
                var color=ColorOf(record.rgb);
                if(clear)
                {
                    color.a=k=="Glass_MainWindow"?.095f:k=="Glass_Appliance"?.56f:.20f;
                    mat.SetFloat("_Surface",1);mat.SetFloat("_Blend",0);
                    mat.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);mat.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                    mat.SetFloat("_ZWrite",0);mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.SetOverrideTag("RenderType","Transparent");mat.renderQueue=3000;
                    mat.SetShaderPassEnabled("ShadowCaster",false);mat.SetShaderPassEnabled("DepthOnly",false);
                }
                mat.SetColor("_BaseColor",color);
                if(!screen)
                {
                    mat.SetFloat("_Smoothness",clear?.81f:Mathf.Clamp(1-record.roughness,.08f,.83f));
                    mat.SetFloat("_Metallic",record.metallic*.75f);
                    if(record.emission>0.02f)
                    {
                        mat.EnableKeyword("_EMISSION");mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;
                        mat.SetColor("_EmissionColor",ColorOf(record.emissiveColor)*Mathf.Min(record.emission*.36f,2.2f));
                    }
                }
                if(!screen && !clear)
                {
                    float family=k.Contains("Wood") || k.Contains("Veneer") || k=="Floor_Parquet"?1:
                        k.Contains("Tile") || k=="Floor_Hall" || k=="Floor_Bath"?2:k.Contains("Wallpaper")?3:0;
                    mat.SetFloat("_DetailAlbedoMapScale",family==2?.59f:family==1?.35f:.23f);
                    mat.SetFloat("_DetailNormalMapScale",family);
                    mat.SetFloat("_Parallax",k.Contains("Bath")?.246f:.31f);
                }
                EditorUtility.SetDirty(mat);
                list[record.name]=mat;
            }
            return list;
        }

        static void SavePrefab(GameObject obj,string path)
        {
            Folder(Path.GetDirectoryName(path).Replace("\\","/"));
            if(!PrefabUtility.SaveAsPrefabAssetAndConnect(obj,path,InteractionMode.AutomatedAction))
                throw new IOException("Unable to save "+path);
        }
        static void Solid(Transform source,Transform parent,float heightLimit=0)
        {
            var geos=source.GetComponentsInChildren<Renderer>(true);
            if(geos.Length==0)return;
            var b=geos[0].bounds;
            for(int i=1;i<geos.Length;i++) b.Encapsulate(geos[i].bounds);
            if(heightLimit>0){var min=b.min;var max=b.max;max.y=Math.Min(max.y,min.y+heightLimit);b.SetMinMax(min,max);}
            var blocker=Group("COL_"+source.name,parent);
            blocker.position=b.center;
            var c=blocker.gameObject.AddComponent<BoxCollider>(); c.size=b.size;
            boxes++;
        }
        static void CubeCollider(Transform parent,string name,Vector3 position,Vector3 size)
        {
            var obj=Group(name,parent);obj.position=position;obj.gameObject.AddComponent<BoxCollider>().size=size;boxes++;
        }
        static void AddCollisions()
        {
            var group=Group("Collision",root);
            foreach(var t in nodes.Values)
            {
                if(t.name.StartsWith("SM_Wall_",StringComparison.Ordinal) && t.TryGetComponent<MeshFilter>(out var m))
                {
                    t.gameObject.AddComponent<MeshCollider>().sharedMesh=m.sharedMesh;
                    meshes++;
                }
                else if(t.name.StartsWith("SM_Floor_",StringComparison.Ordinal))
                    Solid(t,group);
                else if(t.name.StartsWith("SM_Door_",StringComparison.Ordinal) && t.name.EndsWith("_Leaf") && t.TryGetComponent<MeshFilter>(out var leaf))
                {
                    var c=t.gameObject.AddComponent<BoxCollider>();c.center=leaf.sharedMesh.bounds.center;c.size=leaf.sharedMesh.bounds.size;boxes++;
                }
            }
            foreach(var name in new[]{"SM_Bedroom_Desk_01","SM_Bedroom_Bed_01","SM_Bedroom_Wardrobe_01","SM_Bedroom_Bookcase_01",
                "SM_Bedroom_Nightstand_01","SM_LivingRoom_MediaConsole_01","SM_LivingRoom_Sofa_01","SM_LivingRoom_Armchair_01","SM_LivingRoom_DisplayCabinet_01",
                "SM_LivingRoom_CoffeeTable_01","SM_Kitchen_EastCabinets","SM_Kitchen_SouthCabinets","SM_Kitchen_Refrigerator_01",
                "SM_Kitchen_Range_01","SM_Kitchen_DiningTable_01_HardwoodTop","SM_Kitchen_DiningTable_01_Chair_A","SM_Kitchen_DiningTable_01_Chair_B",
                "SM_Bathroom_Bathtub_01_ApronFront","SM_Bathroom_Bathtub_01_ApronEnd","SM_Bathroom_Bathtub_01_CastBath",
                "SM_Bathroom_Vanity_01","SM_Bathroom_WashingMachine_01","SM_Bathroom_Toilet_01","SM_Hallway_ShoeRack_01","SM_Hallway_Bench_01"})
            {
                var t=Node(name); if(t)Solid(t,group,name.Contains("Counter")?1.15f:0);
            }
            foreach(var name in new[]{"SM_Entrance_Step_1","SM_Entrance_Step_2","SM_House_Grass","SM_Sidewalk_Bed","SM_Street_Asphalt"})
            { var t=Node(name);if(t)Solid(t,group); }
            CubeCollider(group,"Terrain safety",new(-5.5f,-.21f,-.4f),new(22,.14f,29));
            foreach(float x in new[]{-12.5f,1.5f}) CubeCollider(group,"Boundary",new(x,1f,-2.8f),new(.22f,3,14));
            foreach(float z in new[]{-9.85f,4.35f}) CubeCollider(group,"Boundary",new(-5.5f,1f,z),new(14,3,.22f));
        }
        static void PlaceStatic()
        {
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var tr=renderer.transform;
                bool move=false;
                for(var t=tr;t && t!=root;t=t.parent)
                    if(t.name.EndsWith("_Leaf") || t.name.Contains("Leaf_Pivot") ||
                       t.name.StartsWith("Radio_TuningKnob") || t.name.StartsWith("Radio_VolumeKnob") ||
                       t.name.StartsWith("Radio_FrequencyPointer")){move=true;break;}
                renderer.lightProbeUsage=LightProbeUsage.BlendProbes;
                renderer.reflectionProbeUsage=ReflectionProbeUsage.BlendProbes;
                if(move || !renderer.sharedMaterial || renderer.sharedMaterial.renderQueue>=3000)continue;
                var flags=StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic;
                var area=renderer.bounds.size;
                if(area.sqrMagnitude>.06f && renderer.sharedMaterial.shader.name!="AYS_DeviceScreen")
                {
                    flags|=StaticEditorFlags.ContributeGI|StaticEditorFlags.OccluderStatic;
                    renderer.receiveGI=ReceiveGI.Lightmaps;
                    var p=new SerializedObject(renderer);
                    var scalar=p.FindProperty("m_ScaleInLightmap");
                    if(scalar!=null){scalar.floatValue=area.sqrMagnitude>8?.75f:.42f;p.ApplyModifiedPropertiesWithoutUndo();}
                }
                GameObjectUtility.SetStaticEditorFlags(tr.gameObject,flags);
                staticCount++;
            }
        }
        static AYSStation[] BuildStations(Transform parent)
        {
            var result=new List<AYSStation>();
            var ids=new[]{"Phone","PC","TV","Radio","Newspaper","Window"};
            for(int i=0;i<ids.Length;i++)
            {
                string key=ids[i];
                var interaction=Node("POINT_"+key+"_Interaction");
                if(!interaction)throw new InvalidOperationException("No interaction point at "+key);
                var obj=Group("Station_"+key,parent);
                obj.position=interaction.position;
                var c=obj.gameObject.AddComponent<BoxCollider>();c.isTrigger=true;
                c.size=new[]{new Vector3(.20f,.22f,.30f),new(.26f,.44f,.56f),new(.30f,.50f,.65f),
                            new(.22f,.30f,.45f),new(.46f,.19f,.43f),new(1.63f,1.21f,.31f)}[i];
                var station=obj.gameObject.AddComponent<AYSStation>();
                station.source=(Source)i;station.cameraPoint=Node("POINT_"+key+"_Camera");station.lookAt=Node("POINT_"+key+"_LookAt");
                station.playerPoint=Node("POINT_"+key+"_Player");
                station.fieldOfView=new[]{46f,39f,48f,48f,47f,62f}[i];
                if(i==3){station.tuningKnob=Node("Radio_TuningKnob");station.frequencyPointer=Node("Radio_FrequencyPointer");}
                result.Add(station);
            }
            return result.ToArray();
        }
        static AYSPlayer BuildPlayer()
        {
            var g=Group("Player",root);var spawn=Node("POINT_Player_Start");
            g.position=spawn.position;g.rotation=Quaternion.LookRotation(Vector3.back);
            var c=g.gameObject.AddComponent<CharacterController>();c.height=1.80f;c.radius=.29f;c.center=new Vector3(0,.915f,0);
            c.stepOffset=.23f;c.skinWidth=.032f;c.minMoveDistance=.001f;
            var eye=Group("Player Camera",g);
            eye.localPosition=Vector3.up*1.65f;
            eye.gameObject.tag="MainCamera";
            var cam=eye.gameObject.AddComponent<Camera>();cam.fieldOfView=75;cam.nearClipPlane=.032f;cam.farClipPlane=65;
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.074f,.112f,.165f);
            var h=eye.gameObject.AddComponent<UniversalAdditionalCameraData>();
            h.renderPostProcessing=true; h.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
            eye.gameObject.AddComponent<AudioListener>();
            var p=g.gameObject.AddComponent<AYSPlayer>();p.eye=cam;
            SavePrefab(g.gameObject,Base+"/Prefabs/Player/FPP.prefab");
            return p;
        }
        static Light Lamp(Transform parent,string name,float x,float y,float h,Color color,float energy,float range,
                          LightType type=LightType.Point,float angle=90,Vector3? aim=null,bool shadow=true)
        {
            var g=Group(name,parent);g.position=FromBlender(x,y,h);
            if(aim.HasValue)g.rotation=Quaternion.LookRotation(aim.Value-g.position);
            var l=g.gameObject.AddComponent<Light>();l.type=type;l.color=color;l.intensity=energy;l.range=range;l.spotAngle=angle;
            l.shadows=shadow?LightShadows.Soft:LightShadows.None;l.shadowBias=.14f;l.shadowNormalBias=.36f;l.shadowStrength=.82f;
            l.lightmapBakeType=LightmapBakeType.Mixed;
            return l;
        }
        static void BuildLights(Transform group,Transform probeGroup)
        {
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.24f,.32f,.45f);
            RenderSettings.ambientEquatorColor=new Color(.18f,.22f,.30f);
            RenderSettings.ambientGroundColor=new Color(.13f,.13f,.16f);
            RenderSettings.ambientIntensity=1;
            RenderSettings.reflectionIntensity=.62f;
            RenderSettings.fog=true;RenderSettings.fogColor=new Color(.115f,.157f,.226f);
            RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=19;RenderSettings.fogEndDistance=46;
            var moon=Lamp(group,"Chłodne niebo",2,-8,7,new Color(.49f,.65f,1),.29f,70,LightType.Directional);
            moon.transform.rotation=Quaternion.Euler(28,-122,0);
            RenderSettings.sun=moon;
            var amber=new Color(1f,.68f,.39f);
            var warm=new Color(1f,.81f,.59f);
            var blue=new Color(.48f,.65f,1);
            Lamp(group,"Gabinet • lampka",.542f,7.36f,1.145f,amber,2.4f,3.8f,LightType.Spot,122,FromBlender(.77f,6.92f,.75f));
            Lamp(group,"Gabinet • ekran",.78f,7.018f,1.02f,new Color(.63f,.85f,.88f),.47f,1.7f,LightType.Spot,120,FromBlender(1.65f,6.92f,1),false);
            Lamp(group,"Gabinet • wypełnienie",2.63f,5.83f,2.42f,warm,.53f,5.7f,shadow:false);
            Lamp(group,"Gabinet • okno",3.31f,8.52f,1.96f,blue,.59f,3.8f,LightType.Spot,114,FromBlender(2.4f,6.2f,.75f),false);
            Lamp(group,"Salon • lampa stojąca",10.22f,8.25f,1.275f,amber,2.15f,5.8f);
            Lamp(group,"Salon • światło wnętrza",7.31f,5.91f,2.49f,warm,.72f,6.4f,shadow:false);
            Lamp(group,"Salon • ekran",5.21f,6.59f,.86f,new Color(.48f,.72f,.96f),.48f,1.9f,LightType.Spot,115,FromBlender(7.5f,6.59f,.85f),false);
            Lamp(group,"Salon • północne okno",8.84f,8.51f,1.87f,blue,.84f,5.3f,LightType.Spot,111,FromBlender(8.73f,6.4f,.77f),false);
            Lamp(group,"Kuchnia • klosz",8.63f,2.08f,2.37f,warm,2.76f,6.1f);
            Lamp(group,"Kuchnia • okap",9.0f,.59f,1.50f,warm,.66f,1.7f,LightType.Spot,113,FromBlender(9.0f,.58f,.84f),false);
            Lamp(group,"Kuchnia • radio",10.37f,2.58f,1.42f,new Color(.86f,.91f,1),.58f,2.5f,LightType.Spot,135,FromBlender(10.36f,2.85f,.93f),false);
            Lamp(group,"Hol • klosz",4.77f,1.51f,2.34f,amber,2.36f,6.2f);
            Lamp(group,"Hol • przejście",1.77f,3.25f,2.43f,warm,.66f,4.3f,shadow:false);
            Lamp(group,"Hol • szyba",4.13f,.38f,1.96f,blue,.62f,4.8f,LightType.Spot,125,FromBlender(4.0f,2.45f,.69f),false);
            Lamp(group,"Łazienka • klosz",1.22f,1.18f,2.43f,new Color(.93f,.95f,1),2.43f,4.2f);
            Lamp(group,"Łazienka • lustro",1.5f,.39f,1.78f,warm,.47f,2.4f,shadow:false);
            Lamp(group,"Wejście • kinkiet",6.43f,-.27f,1.87f,amber,1.35f,4.5f);
            Lamp(group,"Ulica • latarnia",2.9f,-5.51f,3.47f,new Color(1,.79f,.54f),3.7f,8.8f,LightType.Spot,121,FromBlender(3.96f,-4.1f,.32f));
            Lamp(group,"Ulica • niebieska poświata",7,-6.8f,5.2f,blue,1.24f,13,shadow:false);

            var positions=new List<Vector3>();
            foreach(var row in new[]{new Vector4(.6f,3.91f,4.31f,8.41f),new Vector4(4.84f,10.43f,4.30f,8.40f),
                     new Vector4(7.09f,10.36f,.59f,3.60f),new Vector4(3.07f,6.44f,.60f,3.74f),new Vector4(.56f,2.56f,.55f,2.35f)})
            {
                foreach(float h in new[]{.33f,1.25f,2.28f})
                    for(int i=0;i<3;i++) for(int j=0;j<3;j++)
                    {
                        var p=FromBlender(Mathf.Lerp(row.x,row.y,i/2f),Mathf.Lerp(row.z,row.w,j/2f),h);
                        positions.Add(p);
                    }
            }
            foreach(float x in new[]{1f,3.6f,4.4f,7,10}) foreach(float z in new[]{-4.1f,-1.7f})
                foreach(float h in new[]{.5f,1.8f})positions.Add(FromBlender(x,z,h));
            Group("Probes GI",probeGroup).gameObject.AddComponent<LightProbeGroup>().probePositions=positions.ToArray();
            foreach(var box in new[]{new Vector4(2.22f,6.1f,3.9f,4.4f),new Vector4(7.45f,6.25f,5.72f,4.4f),
                     new Vector4(8.65f,1.92f,3.9f,3.55f),new Vector4(4.72f,1.81f,3.96f,3.43f),new Vector4(1.51f,1.29f,2.52f,2.38f)})
            {
                var t=Group("Reflection Probe",probeGroup);t.position=FromBlender(box.x,box.y,1.32f);
                var r=t.gameObject.AddComponent<ReflectionProbe>();
                r.mode=ReflectionProbeMode.Baked;r.resolution=64;r.size=new Vector3(box.z,2.55f,box.w);r.boxProjection=true;r.intensity=.73f;
            }
        }
        static AYSStyle BuildStyle(Transform t)
        {
            var profiles=new AYSStyleProfile[3];
            var names=new[]{"A_Stylized_Cinematic","B_Analog_Illustration","C_Retro_Graphic"};
            for(int i=0;i<profiles.Length;i++)
            {
                profiles[i]=Asset(Base+"/Rendering/Profiles/"+names[i]+".asset",ScriptableObject.CreateInstance<AYSStyleProfile>);
                var p=profiles[i];p.strength=new[]{.30f,.60f,.89f}[i];p.softness=new[]{.27f,.15f,.088f}[i];
                p.contrast=new[]{.26f,.48f,.72f}[i];p.ambient=new[]{1.14f,1.08f,1.12f}[i];
                p.dither=new[]{.0f,.22f,.48f}[i];p.grain=new[]{.19f,.55f,.52f}[i];p.shadowStrength=new[]{.46f,.83f,.93f}[i];
                p.edge=i==2?.24f:0;p.pixelation=i==2?.38f:0;
                p.shadowTint=new(.79f,.92f,1.03f);p.midTint=new(.99f,.98f,.94f);p.highlightTint=new(1.07f,1f,.86f);
                EditorUtility.SetDirty(p);
            }
            var post=Asset(Base+"/Rendering/Profiles/Evening_Global_Volume.asset",ScriptableObject.CreateInstance<VolumeProfile>);
            if(!post.TryGet<Tonemapping>(out var tonemapping))tonemapping=post.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.Neutral);
            if(!post.TryGet<ColorAdjustments>(out var colors))colors=post.Add<ColorAdjustments>(true);
            colors.contrast.Override(5);colors.saturation.Override(-9);colors.postExposure.Override(.18f);
            if(!post.TryGet<Bloom>(out var bloom))bloom=post.Add<Bloom>(true);
            bloom.threshold.Override(1.15f);bloom.intensity.Override(.20f);bloom.scatter.Override(.46f);
            if(!post.TryGet<Vignette>(out var vignette))vignette=post.Add<Vignette>(true);
            vignette.intensity.Override(.12f);vignette.smoothness.Override(.58f);
            if(!post.TryGet<FilmGrain>(out var grain))grain=post.Add<FilmGrain>(true);
            grain.intensity.Override(.06f);
            foreach(var component in post.components)
                if(component && !AssetDatabase.Contains(component))
                {
                    component.hideFlags=HideFlags.HideInHierarchy|HideFlags.HideInInspector;
                    AssetDatabase.AddObjectToAsset(component,post);
                }
            EditorUtility.SetDirty(post);
            var v=t.gameObject.AddComponent<Volume>();v.isGlobal=true;v.sharedProfile=post;
            var style=t.gameObject.AddComponent<AYSStyle>();style.profiles=profiles;style.volume=v;style.Apply(1);return style;
        }
        static void SetupLightingAsset()
        {
            var lighting=Asset(Base+"/Rendering/Lighting/House_Lighting.asset",()=>new LightingSettings());
            lighting.realtimeGI=false;lighting.bakedGI=true;lighting.lightmapper=LightingSettings.Lightmapper.ProgressiveCPU;
            lighting.lightmapResolution=13;lighting.lightmapMaxSize=1024;
            lighting.directSampleCount=16;lighting.indirectSampleCount=48;lighting.environmentSampleCount=20;
            lighting.maxBounces=2;lighting.minBounces=1;lighting.mixedBakeMode=MixedLightingMode.Shadowmask;
            Lightmapping.lightingSettings=lighting;
            EditorUtility.SetDirty(lighting);
        }
        static void CreateNpc(Transform parent)
        {
            var models=Group("NPC • rozmowa na chodniku",parent);
            Transform a=Node("POINT_Window_NPC_01"),b=Node("POINT_Window_NPC_02");
            for(int i=0;i<2;i++)
            {
                var npc=Group(i==0?"Marta":"Kamil",models);npc.position=i==0?a.position:b.position;
                npc.LookAt(i==0?b.position:a.position);
                var coat=MaterialSimple(i==0?"NPC_RustCoat":"NPC_BlueCoat",i==0?new(.40f,.20f,.15f):new(.20f,.29f,.40f));
                var pants=MaterialSimple("NPC_Pants",new(.20f,.22f,.25f));
                var skin=MaterialSimple("NPC_Skin",new(.68f,.46f,.35f));
                var hair=MaterialSimple(i==0?"NPC_HairBrown":"NPC_HairBlack",i==0?new(.26f,.16f,.12f):new(.13f,.12f,.10f));
                Part(npc,"Płaszcz",PrimitiveType.Capsule,new(0,1.12f,0),new(.46f,.34f,.27f),coat);
                Part(npc,"Głowa",PrimitiveType.Sphere,new(0,1.56f,.006f),new(.217f,.262f,.218f),skin);
                Part(npc,"Włosy",PrimitiveType.Sphere,new(0,1.625f,-.024f),new(.226f,.137f,.218f),hair);
                Part(npc,"Nos",PrimitiveType.Sphere,new(0,1.551f,.106f),new(.043f,.053f,.045f),skin);
                for(int s=-1;s<=1;s+=2)
                {
                    Part(npc,"Noga",PrimitiveType.Capsule,new(s*.096f,.45f,0),new(.158f,.38f,.154f),pants);
                    Part(npc,"But",PrimitiveType.Sphere,new(s*.096f,.058f,.044f),new(.175f,.105f,.25f),hair);
                    var arm=Part(npc,"Rękaw",PrimitiveType.Capsule,new(s*.241f,1.11f,.046f),new(.15f,.273f,.158f),coat);
                    arm.localRotation=Quaternion.Euler(7,0,s*-11);
                    Part(npc,"Dłoń",PrimitiveType.Sphere,new(s*.265f,.872f,.072f),new(.087f,.137f,.085f),skin);
                    Part(npc,"Oko",PrimitiveType.Sphere,new(s*.044f,1.575f,.105f),new(.018f,.012f,.008f),hair);
                }
            }
        }
        static Material MaterialSimple(string name,Color c)=>Asset(Base+"/Art/Materials/M_AYS_"+name+".mat",()=>
            new Material(Shader.Find("AYS_Stylized_Surface")){color=c});
        static Transform Part(Transform parent,string name,PrimitiveType type,Vector3 p,Vector3 s,Material color)
        {
            var go=GameObject.CreatePrimitive(type);go.name=name;
            var t=go.transform;t.SetParent(parent,false);t.localPosition=p;t.localScale=s;
            go.GetComponent<Renderer>().sharedMaterial=color;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return t;
        }
    }
}
