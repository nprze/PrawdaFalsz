using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AreYouSure.EditorTools
{
    public static class AYSStage07Install
    {
        const string Root="Assets/AreYouSure";
        const string Art=Root+"/Art/Stage07";
        const string ScenePath=Root+"/Scenes/AreYouSure_VerticalSlice.unity";

        [Serializable] sealed class Axis
        {
            public float[] position,direction;
        }

        public static string Place()
        {
            var scene=EditorSceneManager.GetActiveScene();
            if(scene.path!=ScenePath||EditorApplication.isPlaying||UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset)
                throw new InvalidOperationException("Etap 07 wymaga sceny ARE YOU SURE w Edit Mode i URP.");
            var all=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToArray();
            Transform Find(string name)=>all.Single(t=>t.name==name);
            var game=all.Select(t=>t.GetComponent<AYSGame>()).FirstOrDefault(t=>t);
            AYSStation Station(Source source)=>game.stations.Single(s=>s.source==source);
            if(Station(Source.Phone).markerPoint)return "Rozmieszczenie Stage 07 już zapisane.";

            var phone=Station(Source.Phone);
            var phoneModel=Find("S04G_Smartphone");
            var original=Find("INT_Phone_01");
            var screen=Find("Phone_Screen");
            Quaternion turn=Quaternion.AngleAxis(104,Vector3.up);
            var shelf=Find("SM_Hallway_KeyShelf_01").GetComponent<Renderer>();
            Vector3 from=phoneModel.position, destination=new(-6.535f,shelf.bounds.max.y+.003f,-2.244f);
            Relocate(phoneModel,from,destination,turn);
            Relocate(original,from,destination,turn);
            var body=Find("S04V_Smartphone_Structure").GetComponent<Renderer>();
            var glazing=Find("S04V_Smartphone_Glazing").GetComponent<Renderer>();
            float support=Mathf.Min(body.bounds.min.y,glazing.bounds.min.y);
            Vector3 drop=Vector3.up*(shelf.bounds.max.y+.00045f-support);
            phoneModel.position+=drop;original.position+=drop;
            Record(phoneModel);Record(original);Record(screen);
            foreach(var key in all.Where(t=>t.name.StartsWith("SM_Hallway_Key_Blades",StringComparison.Ordinal)||
                                        t.name.StartsWith("SM_Hallway_Key_Bow",StringComparison.Ordinal)))
                Move(key,key.position+new Vector3(0,-.0034f,-.020f));
            var envelope=Find("SM_Hallway_Envelope");
            Move(envelope,envelope.position+new Vector3(-.011f,-.00075f,.043f));
            Configure(phone,Find("POINT_Phone_Interaction"),body.bounds.center,
                new(-5.914f,1.477f,-2.145f),new(-6.526f,1.116f,-2.251f),new(-5.719f,0,-2.240f),53,
                new(.22f,.13f,.138f));

            var chair=Find("S04G_OfficeChair");
            var chairBody=Find("S04V_OfficeChair_Structure").GetComponent<MeshRenderer>();
            Move(chair,chair.position+new Vector3(-.012f,0,-.38f));
            var chairCol=new GameObject("COL_OfficeChair_Stage07");
            chairCol.transform.SetParent(chair,true);
            chairCol.transform.SetPositionAndRotation(chairBody.bounds.center,Quaternion.identity);
            var chairBox=chairCol.AddComponent<BoxCollider>();
            chairBox.size=chairBody.bounds.size-new Vector3(.057f,.032f,.054f);

            var pc=Station(Source.Computer);
            Configure(pc,Find("POINT_PC_Interaction"),new(-.657f,.986f,-7.014f),
                new(-1.447f,1.407f,-6.869f),new(-.705f,.976f,-7.012f),new(-1.633f,0,-6.674f),58,
                new(.30f,.455f,.518f));

            var newspaper=Station(Source.Newspaper);
            var model=Find("S04G_Newspaper");
            var oldPaper=Find("INT_Newspaper_01");
            var tabletop=Find("S04V_DiningTable_Structure").GetComponent<Renderer>().bounds;
            from=model.position;
            destination=new Vector3(-7.899f,tabletop.max.y,-2.185f);
            var rot=Quaternion.AngleAxis(110f,Vector3.up);
            Relocate(model,from,destination,rot);Relocate(oldPaper,from,destination,rot);
            Configure(newspaper,Find("POINT_Newspaper_Interaction"),destination+Vector3.up*.015f,
                new(-7.526f,1.373f,-2.452f),destination+Vector3.up*.015f,new(-7.197f,0,-2.479f),54,
                new(.43f,.145f,.423f));

            foreach(var station in game.stations)
            {
                var anchor=new GameObject("POINT_"+station.source+"_Indicator").transform;
                anchor.SetParent(station.transform,true);
                anchor.position=station.source switch
                {
                    Source.Phone=>new(-6.487f,1.255f,-2.245f),Source.Computer=>new(-.720f,1.322f,-7.010f),
                    Source.Newspaper=>new(-7.899f,1.085f,-2.190f),Source.Radio=>new(-10.225f,1.232f,-2.871f),
                    Source.TV=>new(-5.122f,1.289f,-6.592f),_=>new(-4.002f,2.272f,-.477f)
                };
                station.markerPoint=anchor;
                Record(station);
            }
            Physics.SyncTransforms();
            var review=UnityEngine.Object.FindFirstObjectByType<AYSReview>();
            Shot(review,"CAM_Phone_Detail",new(-5.672f,1.485f,-2.033f),phone.lookAt.position);
            Shot(review,"CAM_Newspaper_Detail",new(-7.278f,1.57f,-2.603f),newspaper.lookAt.position);
            Shot(review,"CAM_PC_Detail",new(-1.69f,1.51f,-6.822f),pc.lookAt.position);
            EditorUtility.SetDirty(review);
            RebindModels();
            ImportUi();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            var final=body.bounds;
            return $"Telefon [{final.min:F3} → {final.max:F3}], półka [{shelf.bounds.min:F3} → {shelf.bounds.max:F3}]. 6 wskaźników w scenie URP.";
        }

        static void Configure(AYSStation station,Transform use,Vector3 position,Vector3 camera,Vector3 look,Vector3 stand,float fov,Vector3 box)
        {
            Move(station.transform,position);
            Move(use,position);
            Move(station.lookAt,look);
            station.cameraPoint.SetPositionAndRotation(camera,Quaternion.LookRotation(look-camera,Vector3.up));
            Record(station.cameraPoint);
            Move(station.playerPoint,stand);
            station.fieldOfView=fov;
            var collider=station.GetComponent<BoxCollider>();
            collider.size=box;
            collider.center=Vector3.zero;
            Record(station);
            Record(collider);
        }

        public static string RefinePresentation()
        {
            var scene=EditorSceneManager.GetActiveScene();
            if(scene.path!=ScenePath||EditorApplication.isPlaying)throw new InvalidOperationException("Potrzebna jest scena Stage 07 w Edit Mode.");
            var chair=GameObject.Find("COL_OfficeChair_Stage07").transform;
            var geometry=GameObject.Find("S04V_OfficeChair_Structure").GetComponent<Renderer>();
            var flags=GameObjectUtility.GetStaticEditorFlags(geometry.gameObject);
            GameObjectUtility.SetStaticEditorFlags(geometry.gameObject,flags&~StaticEditorFlags.BatchingStatic);
            Move(chair,geometry.bounds.center);
            var game=UnityEngine.Object.FindFirstObjectByType<AYSGame>();
            foreach(var station in game.stations)
            {
                if(station.source==Source.TV)station.fieldOfView=40;
                if(station.source==Source.Radio)station.fieldOfView=42;
                Record(station);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return "Collider dopasowany do renderowanej siatki. Kadry telewizora i radia zawężone.";
        }

        static void Shot(AYSReview review,string name,Vector3 position,Vector3 look)
        {
            var shot=review.views.FirstOrDefault(v=>v.name==name);
            if(shot==null)return;
            shot.position=position;
            shot.forward=(look-position).normalized;
        }

        static void Move(Transform item,Vector3 p) { item.position=p; Record(item); }
        static void Relocate(Transform item,Vector3 from,Vector3 to,Quaternion yaw)
        {
            item.SetPositionAndRotation(to+yaw*(item.position-from),yaw*item.rotation);
            Record(item);
        }

        static void Record(UnityEngine.Object item)
        {
            EditorUtility.SetDirty(item);
            PrefabUtility.RecordPrefabInstancePropertyModifications(item);
        }

        static void RebindModels()
        {
            string path=Art+"/RadioSeparation.fbx";
            if(AssetImporter.GetAtPath(path) is not ModelImporter importer)throw new FileNotFoundException(path);
            importer.generateSecondaryUV=true;
            importer.importNormals=ModelImporterNormals.Import;
            importer.importTangents=ModelImporterTangents.CalculateMikk;
            importer.importAnimation=false;
            importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation=ModelImporterMaterialLocation.InPrefab;
            importer.SaveAndReimport();
            var meshes=AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<MeshRenderer>();
            var target=GameObject.Find("S04V_Radio_Structure").GetComponent<MeshRenderer>();
            Material[] Match(MeshRenderer mesh)=>mesh.sharedMaterials.Select(m=>
            {
                var match=target.sharedMaterials.FirstOrDefault(x=>x&&x.name==m.name)??AssetDatabase.LoadAssetAtPath<Material>(Root+"/Art/Stage04/Materials/"+m.name+".mat");
                if(!match)throw new InvalidOperationException("Materiał radia: "+m.name);
                return match;
            }).ToArray();
            var body=meshes.Single(m=>m.name=="Replacement_Radio_Body");
            var volume=meshes.Single(m=>m.name=="Separate_Volume_Knob");
            var knobMaterials=Match(volume);
            target.GetComponent<MeshFilter>().sharedMesh=body.GetComponent<MeshFilter>().sharedMesh;
            target.sharedMaterials=Match(body);
            var knob=new GameObject("Radio • pokrętło głośności");
            knob.transform.SetParent(target.transform,false);
            knob.AddComponent<MeshFilter>().sharedMesh=volume.GetComponent<MeshFilter>().sharedMesh;
            var render=knob.AddComponent<MeshRenderer>();
            render.sharedMaterials=knobMaterials;
            render.receiveGI=ReceiveGI.LightProbes;
            render.lightProbeUsage=LightProbeUsage.BlendProbes;
            render.reflectionProbeUsage=ReflectionProbeUsage.BlendProbes;
            var frame=JsonUtility.FromJson<Axis>(File.ReadAllText(Art+"/RadioPivot.json"));
            var pivot=new GameObject("Radio_VolumePivot").transform;
            pivot.SetParent(target.transform.parent,true);
            var p=frame.position; var d=frame.direction;
            pivot.SetPositionAndRotation(new Vector3(p[0],p[1],p[2]),Quaternion.LookRotation(new Vector3(d[0],d[1],d[2]),Vector3.up));
            knob.transform.SetParent(pivot,true);
            var radio=GameObject.Find("Station_Radio").GetComponent<AYSStation>();
            radio.volumeKnob=pivot;
            Record(radio);Record(target);
        }

        static void ImportUi()
        {
            foreach(string item in new[]{"Paper","PhoneWallpaper","Pointer"})
            {
                string path=Root+"/Resources/AYS07/"+item+".png";
                if(AssetImporter.GetAtPath(path) is not TextureImporter importer)throw new FileNotFoundException(path);
                importer.wrapMode=item=="Paper"?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
                importer.mipmapEnabled=false;
                importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.textureType=item=="Pointer"?TextureImporterType.Cursor:TextureImporterType.Default;
                importer.alphaIsTransparency=item!="PhoneWallpaper";
                importer.isReadable=item=="Pointer";
                importer.SaveAndReimport();
            }
        }
    }
}
