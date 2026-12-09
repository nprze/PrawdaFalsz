using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AreYouSure
{
    public static partial class AYSStage08Install
    {
        static Renderer ImportDetail(string file,string key,Transform parent,Vector3 position,Quaternion rotation)
        {
            string path=Art+"/"+file;
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var src=model.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="S04V_"+key+"_Structure");
            var go=new GameObject("Stage 08 • "+key);
            go.transform.SetParent(parent,false);
            go.transform.SetPositionAndRotation(position,rotation*src.transform.rotation);
            go.AddComponent<MeshFilter>().sharedMesh=src.GetComponent<MeshFilter>().sharedMesh;
            var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials=src.sharedMaterials;
            GameObjectUtility.SetStaticEditorFlags(go,StaticEditorFlags.ContributeGI);
            return renderer;
        }

        static Light SoftSpot(Transform root,string label,Vector3 position,Vector3 aim,Color color,float power,float span,float angle)
        {
            var light=new GameObject(label).AddComponent<Light>();
            light.transform.SetParent(root,false);
            light.transform.SetPositionAndRotation(position,Quaternion.LookRotation(aim-position));
            light.type=LightType.Spot;
            light.color=color;
            light.intensity=power;
            light.range=span;
            light.spotAngle=angle;
            light.innerSpotAngle=angle*.38f;
            light.shadows=LightShadows.None;
            light.lightmapBakeType=LightmapBakeType.Baked;
            return light;
        }

        public static string House()
        {
            ValidateScene();
            if(GameObject.Find("Stage 08 • dom"))return "Dom jest już podłączony.";
            var root=new GameObject("Stage 08 • dom").transform;
            Replace("House.fbx",new[]{"Bed","OfficeChair","Radio","Newspaper","CRT_Monitor","Wardrobe","BedsideTable"});
            var chair=Surface("S04V_OfficeChair_Structure").bounds;
            var chairCollider=Find("COL_OfficeChair_Stage07").GetComponent<BoxCollider>();
            chairCollider.transform.position=chair.center;
            chairCollider.center=Vector3.zero;
            ReviewPilot(root);
            UpdateRadio();

            var paper=Surface("S04V_Newspaper_Structure");
            var mats=paper.sharedMaterials;
            for(int i=0;i<mats.Length;i++)mats[i]=PaintMaterial(null,"Paper");
            paper.sharedMaterials=mats;
            var hall=Tool(Source.Phone);
            hall.fieldOfView=48;
            var office=Tool(Source.Computer);
            office.fieldOfView=51;
            office.lookAt.position+=new Vector3(0,.026f,.037f);
            SetView("CAM_Bedroom_Desk",new Vector3(-2.87f,1.56f,-5.24f),new Vector3(-2.21f,1.05f,-7.97f),65);
            SoftSpot(root,"Sypialnia • odbicie lampy",new Vector3(-.86f,1.94f,-7.24f),new Vector3(-3.13f,.64f,-7.82f),
                new Color(1,.83f,.62f),2.1f,4.2f,114);
            SoftSpot(root,"Kuchnia • odbicie lampy",new Vector3(-8.04f,2.38f,-1.89f),new Vector3(-8.60f,.76f,-2.17f),
                new Color(1,.88f,.72f),1.2f,4.1f,108);
            var count=Paint(false);
            Save();
            return $"Dom: {count} dodatkowych powierzchni. Podłączono 7 modeli.";
        }

        static void ReviewPilot(Transform root)
        {
            var curtain=ImportDetail("Window.fbx","LinenPanels",root,new Vector3(-8.86f,2.28f,-8.68f),Quaternion.identity);
            curtain.sharedMaterials=curtain.sharedMaterials.Select(_=>PaintMaterial(null,"Linen")).ToArray();
            Surface("S05G_Linen_Living_Solid").enabled=false;
            Surface("S05G_Linen_Living_Sheer").enabled=false;
            var renderers=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);
            var clock=new Vector3(-4.69f,1.81f,-7.82f);
            var turn=Quaternion.AngleAxis(180,Vector3.up);
            foreach(var r in renderers)
            {
                string n=r.name;
                if(n.StartsWith("SM_LivingRoom_Decor_Photo_",StringComparison.Ordinal)||
                   n.StartsWith("SM_LivingRoom_Decor_Landscape_",StringComparison.Ordinal))
                    r.enabled=false;
                if(n.StartsWith("SM_LivingRoom_Decor_WallClock_",StringComparison.Ordinal))
                {
                    var t=r.transform;
                    t.SetPositionAndRotation(new Vector3(-10.68f,1.96f,-6.27f)+turn*(t.position-clock),turn*t.rotation);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                }
                if(n.StartsWith("SM_LivingRoom_CoffeeTable_Items_DiscBox_",StringComparison.Ordinal))
                {
                    r.transform.position+=new Vector3(-1.22f,.30f,1.66f);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(r.transform);
                }
                var b=r.bounds.center;
                if((n.StartsWith("SM_Wall_",StringComparison.Ordinal)||n.Contains("Ceiling_LivingRoom")) && b.y<2.77f && b.x< -4.58f && b.z< -4.7f)
                {
                    var mats=r.sharedMaterials;
                    for(int i=0;i<mats.Length;i++)
                    {
                        if(!mats[i])continue;
                        var m=mats[i].name.ToLowerInvariant();
                        if(m.Contains("wallpaper")||m.Contains("ceiling"))mats[i]=PaintMaterial(null,"PalePlaster");
                    }
                    r.sharedMaterials=mats;
                }
            }
            SoftSpot(root,"Salon • odbicie na tynku",new Vector3(-8.61f,2.29f,-7.11f),new Vector3(-10.59f,1.53f,-6.63f),
                new Color(1,.87f,.67f),1.5f,4.42f,105);
            SoftSpot(root,"Salon • chłodne okno",new Vector3(-8.86f,1.95f,-8.50f),new Vector3(-7.75f,.39f,-7.55f),
                new Color(.73f,.84f,1),1.25f,4.5f,106);
        }

        static void UpdateRadio()
        {
            var radio=Tool(Source.Radio);
            var origin=Tf("S04G_Radio");
            Vector3 Local(float x,float y,float z)=>origin.TransformPoint(new Vector3(-x,y,z));
            radio.tuningKnob.position=Local(.105f,-.088f,.052f);
            radio.volumeKnob.position=Local(.160f,-.088f,.035f);
            radio.frequencyPointer.position=Local(-.007f,-.0915f,.130f);
            radio.pointerTravelAxis=radio.frequencyPointer.parent.InverseTransformDirection(origin.TransformDirection(Vector3.left));
            radio.pointerTravelSpan=.268f;
            Surface("S04V_Radio_Glazing").enabled=false;
            radio.lookAt.position=Local(.009f,-.054f,.151f);
            radio.cameraPoint.position=Local(.126f,-.783f,.265f);
            radio.fieldOfView=47;
            SetView("CAM_Radio_Detail",radio.cameraPoint.position,radio.lookAt.position,radio.fieldOfView);
        }

        public static string FineFraming()
        {
            ValidateScene();
            UpdateRadio();
            var cast=UnityEngine.Object.FindFirstObjectByType<AYSStage05Atmosphere>();
            foreach(var pair in new[]{(cast.marta.root,"Marta",.044f),(cast.kamil.root,"Kamil",-.044f)})
            {
                var (person,name,offset)=pair;
                person.position+=Vector3.right*offset;
                var legs=Tf("Pozycja siedząca • "+name);
                legs.position+=Vector3.right*offset;
                foreach(Transform shoe in legs)
                    if(shoe.name=="But")shoe.position-=Vector3.up*.016f;
            }
            Save();
            return "Kadr radia obejmuje oba pokrętła, ruch wskazówki odpowiada skali.";
        }

        public static string CorrectFraming()
        {
            ValidateScene();
            var curtain=Tf("Stage 08 • LinenPanels");
            var bench=Tf("Stage 08 • GardenBench");
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(Art+"/Window.fbx");
            var localAxes=source.GetComponentsInChildren<MeshRenderer>().First(r=>r.name.Contains("LinenPanels")).transform.rotation;
            curtain.rotation=localAxes;
            bench.rotation=Quaternion.AngleAxis(180,Vector3.up)*localAxes;
            if(!GameObject.Find("Salon • drewniany karnisz"))
            {
                var rod=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                rod.name="Salon • drewniany karnisz";
                rod.transform.SetParent(curtain.parent,false);
                rod.transform.SetPositionAndRotation(new Vector3(-8.86f,2.305f,-8.655f),Quaternion.Euler(0,0,90));
                rod.transform.localScale=new Vector3(.032f,1.075f,.032f);
                rod.GetComponent<Renderer>().sharedMaterial=PaintMaterial(null,"Walnut");
                UnityEngine.Object.DestroyImmediate(rod.GetComponent<Collider>());
            }
            UpdateRadio();
            var cast=UnityEngine.Object.FindFirstObjectByType<AYSStage05Atmosphere>();
            cast.marta.head.rotation=Quaternion.AngleAxis(17,Vector3.up)*cast.marta.head.rotation;
            cast.kamil.head.rotation=Quaternion.AngleAxis(-23,Vector3.up)*cast.kamil.head.rotation;
            var s=Tool(Source.Computer);
            Vector3 facing=(s.lookAt.position-s.cameraPoint.position).normalized;
            s.lookAt.position+=Vector3.Cross(Vector3.up,facing)*.30f+Vector3.up*.016f;
            s.fieldOfView=54;
            Save();
            return "Skorygowano osie siatek FBX i kadry urządzeń.";
        }
    }
}
