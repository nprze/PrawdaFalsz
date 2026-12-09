using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AreYouSure
{
    public static partial class AYSStage08Install
    {
        const string LayoutRoot="Korekta układu domu";
        const string LayoutArt="Assets/AreYouSure/Art/Stage08/Layout";
        const float Join=-2.62f, Bend=-3.13f, Back=-3.93f;
        static readonly Vector2[] HallEdge={new(-2.920f,Join),new(-2.920f,Bend),new(-2.509f,Back)};
        static readonly Vector2[] BathEdge={new(-2.780f,Join),new(-2.780f,-3.096f),new(-2.352f,Back)};
        static IEnumerable<Transform> SceneObjects()=>UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);

        public static string CorrectRooms()
        {
            ValidateScene();
            if(GameObject.Find(LayoutRoot))return "Korekta jest już w scenie.";
            var root=new GameObject(LayoutRoot).transform;
            Architecture(root);
            RepositionBathroom(root);
            FixHall();
            FixMedia();
            RecordCorrectedViews();
            Physics.SyncTransforms();
            Save();
            return "Powiększono łazienkę o dawne ślepe przejście. Uchył narożnika zostawia dojście do sypialni.";
        }

        static void SetPose(Transform t,Vector3 position,Quaternion rotation)
        {
            t.SetPositionAndRotation(position,rotation);
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        }

        static void Shift(IEnumerable<Transform> nodes,Vector3 from,Vector3 to,Quaternion turn)
        {
            var selected=nodes.ToHashSet();
            foreach(var t in selected)
            {
                bool ancestor=false;
                for(var p=t.parent;p;p=p.parent)
                    if(selected.Contains(p)){ancestor=true;break;}
                if(!ancestor)SetPose(t,to+turn*(t.position-from),turn*t.rotation);
            }
        }

        static IEnumerable<Transform> Named(string prefix)=>SceneObjects().Where(t=>t.name.StartsWith(prefix,StringComparison.Ordinal));
        static void Hide(IEnumerable<Transform> nodes)
        {
            foreach(var t in nodes.ToArray())
            {
                t.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject);
            }
        }

        static void Architecture(Transform root)
        {
            var old=Surface("SM_Wall_BathEastPartition");
            var hallPlaster=old.sharedMaterials[1];
            var bathPlaster=old.sharedMaterials[0];
            var hallFloor=Surface("SM_Floor_Hall");
            var bathFloor=Surface("SM_Floor_Bathroom").sharedMaterial;
            var tile=Surface("SM_Tile_BathNorth_01_01").sharedMaterial;
            var trim=Surface("SM_Skirting_BathEastPartition_1_03").sharedMaterial;
            var cap=Surface("SM_Skirting_BathEastPartition_1_03_Cap").sharedMaterial;
            var wall=new Draft(2);
            for(int i=0;i<HallEdge.Length-1;i++)
            {
                wall.Vertical(HallEdge[i],HallEdge[i+1],0,2.65f,Vector3.left,0);
                wall.Vertical(BathEdge[i],BathEdge[i+1],0,2.65f,Vector3.right,1);
                wall.Horizontal(HallEdge[i],BathEdge[i],BathEdge[i+1],HallEdge[i+1],2.65f,Vector3.up,0);
                wall.Horizontal(HallEdge[i],BathEdge[i],BathEdge[i+1],HallEdge[i+1],0,Vector3.down,0);
            }
            wall.Vertical(HallEdge[0],BathEdge[0],0,2.65f,Vector3.forward,0);
            wall.Vertical(HallEdge[2],BathEdge[2],0,2.65f,Vector3.back,1);
            Store(root,"Ściana z załamaniem",wall,true,hallPlaster,bathPlaster);
            Hide(new[]{Tf("SM_Wall_BathNorthPartition"),hallFloor.transform});
            Hide(Named("SM_Skirting_BathNorthPartition").Concat(Named("SM_Tile_BathNorth_")));
            Hide(Named("SM_Skirting_BathEastPartition").Where(t=>t.name.Contains("_03",StringComparison.Ordinal)));
            Hide(Named("SM_Hallway_GalleryRunner_01"));

            var hall=new Draft(1);
            var bath=new Draft(1);
            float Boundary(float z)=>z>=Bend?-2.85f:Mathf.Lerp(-2.85f,-2.431f,(Bend-z)/(Bend-Back));
            var stops=new[]{Join,Bend,Back};
            for(int i=0;i<stops.Length-1;i++)
            {
                float a=stops[i],b=stops[i+1];
                hall.Horizontal(new(-6.65f,a),new(Boundary(a),a),new(Boundary(b),b),new(-6.65f,b),0,Vector3.up,0);
                bath.Horizontal(new(Boundary(a),a),new(-.25f,a),new(-.25f,b),new(Boundary(b),b),0,Vector3.up,0);
            }
            bath.Horizontal(new(-2.78f,-2.48f),new(-.25f,-2.48f),new(-.25f,Join),new(-2.78f,Join),0,Vector3.up,0);
            Store(root,"Posadzka holu",hall,false,hallFloor.sharedMaterial);
            Store(root,"Posadzka powiększonej łazienki",bath,false,bathFloor);
            var bridge=new GameObject("Podłoże w miejscu dawnej ściany");
            bridge.transform.SetParent(root,false);
            var slab=bridge.AddComponent<BoxCollider>();
            slab.center=new Vector3(-1.55f,-.0225f,-2.55f);
            slab.size=new Vector3(2.60f,.045f,.140f);

            var tiles=new Draft(1);
            TileRun(tiles,new(-.25f,-2.481f),new(-.25f,Back),Vector3.left);
            TileRun(tiles,new(-.25f,Back),BathEdge[2],Vector3.forward);
            for(int i=0;i<BathEdge.Length-1;i++)
                TileRun(tiles,BathEdge[i],BathEdge[i+1],Vector3.right);
            Store(root,"Płytki i fugi przy wannie",tiles,false,tile);
            var panel=new Draft(1);
            panel.Vertical(new(-.25f,Back+.003f),BathEdge[2]+new Vector2(0,.003f),.083f,2.65f,Vector3.forward,0);
            Store(root,"Tynk za wanną",panel,false,bathPlaster);

            var skirting=new Draft(2);
            Trim(skirting,new(-2.92f,-2.020f),HallEdge[0],Vector3.left);
            Trim(skirting,new(-2.78f,-2.020f),BathEdge[0],Vector3.right);
            for(int i=0;i<HallEdge.Length-1;i++)
            {
                Trim(skirting,HallEdge[i],HallEdge[i+1],Vector3.left);
                Trim(skirting,BathEdge[i],BathEdge[i+1],Vector3.right);
            }
            Store(root,"Listwy nowej ściany",skirting,false,trim,cap);
        }

        static Vector3 Outward(Vector2 a,Vector2 b,Vector3 toward)
        {
            var tangent=new Vector3(b.x-a.x,0,b.y-a.y).normalized;
            var n=Vector3.Cross(Vector3.up,tangent);
            return Vector3.Dot(n,toward)>=0?n:-n;
        }

        static void TileRun(Draft mesh,Vector2 a,Vector2 b,Vector3 toward)
        {
            Vector3 n=Outward(a,b,toward);
            int columns=Mathf.CeilToInt(Vector2.Distance(a,b)/.232f);
            for(int col=0;col<columns;col++)
            {
                var start=Vector2.Lerp(a,b,(col+.011f)/columns);
                var end=Vector2.Lerp(a,b,(col+.989f)/columns);
                for(int row=0;row<6;row++)
                    mesh.Cover(start,end,.083f+row*.212f,.291f+row*.212f,.0135f,n,0);
            }
        }

        static void Trim(Draft mesh,Vector2 a,Vector2 b,Vector3 toward)
        {
            Vector3 n=Outward(a,b,toward);
            mesh.Cover(a,b,.001f,.076f,.021f,n,0);
            mesh.Cover(a,b,.075f,.087f,.024f,n,1);
        }

        static Renderer Store(Transform parent,string label,Draft pieces,bool collider,params Material[] materials)
        {
            var mesh=pieces.Build(label);
            Unwrapping.GenerateSecondaryUVSet(mesh);
            AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(LayoutArt+"/"+label+".asset"));
            var go=new GameObject(label);
            go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials=materials;
            GameObjectUtility.SetStaticEditorFlags(go,StaticEditorFlags.ContributeGI|StaticEditorFlags.OccludeeStatic);
            if(collider)go.AddComponent<MeshCollider>().sharedMesh=mesh;
            return renderer;
        }

        static void RepositionBathroom(Transform root)
        {
            var before=new Vector3(-1.497f,0,-.249f);
            var after=new Vector3(-.246f,0,-1.454f);
            Quaternion turn=Quaternion.AngleAxis(90,Vector3.up);
            Shift(new[]{Tf("S04G_Sink_Bathroom"),Tf("SM_Bathroom_Vanity_01"),Tf("COL_SM_Bathroom_Vanity_01"),Tf("Łazienka • lustro")}
                .Concat(Named("SM_Bathroom_Basin_Details")),before,after,turn);
            var tubMove=new Vector3(0,0,-1.439f);
            Shift(new[]{Tf("S04G_Bathtub"),Tf("SM_Bathroom_Bathtub_01")}.Concat(Named("COL_SM_Bathroom_Bathtub_01")),
                Vector3.zero,tubMove,Quaternion.identity);
            var bathtub="SM_Bathroom_Bathtub_01_";
            Hide(Named(bathtub).Where(t=>new[]{"Shower","HandShower","Tap","MixerBar","TubSpout"}.Any(key=>t.name.StartsWith(bathtub+key,StringComparison.Ordinal))));
            Shift(new[]{Tf("SM_Bathroom_ShowerCurtain_01")},Vector3.zero,tubMove+Vector3.left*.672f,Quaternion.identity);
            Shift(Named(bathtub+"CurtainRing"),Vector3.zero,Vector3.left*.672f,Quaternion.identity);
            var shower=ImportDetail("Layout/HouseDetails.fbx","BathShower",root,new Vector3(-.688f,0,Back+.009f),Quaternion.identity);
            shower.sharedMaterials=shower.sharedMaterials.Select(m=>PaintMaterial(null,Family(m.name,shower.name)??"Pewter")).ToArray();

            Shift(new[]{Tf("S04G_Radiator_Bathroom")},Vector3.zero,Vector3.back*1.065f,Quaternion.identity);
            Shift(Named("SM_Bathroom_Details_TowelRack"),Vector3.zero,new Vector3(0,.055f,-1.113f),Quaternion.identity);
            Shift(Named("SM_Bathroom_Details_BathMat"),Vector3.zero,new Vector3(-.056f,0,-1.512f),Quaternion.identity);
            var ceiling=Tf("Łazienka • klosz").GetComponent<Light>();
            ceiling.transform.rotation=Quaternion.LookRotation(new Vector3(.016f,-.82f,-.44f));
            ceiling.range=Mathf.Max(ceiling.range,4.35f);
            var aim=new Vector3(-.91f,.92f,-3.57f);
            SoftSpot(root,"Łazienka • odbicie nad wanną",new Vector3(-1.57f,2.32f,-2.62f),aim,new Color(.89f,.94f,1),1.85f,3.8f,104);
        }

        static void FixHall()
        {
            Hide(Named("S04G_Jacket"));
            Shift(Named("SM_Hallway_Mirror_"),Vector3.zero,new Vector3(0,.008f,-2.049f),Quaternion.identity);
            Shift(Named("SM_Hallway_Photo_"),Vector3.zero,new Vector3(-3.13f,0,0),Quaternion.identity);
        }

        static void FixMedia()
        {
            Replace("Layout/HouseDetails.fbx",new[]{"CRT_TV","Bookshelf"});
            Surface("S04V_CRT_TV_Glazing").enabled=false;
            var screen=Tf("TV_Screen");
            SetPose(screen,screen.position+Vector3.left*.003f,screen.rotation);
            var stand=Surface("S04V_TV_Cabinet_Structure").bounds;
            var shell=Surface("S04V_CRT_TV_Structure").bounds;
            if(stand.max.y>shell.min.y+.005f)
                throw new InvalidOperationException("Obudowa telewizora wchodzi w szafkę.");
            Paint(false);
        }

        static void RecordCorrectedViews()
        {
            SetView("CAM_Bathroom_Eye",new Vector3(-1.555f,1.58f,-1.430f),new Vector3(-1.048f,1.13f,-3.180f),65);
            AddView("CAM_Corrected_Bath_Sink",new Vector3(-1.950f,1.62f,-2.330f),new Vector3(-.768f,1.36f,-1.02f),65);
            AddView("CAM_Corrected_Shower",new Vector3(-1.014f,1.53f,-2.460f),new Vector3(-.718f,1.146f,-3.670f),64);
            AddView("CAM_Corrected_Hall",new Vector3(-4.320f,1.60f,-1.59f),new Vector3(-2.923f,1.36f,-2.58f),62);
            AddView("CAM_Corrected_Hooks",new Vector3(-5.058f,1.58f,-1.05f),new Vector3(-6.528f,1.51f,-1.931f),52);
            AddView("CAM_Corrected_TV_Side",new Vector3(-9.85f,1.42f,-5.27f),new Vector3(-10.22f,.727f,-6.306f),52);
            AddView("CAM_Corrected_Bookshelf",new Vector3(-1.77f,1.58f,-7.00f),new Vector3(-1.006f,1.24f,-8.468f),52);
        }

        public static string FinishRoomCorrection()
        {
            ValidateScene();
            if(AssetDatabase.LoadAssetAtPath<Mesh>(LayoutArt+"/Hall finish.asset"))return "Tynk i zasłona zostały już dopasowane.";
            var old=Surface("SM_Wall_BathEastPartition");
            var mesh=UnityEngine.Object.Instantiate(old.GetComponent<MeshFilter>().sharedMesh);
            var vertices=mesh.vertices;
            var uv=mesh.uv;
            var xyz=vertices.Select(old.transform.TransformPoint).ToArray();
            int[] face=mesh.GetTriangles(1);
            bool OnHall(Vector3 p)=>Mathf.Abs(p.x-HallEdge[0].x)<.001f&&p.z>=Join-.002f;
            Vector2 gradient=Vector2.zero;
            for(int i=0;i<face.Length;i+=3)
            {
                int a=face[i],b=face[i+1],c=face[i+2];
                if(!OnHall(xyz[a])||!OnHall(xyz[b])||!OnHall(xyz[c]))continue;
                var span=xyz[b]-xyz[a];
                var rise=xyz[c]-xyz[a];
                float d=span.y*rise.z-span.z*rise.y;
                if(Mathf.Abs(d)<.00001f)continue;
                gradient=(span.y*(uv[c]-uv[a])-rise.y*(uv[b]-uv[a]))/d;
                break;
            }
            int count=0;
            foreach(int i in face.Distinct())
            {
                var p=xyz[i];
                if(!OnHall(p)||Mathf.Abs(p.z-Join)>.002f)continue;
                uv[i]+=gradient*(Bend-p.z);
                p.z=Bend;
                vertices[i]=old.transform.InverseTransformPoint(p);
                count++;
            }
            if(count<2)throw new InvalidOperationException("Nie znaleziono końca tynku od strony holu.");
            mesh.vertices=vertices;
            mesh.uv=uv;
            FinishMesh(old,mesh,"Hall finish");

            var addition=Surface("Ściana z załamaniem");
            mesh=UnityEngine.Object.Instantiate(addition.GetComponent<MeshFilter>().sharedMesh);
            vertices=mesh.vertices;
            face=mesh.GetTriangles(0);
            var keep=new List<int>();
            for(int i=0;i<face.Length;i+=3)
            {
                int a=face[i],b=face[i+1],c=face[i+2];
                if(Mathf.Abs(vertices[a].x-HallEdge[0].x)<.001f&&
                   Mathf.Abs(vertices[b].x-HallEdge[0].x)<.001f&&Mathf.Abs(vertices[c].x-HallEdge[0].x)<.001f)
                    continue;
                keep.AddRange(new[]{a,b,c});
            }
            mesh.SetTriangles(keep,0);
            FinishMesh(addition,mesh,"Wall return");

            var curtain=Surface("SM_Bathroom_ShowerCurtain_01");
            mesh=UnityEngine.Object.Instantiate(curtain.GetComponent<MeshFilter>().sharedMesh);
            vertices=mesh.vertices;
            float center=curtain.bounds.center.x;
            float Gather(float x)=>-1.520f+(x-center)*.54f;
            for(int i=0;i<vertices.Length;i++)
            {
                var p=curtain.transform.TransformPoint(vertices[i]);
                p.x=Gather(p.x);
                vertices[i]=curtain.transform.InverseTransformPoint(p);
            }
            mesh.vertices=vertices;
            mesh.RecalculateNormals();
            FinishMesh(curtain,mesh,"Gathered bath curtain");
            foreach(var ring in Named("SM_Bathroom_Bathtub_01_CurtainRing").ToArray())
            {
                var centerOfRing=ring.GetComponent<Renderer>().bounds.center;
                SetPose(ring,ring.position+Vector3.right*(Gather(centerOfRing.x)-centerOfRing.x),ring.rotation);
            }
            RecordCorrectedViews();
            Save();
            return "Połączono tynk holu i rozsunięto zasłonę znad prysznica.";
        }

        static void FinishMesh(Renderer renderer,Mesh mesh,string asset)
        {
            mesh.name=asset;
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            Unwrapping.GenerateSecondaryUVSet(mesh);
            AssetDatabase.CreateAsset(mesh,LayoutArt+"/"+asset+".asset");
            var filter=renderer.GetComponent<MeshFilter>();
            filter.sharedMesh=mesh;
            PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
        }

        static void AddView(string name,Vector3 position,Vector3 lookAt,float fov)
        {
            var review=UnityEngine.Object.FindFirstObjectByType<AYSReview>();
            if(review.views.Any(v=>v.name==name))
            {
                SetView(name,position,lookAt,fov);
                return;
            }
            review.views=review.views.Append(new AYSView{name=name,position=position,forward=lookAt-position,up=Vector3.up,fov=fov}).ToArray();
            EditorUtility.SetDirty(review);
        }

        sealed class Draft
        {
            readonly List<Vector3> vertices=new();
            readonly List<Vector2> uv=new();
            readonly List<int>[] triangles;
            public Draft(int materials)=>triangles=Enumerable.Range(0,materials).Select(_=>new List<int>()).ToArray();
            static Vector3 P(Vector2 plane,float height)=>new(plane.x,height,plane.y);

            void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 normal,int slot,bool tile=false)
            {
                int begin=vertices.Count;
                vertices.AddRange(new[]{a,b,c,d});
                if(tile)uv.AddRange(new Vector2[]{new(0,0),new(1,0),new(1,1),new(0,1)});
                else if(Mathf.Abs(normal.y)>.5f)uv.AddRange(new[]{a,b,c,d}.Select(p=>new Vector2(p.x,p.z)));
                else
                {
                    var along=(b-a).normalized;
                    uv.AddRange(new[]{a,b,c,d}.Select(p=>new Vector2(Vector3.Dot(p,along),p.y)));
                }
                bool forward=Vector3.Dot(Vector3.Cross(b-a,c-a),normal)>0;
                var offsets=forward?new[]{0,1,2,0,2,3}:new[]{0,2,1,0,3,2};
                triangles[slot].AddRange(offsets.Select(i=>begin+i));
            }

            public void Horizontal(Vector2 a,Vector2 b,Vector2 c,Vector2 d,float h,Vector3 normal,int slot)
                =>Face(P(a,h),P(b,h),P(c,h),P(d,h),normal,slot);
            public void Vertical(Vector2 a,Vector2 b,float bottom,float top,Vector3 normal,int slot)
                =>Face(P(a,bottom),P(b,bottom),P(b,top),P(a,top),normal,slot);

            public void Cover(Vector2 a,Vector2 b,float bottom,float top,float depth,Vector3 normal,int slot)
            {
                var ex=new Vector2(normal.x,normal.z)*depth;
                var frontA=a+ex;
                var frontB=b+ex;
                Face(P(frontA,bottom),P(frontB,bottom),P(frontB,top),P(frontA,top),normal,slot,true);
                var tangent=(P(b,0)-P(a,0)).normalized;
                Vertical(a,frontA,bottom,top,-tangent,slot);
                Vertical(frontB,b,bottom,top,tangent,slot);
                Horizontal(a,b,frontB,frontA,top,Vector3.up,slot);
                Horizontal(frontA,frontB,b,a,bottom,Vector3.down,slot);
            }

            public Mesh Build(string label)
            {
                var mesh=new Mesh{name=label,indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                mesh.SetVertices(vertices);
                mesh.SetUVs(0,uv);
                mesh.subMeshCount=triangles.Length;
                for(int i=0;i<triangles.Length;i++)mesh.SetTriangles(triangles[i],i);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
