using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace AreYouSure.EditorTools
{
    public static class AYSStage06Polish
    {
        const string Assets="Assets/AreYouSure/Art/Stage06";
        [Serializable] sealed class Fixture { public float[] opening,axis; }

        public static string TuneFixtures()
        {
            string path=Assets+"/DeskLamp.fbx";
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            importer.generateSecondaryUV=true;
            importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation=ModelImporterMaterialLocation.InPrefab;
            importer.importNormals=ModelImporterNormals.Import;
            importer.importTangents=ModelImporterTangents.CalculateMikk;
            importer.importAnimation=false;
            importer.SaveAndReimport();
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentInChildren<MeshRenderer>();
            var desk=GameObject.Find("S04V_DeskLamp_Structure").GetComponent<MeshRenderer>();
            var prior=desk.sharedMaterials.ToDictionary(m=>m.name);
            var materials=model.sharedMaterials.Select(m=>prior[m.name]).ToArray();
            desk.GetComponent<MeshFilter>().sharedMesh=model.GetComponent<MeshFilter>().sharedMesh;
            desk.sharedMaterials=materials;
            var alignment=JsonUtility.FromJson<Fixture>(System.IO.File.ReadAllText(Assets+"/LampOrientation.json"));
            var task=GameObject.Find("Gabinet • lampka");
            var opening=new Vector3(alignment.opening[0],alignment.opening[1],alignment.opening[2]);
            var axis=new Vector3(alignment.axis[0],alignment.axis[1],alignment.axis[2]).normalized;
            task.transform.SetPositionAndRotation(opening+axis*.035f,Quaternion.LookRotation(axis,Vector3.up));
            var light=task.GetComponent<Light>();
            light.intensity=1.27f;
            light.spotAngle=96;
            light.innerSpotAngle=51;
            light.range=2.16f;

            var pendant=GameObject.Find("S05G_KitchenPendant_Solid").GetComponent<MeshRenderer>();
            var bulb=AssetDatabase.LoadAssetAtPath<Material>(Assets+"/PendantOpal.mat");
            if(!bulb)
            {
                bulb=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                bulb.SetColor("_BaseColor",new Color(1f,.79f,.50f,1));
                AssetDatabase.CreateAsset(bulb,Assets+"/PendantOpal.mat");
            }
            pendant.sharedMaterials=pendant.sharedMaterials.Select(m=>m.name=="MAT_S04_LampWarm"?bulb:m).ToArray();
            EditorUtility.SetDirty(desk);
            EditorUtility.SetDirty(light);
            var scene=EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return "Oprawa biurka wycelowana przez obrócony klosz. Opalowa żarówka w oprawie kuchennej.";
        }

        public static string Apply()
        {
            var scene=EditorSceneManager.GetActiveScene();
            if(scene.name!="AreYouSure_VerticalSlice" || EditorApplication.isPlaying)
                throw new InvalidOperationException("Potrzebna jest główna scena w Edit Mode.");
            var all=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<Transform>(true)).ToArray();
            Transform Find(string name)=>all.Single(t=>t.name==name);
            if(all.Any(t=>t.name=="Stage 06 • korekty otoczenia"))return "Korekty otoczenia już zapisane.";
            var house=Find("ARE_YOU_SURE");
            if(!AssetDatabase.IsValidFolder(Assets))AssetDatabase.CreateFolder("Assets/AreYouSure/Art","Stage06");

            var shelf=Find("SM_Hallway_KeyShelf_01");
            var shelfItems=all.Where(t=>t.parent==shelf.parent &&
                (t.name.StartsWith("SM_Hallway_Key",StringComparison.Ordinal) || t.name=="SM_Hallway_Envelope"))
                .ToArray();
            foreach(var item in shelfItems)Move(item,new Vector3(0,0,.43f));

            foreach(string piece in new[]{"Glass","Mount","Rim","Stem"})
                Find("SM_Kitchen_Ceiling"+piece).gameObject.SetActive(false);
            var hallCeiling=Find("SM_Ceiling_Hall");
            var hallEntry=Find("SM_Ceiling_HallEntry");
            MakeHallCeiling(hallCeiling,hallEntry);

            var cloth=Find("S05G_Linen_Bath");
            const float edge=-.648f;
            ScaleX(cloth,edge,.60f,"Bathroom curtain • clear of vanity");

            var southCabinets=Find("SM_Kitchen_SouthCabinets");
            var right=all.Where(t=>t.parent==southCabinets &&
                (t.name.StartsWith("SM_Kitchen_SouthCabinets_Right_",StringComparison.Ordinal) ||
                 t.name=="SM_Kitchen_SouthCabinets_Worktop_Right")).ToArray();
            var cabinetWidth=NewChild(southCabinets,"Prep cabinet • 6 mm appliance clearance");
            cabinetWidth.position=new Vector3(-10.018f,0,0);
            foreach(var piece in right)piece.SetParent(cabinetWidth,true);
            var cabinetScale=cabinetWidth.localScale;
            cabinetScale.x*=.8704f;
            cabinetWidth.localScale=cabinetScale;

            const string counter="SM_Kitchen_Counter_Details_";
            Move(Find(counter+"ChoppingBoard"),new Vector3(-.018f,-.0068f,0));
            Move(Find(counter+"BreadKnife"),new Vector3(-.082f,-.0088f,-.014f));
            foreach(string item in new[]{"Stockpot","FryingPan","StovetopKettle"})
                Move(Find(counter+item),new Vector3(0,-.0070f,0));
            var kettle=Find(counter+"StovetopKettle");
            var enamel=Find(counter+"StovetopKettle_Kettle").GetComponent<Renderer>().sharedMaterial;
            var metal=Find(counter+"StovetopKettle_Handle").GetComponent<Renderer>().sharedMaterial;
            AddKettleLid(kettle,enamel,metal);

            // The replacement bench has no internal shoe shelf. Seat the older shoes below it on the hall floor.
            foreach(var shoe in all.Where(t=>t.parent==shelf.parent && t.name.StartsWith("SM_Hallway_Shoe_",StringComparison.Ordinal)))
                Move(shoe,new Vector3(0,-.1588f,0));

            var task=Find("Gabinet • lampka");
            var opening=new Vector3(-.5467f,1.148f,-7.37818f);
            var direction=new Vector3(-.29695f,-.86163f,-.41161f).normalized;
            var deskSpot=task.GetComponent<Light>();
            task.SetPositionAndRotation(opening+direction*.046f,Quaternion.LookRotation(direction,Vector3.up));
            deskSpot.intensity=.88f;
            deskSpot.spotAngle=84;
            deskSpot.innerSpotAngle=49;
            deskSpot.range=1.84f;
            Find("Gabinet • wypełnienie").GetComponent<Light>().enabled=false;
            Find("Gabinet • ekran").GetComponent<Light>().intensity=.13f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(task);
            EditorUtility.SetDirty(deskSpot);

            NewChild(house,"Stage 06 • korekty otoczenia");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"Przesunięto {shelfItems.Length} elementów półki, dopasowano {right.Length} części szafki, sufit, firankę, lampy i akcesoria.";
        }

        static Transform NewChild(Transform parent,string name)
        {
            var child=new GameObject(name).transform;
            child.SetParent(parent,false);
            return child;
        }

        static void Move(Transform item,Vector3 offset)
        {
            item.position+=offset;
            PrefabUtility.RecordPrefabInstancePropertyModifications(item);
        }

        static void ScaleX(Transform item,float fixedX,float factor,string name)
        {
            var scale=NewChild(item.parent,name);
            scale.position=new(fixedX,item.position.y,item.position.z);
            item.SetParent(scale,true);
            var size=scale.localScale;
            size.x*=factor;
            scale.localScale=size;
        }

        static void MakeHallCeiling(Transform oldHall,Transform oldEntry)
        {
            var oldRenderer=oldHall.GetComponent<MeshRenderer>();
            var mount=NewChild(oldHall.parent,"SM_Ceiling_Hall_Continuous");
            var child=mount.gameObject;
            var verts=new List<Vector3>();
            var indices=new List<int>();
            var uv=new List<Vector2>();
            var uv2=new List<Vector2>();
            const float y=2.650f,Z=-3.930f;
            var corners=new Vector3[]
            {
                new(-6.65f,y,Z),new(-2.92f,y,Z),new(-.25f,y,Z),
                new(-.25f,y,-2.62f),new(-2.92f,y,-2.62f),new(-2.92f,y,-.25f),
                new(-6.65f,y,-.25f),new(-6.65f,y,-2.62f)
            };
            foreach(var point in corners)
            {
                verts.Add(mount.InverseTransformPoint(point));
                uv.Add(new(point.x*.50f,point.z*.50f));
                uv2.Add(new(Mathf.InverseLerp(-6.65f,-.25f,point.x)*.94f+.03f,
                    Mathf.InverseLerp(Z,-.25f,point.z)*.94f+.03f));
            }
            indices.AddRange(new[]{0,1,4,0,4,7,1,2,3,1,3,4,7,4,5,7,5,6});
            var mesh=new Mesh { name="Hall continuous ceiling" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(indices,0);
            mesh.SetUVs(0,uv);
            mesh.SetUVs(1,uv2);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            SaveMesh(mesh,"HallCeiling");
            child.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=child.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=oldRenderer.sharedMaterial;
            renderer.receiveGI=ReceiveGI.Lightmaps;
            renderer.shadowCastingMode=ShadowCastingMode.TwoSided;
            GameObjectUtility.SetStaticEditorFlags(child,GameObjectUtility.GetStaticEditorFlags(oldHall.gameObject));
            oldHall.GetComponent<Renderer>().enabled=false;
            oldEntry.GetComponent<Renderer>().enabled=false;
        }

        static void AddKettleLid(Transform kettle,Material enamel,Material metal)
        {
            var lid=NewChild(kettle,"Kettle • seated lid");
            lid.SetPositionAndRotation(new(-8.865f,1.0621f,-.420f),Quaternion.identity);
            AddLathe(lid,"KettleLid",enamel,new[]{new Vector2(0,0),new(.023f,0),new(.031f,.003f),
                new(.030f,.007f),new(.024f,.012f),new(0,.014f)});
            AddLathe(lid,"KettleLidKnob",metal,new[]{new Vector2(0,.012f),new(.007f,.012f),new(.008f,.016f),
                new(.011f,.021f),new(.012f,.026f),new(.010f,.029f),new(0,.030f)});
        }

        static void AddLathe(Transform parent,string name,Material material,Vector2[] profile)
        {
            const int samples=32;
            var verts=new Vector3[profile.Length*samples];
            var uv=new Vector2[verts.Length];
            var indices=new List<int>();
            for(int j=0;j<profile.Length;j++)
            for(int i=0;i<samples;i++)
            {
                float phase=2*Mathf.PI*i/samples;
                var p=profile[j];
                int current=j*samples+i;
                verts[current]=new(Mathf.Cos(phase)*p.x,p.y,Mathf.Sin(phase)*p.x);
                uv[current]=new(verts[current].x*4,verts[current].z*4);
                if(j==0)continue;
                int next=j*samples+(i+1)%samples;
                if(p.x>0)indices.AddRange(new[]{current,next,current-samples});
                if(profile[j-1].x>0)indices.AddRange(new[]{next,next-samples,current-samples});
            }
            var mesh=new Mesh { name=name,vertices=verts,triangles=indices.ToArray(),uv=uv };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            SaveMesh(mesh,name);
            var obj=NewChild(parent,name).gameObject;
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.lightProbeUsage=LightProbeUsage.BlendProbes;
        }

        static void SaveMesh(Mesh mesh,string name)
        {
            string path=Assets+"/"+name+".asset";
            if(AssetDatabase.LoadAssetAtPath<Mesh>(path))
                throw new InvalidOperationException("Siatka już istnieje: "+path);
            AssetDatabase.CreateAsset(mesh,path);
        }
    }
}
