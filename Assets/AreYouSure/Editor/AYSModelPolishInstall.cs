using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace AreYouSure
{
    static class AYSModelPolishInstall
    {
        const string Art="Assets/AreYouSure/Art/ModelPolish";
        const string Kitchen="SM_Kitchen_SouthCabinets";
        const string Ward="PostProcessing • wnętrze domu";
        const string RootName="Korekty modeli • wyposażenie";
        [Serializable] sealed class Fixture { public float[] opening,axis; }
        static readonly string[] models={"DeskLamp","Mouse","Curtains","DiningChair","DiningChair_B","Sofa"};

        static GameObject Find(string name)=>GameObject.Find(name)??throw new InvalidOperationException(name);
        static MeshRenderer Surface(string name)=>Find(name).GetComponent<MeshRenderer>();
        static string MatPath(string name)=>"Assets/AreYouSure/Art/Materials/"+name+".mat";

        public static string Apply()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.name!="AreYouSure_VerticalSlice"||!GameObject.Find(Ward)||EditorApplication.isPlaying)
                throw new InvalidOperationException("Otwórz aktualną scenę ARE YOU SURE? w URP i w Edit Mode.");
            if(GameObject.Find(RootName))throw new InvalidOperationException("Korekty są już obecne w scenie.");
            var root=new GameObject(RootName).transform;
            InstallModels();
            Desk();
            Remove("S04G_Jacket_Blue");
            Wall();
            FitKitchen(root);
            Rug("SM_Bedroom_GeometricRug","Rug_Bedroom_Mosaic");
            Rug("SM_LivingRoom_MedallionRug","Rug_Living_Mosaic");
            Physics.SyncTransforms();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new IOException(scene.path);
            return "Zapisano wyposażenie, listwę, cztery fronty unoszone i dwa dywany.";
        }

        public static string Refine()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.name!="AreYouSure_VerticalSlice"||!GameObject.Find(RootName)||EditorApplication.isPlaying)
                throw new InvalidOperationException("Potrzebna jest zapisana scena ARE YOU SURE? w Edit Mode.");
            InstallModels();
            DeskLight();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return "Dopasowano styki drewna i kąt światła pod kloszem.";
        }

        public static string JoinHallPlaster()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.name!="AreYouSure_VerticalSlice"||!GameObject.Find(RootName)||EditorApplication.isPlaying)
                throw new InvalidOperationException("Potrzebna jest zapisana scena ARE YOU SURE? w Edit Mode.");
            const float seam=-2.480f,end=-2.620f;
            var hall=Surface("SM_Wall_BathEastPartition");
            var side=Surface("SM_Wall_BathNorthPartition");
            var east=UnityEngine.Object.Instantiate(hall.GetComponent<MeshFilter>().sharedMesh);
            var vertices=east.vertices;
            var uv=east.uv;
            int[] face=east.GetTriangles(1);
            var xyz=vertices.Select(hall.transform.TransformPoint).ToArray();
            Vector2 gradient=Vector2.zero;
            for(int i=0;i<face.Length;i+=3)
            {
                int j=face[i],k=face[i+1],m=face[i+2];
                if(!HallFace(xyz[j])||!HallFace(xyz[k])||!HallFace(xyz[m]))continue;
                var b=xyz[k]-xyz[j];var c=xyz[m]-xyz[j];
                float d=b.y*c.z-b.z*c.y;
                if(Mathf.Abs(d)<.00001f)continue;
                gradient=(b.y*(uv[m]-uv[j])-c.y*(uv[k]-uv[j]))/d;
                break;
            }
            int moved=0;
            foreach(int index in face.Distinct())
            {
                var point=xyz[index];
                if(!HallFace(point)||Mathf.Abs(point.z-seam)>.001f)continue;
                point.z=end;
                vertices[index]=hall.transform.InverseTransformPoint(point);
                uv[index]+=gradient*(end-seam);
                moved++;
            }
            if(moved<2)throw new InvalidOperationException("Brak wspólnej krawędzi tynku.");
            east.vertices=vertices;
            east.uv=uv;
            east.RecalculateBounds();
            east.RecalculateTangents();
            AssetDatabase.CreateAsset(east,Art+"/Hall_Plaster_Continuous.asset");
            SharedMesh(hall,east);

            var north=UnityEngine.Object.Instantiate(side.GetComponent<MeshFilter>().sharedMesh);
            var adjoining=north.GetTriangles(1);
            var world=north.vertices.Select(side.transform.TransformPoint).ToArray();
            var remaining=new List<int>();
            for(int i=0;i<adjoining.Length;i+=3)
            {
                int a=adjoining[i],b=adjoining[i+1],c=adjoining[i+2];
                if(HallFace(world[a])&&HallFace(world[b])&&HallFace(world[c]))continue;
                remaining.Add(a);remaining.Add(b);remaining.Add(c);
            }
            if(remaining.Count==adjoining.Length)throw new InvalidOperationException("Brak podwójnego boku tynku.");
            north.SetTriangles(remaining,1);
            AssetDatabase.CreateAsset(north,Art+"/Bath_Partition_Adjoining.asset");
            SharedMesh(side,north);
            foreach(var name in new[]{"SM_Skirting_BathEastPartition_3_03","SM_Skirting_BathEastPartition_3_03_Cap"})
                KeepUnbatched(Find(name));
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.DeleteAsset(Art+"/Hall_Plaster_Corner.asset");
            return $"Przedłużono tynk o {Mathf.Abs(end-seam)*100:F0} cm, przesunięte wierzchołki {moved}.";
        }

        static void SharedMesh(MeshRenderer r,Mesh mesh)
        {
            var component=r.GetComponent<MeshFilter>();
            component.sharedMesh=mesh;
            PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            KeepUnbatched(r.gameObject);
        }

        static void KeepUnbatched(GameObject go) => GameObjectUtility.SetStaticEditorFlags(go,
            GameObjectUtility.GetStaticEditorFlags(go)&~StaticEditorFlags.BatchingStatic);

        static void InstallModels()
        {
            string path=Art+"/Models.fbx";
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            importer.generateSecondaryUV=true;
            importer.importNormals=ModelImporterNormals.Import;
            importer.importTangents=ModelImporterTangents.CalculateMikk;
            importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation=ModelImporterMaterialLocation.InPrefab;
            importer.importAnimation=false;
            importer.SaveAndReimport();
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<MeshRenderer>()
                .ToDictionary(mesh=>mesh.name);
            foreach(var model in models)
            {
                string key=$"S04V_{model}_Structure";
                var existing=Surface(key);
                var replacement=source[key];
                var materials=existing.sharedMaterials.ToDictionary(material=>material.name);
                existing.GetComponent<MeshFilter>().sharedMesh=replacement.GetComponent<MeshFilter>().sharedMesh;
                existing.sharedMaterials=replacement.sharedMaterials.Select(material=>materials[material.name]).ToArray();
                MakeProbeLit(existing);
                PrefabUtility.RecordPrefabInstancePropertyModifications(existing);
                PrefabUtility.RecordPrefabInstancePropertyModifications(existing.GetComponent<MeshFilter>());
            }
        }

        static void MakeProbeLit(MeshRenderer r)
        {
            var flags=GameObjectUtility.GetStaticEditorFlags(r.gameObject);
            GameObjectUtility.SetStaticEditorFlags(r.gameObject,flags & ~(StaticEditorFlags.BatchingStatic|StaticEditorFlags.ContributeGI));
            r.receiveGI=ReceiveGI.LightProbes;
            r.lightmapIndex=-1;
            r.lightProbeUsage=LightProbeUsage.BlendProbes;
        }

        static void Desk()
        {
            var chair=Find("S04G_OfficeChair").transform;
            chair.SetPositionAndRotation(new Vector3(-1.51f,0,-7.95f),Quaternion.AngleAxis(-22,Vector3.up)*chair.rotation);
            var chairMesh=Surface("S04V_OfficeChair_Structure");
            MakeProbeLit(chairMesh);
            var col=Find("COL_OfficeChair_Stage07").GetComponent<BoxCollider>();
            col.transform.position=chairMesh.bounds.center;
            col.center=Vector3.zero;
            col.size=chairMesh.bounds.size-new Vector3(.060f,.04f,.05f);
            var mouse=Find("S04G_Mouse").transform;
            mouse.rotation=Quaternion.AngleAxis(180,Vector3.up)*mouse.rotation;
            var mouseMesh=Surface("S04V_Mouse_Structure");
            var mat=Surface("S04V_Mousepad_Structure").bounds;
            mouse.position+=new Vector3(mat.center.x-mouseMesh.bounds.center.x,mat.max.y-mouseMesh.bounds.min.y+.0007f,mat.center.z-mouseMesh.bounds.center.z);
            Remove("PC_Cables");
            var oldWire=Surface("SM_Bedroom_Desk_Detail_AnglepoiseLamp_Cord");
            oldWire.enabled=false;
            DeskLight();
        }

        static void DeskLight()
        {
            var usb=Surface("SM_Bedroom_Desk_Detail_USB_Lead");
            usb.enabled=false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(usb);
            var spec=JsonUtility.FromJson<Fixture>(File.ReadAllText(Art+"/Lamp.json"));
            Vector3 opening=Vector(spec.opening),axis=Vector(spec.axis).normalized;
            var lamp=Find("Gabinet • lampka").GetComponent<Light>();
            lamp.transform.SetPositionAndRotation(opening+axis*.012f,Quaternion.LookRotation(axis,Vector3.up));
            lamp.spotAngle=54;
            lamp.innerSpotAngle=28;
            lamp.intensity=1.32f;
            lamp.range=1.35f;
            lamp.shadowNearPlane=.025f;
            EditorUtility.SetDirty(lamp);
        }

        static Vector3 Vector(float[] values)=>new(values[0],values[1],values[2]);

        static void Remove(string name)
        {
            var go=Find(name);
            go.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(go);
        }

        static bool HallFace(Vector3 point)=>Mathf.Abs(point.x+2.92f)<.001f;

        static void Wall()
        {
            var east=Surface("SM_Wall_BathEastPartition");
            var north=Surface("SM_Wall_BathNorthPartition");
            var eastMesh=east.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] source=eastMesh.vertices;
            Vector2[] sourceUv=eastMesh.uv;
            int[] sourceFace=eastMesh.GetTriangles(1);
            Vector3 a=Vector3.zero,b=Vector3.zero,c=Vector3.zero;
            Vector2 uvA=Vector2.zero,uvB=Vector2.zero,uvC=Vector2.zero;
            for(int i=0;i<sourceFace.Length;i+=3)
            {
                a=east.transform.TransformPoint(source[sourceFace[i]]);
                b=east.transform.TransformPoint(source[sourceFace[i+1]]);
                c=east.transform.TransformPoint(source[sourceFace[i+2]]);
                if(!HallFace(a)||!HallFace(b)||!HallFace(c))continue;
                uvA=sourceUv[sourceFace[i]];uvB=sourceUv[sourceFace[i+1]];uvC=sourceUv[sourceFace[i+2]];
                break;
            }
            var ab=b-a;var ac=c-a;
            float determinant=ab.y*ac.z-ab.z*ac.y;
            if(Mathf.Abs(determinant)<.0001f)throw new InvalidOperationException("Brak powierzchni tynku w holu.");
            var filter=north.GetComponent<MeshFilter>();
            var mesh=UnityEngine.Object.Instantiate(filter.sharedMesh);
            mesh.name="Wspólny tynk narożnika holu";
            var vertices=mesh.vertices;
            var uvs=mesh.uv;
            var plaster=mesh.GetTriangles(1).ToList();
            var jamb=mesh.GetTriangles(2);
            var remaining=new List<int>();
            for(int i=0;i<jamb.Length;i+=3)
            {
                var indices=new[]{jamb[i],jamb[i+1],jamb[i+2]};
                if(!indices.All(index=>HallFace(north.transform.TransformPoint(vertices[index]))))
                {
                    remaining.AddRange(indices);
                    continue;
                }
                foreach(int index in indices)
                {
                    var p=north.transform.TransformPoint(vertices[index])-a;
                    float u=(p.y*ac.z-p.z*ac.y)/determinant;
                    float v=(ab.y*p.z-ab.z*p.y)/determinant;
                    uvs[index]=uvA+(uvB-uvA)*u+(uvC-uvA)*v;
                    plaster.Add(index);
                }
            }
            if(remaining.Count==jamb.Length)throw new InvalidOperationException("Nie znaleziono końca ściany przy łazience.");
            mesh.uv=uvs;
            mesh.SetTriangles(plaster,1);
            mesh.SetTriangles(remaining,2);
            mesh.RecalculateTangents();
            AssetDatabase.CreateAsset(mesh,Art+"/Hall_Plaster_Corner.asset");
            filter.sharedMesh=mesh;
            PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
            foreach(var n in new[]{"SM_Skirting_BathEastPartition_3_03","SM_Skirting_BathEastPartition_3_03_Cap"})
            {
                var r=Surface(n);var t=r.transform;
                var original=r.bounds;
                float extension=.161f;
                var local=t.InverseTransformDirection(Vector3.back);
                int axis=Mathf.Abs(local.x)>.8f?0:Mathf.Abs(local.y)>.8f?1:2;
                var scale=t.localScale;
                scale[axis]*=(original.size.z+extension)/original.size.z;
                t.localScale=scale;
                t.position+=original.center+Vector3.back*(extension*.5f)-r.bounds.center;
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            }
        }

        static GameObject Part(Transform parent,string name,PrimitiveType form,Vector3 position,Vector3 scale,Material material)
        {
            var obj=GameObject.CreatePrimitive(form);
            obj.name=name;
            obj.transform.SetParent(parent,false);
            obj.transform.position=position;
            obj.transform.localScale=scale;
            UnityEngine.Object.DestroyImmediate(obj.GetComponent<Collider>());
            var r=obj.GetComponent<MeshRenderer>();
            if(material)r.sharedMaterial=material;
            MakeProbeLit(r);
            return obj;
        }

        static void FitKitchen(Transform root)
        {
            var old=Find("COL_"+Kitchen).GetComponent<BoxCollider>();
            var b=old.bounds;
            const float top=.895f;
            float bottom=b.min.y;
            old.transform.position=new Vector3(b.center.x,(top+bottom)*.5f,b.center.z);
            old.center=Vector3.zero;
            old.size=new Vector3(b.size.x,top-bottom,b.size.z);
            var cabinetLeft=Find(Kitchen+"_UpperCabinet_2").transform;
            cabinetLeft.position+=Vector3.left*.130f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(cabinetLeft);
            var metal=AssetDatabase.LoadAssetAtPath<Material>(MatPath("M_AYS_Metal_Bare"));
            foreach(int n in new[]{1,2})
            {
                string key=Kitchen+"_UpperCabinet_"+n;
                var cabinet=Find(key).transform;
                var oldCase=Surface(key+"_Case");
                var box=oldCase.bounds;
                var lumber=oldCase.sharedMaterial;
                oldCase.enabled=false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(oldCase);
                var storage=new GameObject("Korpus z półką • "+n).transform;
                storage.SetParent(root,false);
                const float board=.019f;
                float front=box.min.z+.018f;
                float depth=box.max.z-front;
                float middle=front+depth*.5f;
                void Board(string title,Vector3 mid,Vector3 size,bool collision)
                {
                    var part=Part(storage,title,PrimitiveType.Cube,mid,size,lumber);
                    if(collision)part.AddComponent<BoxCollider>();
                }
                Board("Plecy",new Vector3(box.center.x,box.center.y,box.max.z-board*.5f),new Vector3(box.size.x,box.size.y,board),true);
                foreach(float edge in new[]{box.min.x+board*.5f,box.max.x-board*.5f})
                    Board("Bok z połączeniem na kołki",new Vector3(edge,box.center.y,middle),new Vector3(board,box.size.y,depth),true);
                foreach(float y in new[]{box.min.y+board*.5f,box.max.y-board*.5f,box.center.y-.025f})
                    Board("Półka",new Vector3(box.center.x,y,middle+.01f),new Vector3(box.size.x-2*board,board,depth-.02f),true);
                for(int leaf=1;leaf<=2;leaf++)
                    AddLift(root,cabinet,key,n,leaf,metal);
            }
        }

        static void AddLift(Transform sceneRoot,Transform cabinet,string key,int number,int leaf,Material metal)
        {
            string prefix=key+"_Door_"+leaf;
            var front=Surface(prefix+"_Front");
            var panel=Surface(prefix+"_Panel");
            var b=front.bounds;
            var pivot=new GameObject($"Front unoszony {number}.{leaf}").transform;
            pivot.SetParent(sceneRoot,false);
            pivot.position=new Vector3(b.center.x,b.max.y+.001f,b.center.z);
            foreach(var r in new[]{front,panel})
            {
                // Copy the panel visuals so their imported prefab hierarchy remains intact.
                var copy=new GameObject(r==front?"Rama frontu":"Płycina frontu");
                copy.transform.SetParent(pivot,false);
                copy.transform.SetPositionAndRotation(r.transform.position,r.transform.rotation);
                copy.transform.localScale=r.transform.lossyScale;
                copy.AddComponent<MeshFilter>().sharedMesh=r.GetComponent<MeshFilter>().sharedMesh;
                var output=copy.AddComponent<MeshRenderer>();
                output.sharedMaterials=r.sharedMaterials;
                MakeProbeLit(output);
                r.enabled=false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
            foreach(var r in cabinet.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.name.StartsWith(prefix,StringComparison.Ordinal)&&r.name.Contains("Handle")))
            {
                r.enabled=false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
            var grip=new Vector3(b.center.x,b.min.y+.062f,b.min.z-.026f);
            float half=b.size.x*.196f;
            var bar=Part(pivot,"Szczotkowany uchwyt dolny",PrimitiveType.Cylinder,grip,new Vector3(.011f,half+.003f,.011f),metal);
            bar.transform.rotation=Quaternion.Euler(0,0,90);
            foreach(float sign in new[]{-1f,1f})
            {
                var post=Part(pivot,"Mocowanie uchwytu",PrimitiveType.Cylinder,grip+new Vector3(half*sign,0,.013f),new Vector3(.012f,.014f,.012f),metal);
                post.transform.rotation=Quaternion.Euler(90,0,0);
            }
            var box=pivot.gameObject.AddComponent<BoxCollider>();
            box.center=pivot.InverseTransformPoint(b.center+Vector3.back*.017f);
            box.size=new Vector3(b.size.x-.006f,b.size.y-.003f,.039f);
            float side=b.center.x-b.size.x*.42f;
            var fixedAnchor=new Vector3(side,b.max.y-.15f,b.center.z+.147f);
            var end=pivot.InverseTransformPoint(new Vector3(side,b.max.y-.20f,b.center.z+.012f));
            var stay=Part(sceneRoot,"Ramię podnośnika",PrimitiveType.Cylinder,fixedAnchor,Vector3.one,metal).transform;
            var hinge=Part(sceneRoot,"Górny zawias",PrimitiveType.Cylinder,pivot.position+new Vector3(-b.size.x*.37f,0,.010f),new Vector3(.020f,.017f,.020f),metal);
            hinge.transform.rotation=Quaternion.Euler(0,0,90);
            pivot.gameObject.AddComponent<AYSDoor>().ConfigureLift(stay,fixedAnchor,end);
        }

        static void Rug(string original,string artwork)
        {
            var r=Surface(original);
            var originalBounds=r.bounds;
            var filter=r.GetComponent<MeshFilter>();
            var mesh=UnityEngine.Object.Instantiate(filter.sharedMesh);
            mesh.name=artwork;
            mesh.uv=mesh.vertices.Select(v=>r.transform.TransformPoint(v)).Select(p=>new Vector2(
                (p.x-originalBounds.min.x)/originalBounds.size.x,(p.z-originalBounds.min.z)/originalBounds.size.z)).ToArray();
            mesh.RecalculateTangents();
            AssetDatabase.CreateAsset(mesh,Art+"/"+artwork+".asset");
            filter.sharedMesh=mesh;
            var material=new Material(r.sharedMaterial) { name=artwork };
            material.SetColor("_BaseColor",Color.white);
            material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/"+artwork+".png"));
            material.SetTextureScale("_BaseMap",Vector2.one);
            material.SetTextureOffset("_BaseMap",Vector2.zero);
            material.SetFloat("_BumpScale",.24f);
            material.SetFloat("_Smoothness",.13f);
            AssetDatabase.CreateAsset(material,Art+"/"+artwork+".mat");
            r.sharedMaterial=material;
            PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
            PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            foreach(var overlay in r.transform.parent.GetComponentsInChildren<MeshRenderer>().Where(p=>p.name.StartsWith(original+"_",StringComparison.Ordinal)&&!p.name.Contains("Fringe")))
            {
                overlay.enabled=false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(overlay);
            }
        }
    }
}
