using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AreYouSure
{
    public static partial class AYSStage08Install
    {
        public static string FocusAndExterior()
        {
            ValidateScene();
            if(Game.TryGetComponent<AYSInteractionFocus>(out _))return "Kadry są już podłączone.";
            var focus=Game.gameObject.AddComponent<AYSInteractionFocus>();
            focus.game=Game;
            focus.paperSource=Surface("S04V_Newspaper_Structure").GetComponent<MeshFilter>();
            PreparePaper(focus);
            Game.player.eye.GetUniversalAdditionalCameraData().renderPostProcessing=true;
            var v=Tool(Source.Newspaper);
            v.cameraPoint.position+=new Vector3(.10f,.10f,.17f);
            v.lookAt.position+=new Vector3(-.25f,.06f,-.21f);
            v.fieldOfView=55;
            PlaceConversation();
            Save();
            return "Podłączono ostrość sześciu kadrów, gazetę 3D i ławkę z rozmówcami.";
        }

        static void PreparePaper(AYSInteractionFocus focus)
        {
            string path=Art+"/Paint/Paper.png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            if(importer.isReadable){importer.isReadable=false;importer.SaveAndReimport();}
            var paint=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var shader=Shader.Find("Universal Render Pipeline/Unlit");
            var model=(ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(focus.paperSource.sharedMesh));
            if(model.isReadable){model.isReadable=false;model.SaveAndReimport();}
            var original=focus.paperSource.gameObject;
            GameObjectUtility.SetStaticEditorFlags(original,GameObjectUtility.GetStaticEditorFlags(original)&~StaticEditorFlags.BatchingStatic);
            focus.paperMesh=focus.paperSource.sharedMesh;
            focus.paperMaterials=Enumerable.Range(0,focus.paperMesh.subMeshCount).Select(i=>
            {
                string asset=Art+$"/Materials/HeldPaper{i}.mat";
                var material=AssetDatabase.LoadAssetAtPath<Material>(asset);
                if(!material){material=new Material(shader);AssetDatabase.CreateAsset(material,asset);}
                else material.shader=shader;
                material.SetTexture("_BaseMap",paint);
                material.SetFloat("_Cull",0);
                material.SetColor("_BaseColor",i==0?new Color(.83f,.77f,.64f):new Color(.94f,.91f,.82f));
                EditorUtility.SetDirty(material);
                return material;
            }).ToArray();
        }

        public static string ReadingPaper()
        {
            ValidateScene();
            var focus=Game.GetComponent<AYSInteractionFocus>();
            PreparePaper(focus);
            Save();
            return "Materiał trójwymiarowej gazety przypisany do czytnika.";
        }

        static void PlaceConversation()
        {
            var root=new GameObject("Stage 08 • przed oknem").transform;
            var bench=ImportDetail("Window.fbx","GardenBench",root,new Vector3(-4.095f,-.055f,4.14f),
                Quaternion.AngleAxis(180,Vector3.up));
            bench.sharedMaterials=bench.sharedMaterials.Select(m=>PaintMaterial(null,Family(m.name,bench.name)??"Pewter")).ToArray();
            var cast=UnityEngine.Object.FindFirstObjectByType<AYSStage05Atmosphere>();
            Sit(cast.marta,root,"Marta",new Vector3(-3.76f,.478f,4.19f),-65,new Vector3(-.29f,0,-.96f),.93f);
            Sit(cast.kamil,root,"Kamil",new Vector3(-4.41f,.510f,4.21f),65,new Vector3(.29f,0,-.96f),1.04f);
            var window=Tool(Source.Window);
            window.cameraPoint.position=new Vector3(-3.61f,1.53f,-1.30f);
            window.lookAt.position=(cast.marta.head.position+cast.kamil.head.position)*.5f-Vector3.up*.015f;
            window.fieldOfView=50;
            SetView("CAM_Window_Eye_Level",window.cameraPoint.position,window.lookAt.position,window.fieldOfView);
            SoftSpot(root,"Ławka • światło spod latarni",new Vector3(-5.41f,2.77f,3.98f),new Vector3(-4.09f,.69f,4.03f),
                new Color(1,.84f,.67f),1.34f,5.3f,96);
            SoftSpot(root,"Ławka • chłodniejsze odbicie",new Vector3(-3.0f,2.10f,2.67f),new Vector3(-4.2f,.72f,4.18f),
                new Color(.73f,.84f,1),.98f,4.1f,94);
        }

        static void Sit(AYSStage05Atmosphere.Person person,Transform exterior,string name,Vector3 hip,float yaw,Vector3 direction,float scale)
        {
            var old=Surface("S05G_NPC_"+name+"_Solid");
            old.enabled=false;
            var pants=old.sharedMaterials.First(m=>m.name.IndexOf("Pants",StringComparison.OrdinalIgnoreCase)>=0);
            var shoes=old.sharedMaterials.First(m=>m.name.IndexOf("Footwear",StringComparison.OrdinalIgnoreCase)>=0);
            var t=person.root;
            t.rotation=Quaternion.AngleAxis(yaw,Vector3.up)*t.rotation;
            t.position+=hip-person.chest.position;
            var toward=direction.normalized;
            var across=Vector3.Cross(Vector3.up,toward);
            var body=new GameObject("Pozycja siedząca • "+name).transform;
            body.SetParent(exterior,false);
            for(int i=-1;i<=1;i+=2)
            {
                var start=hip+across*(i*.085f)*scale-Vector3.up*.047f;
                var knee=start+toward*(.344f+(.048f*i))*scale+across*(i*.034f);
                var ankle=knee+toward*(i>0?.02f:-.081f);
                ankle.y=.042f;
                Limb(body,"Udo",start-toward*.101f,knee,.163f*scale,.152f*scale,pants);
                Limb(body,"Spodnie",knee+Vector3.up*.044f,ankle,.128f*scale,.119f*scale,pants);
                var foot=Limb(body,"But",ankle-toward*.064f-Vector3.up*.038f,
                    ankle+toward*.159f-Vector3.up*.034f,.111f*scale,.120f*scale,shoes);
                foot.transform.position+=Vector3.up*.006f;
            }
            var bend=Vector3.Cross(Vector3.down,toward);
            foreach(var elbow in new[]{person.leftElbow,person.rightElbow})
                elbow.rotation=Quaternion.AngleAxis(name=="Marta"?58:66,bend)*elbow.rotation;
            EditorUtility.SetDirty(person.root);
        }

        static GameObject Limb(Transform parent,string name,Vector3 a,Vector3 b,float width,float depth,Material material)
        {
            var part=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            part.name=name;
            part.transform.SetParent(parent,false);
            part.transform.SetPositionAndRotation((a+b)*.5f,Quaternion.FromToRotation(Vector3.up,b-a));
            part.transform.localScale=new Vector3(width,Vector3.Distance(a,b)+.09f,depth);
            part.GetComponent<Renderer>().sharedMaterial=material;
            UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
            return part;
        }
    }
}
