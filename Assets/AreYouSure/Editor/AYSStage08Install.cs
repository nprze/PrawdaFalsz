using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace AreYouSure
{
    public static partial class AYSStage08Install
    {
        const string Art="Assets/AreYouSure/Art/Stage08";
        static readonly string[] livingModels={"Sofa","FloorLamp","CRT_TV","TV_Cabinet","WallUnit","CoffeeTable"};
        static GameObject Find(string name)=>GameObject.Find(name)??throw new InvalidOperationException(name);
        static Transform Tf(string name)=>Find(name).transform;
        static AYSGame Game=>UnityEngine.Object.FindFirstObjectByType<AYSGame>();
        static AYSStation Tool(Source source)=>Game.stations.Single(s=>s.source==source);
        static Renderer Surface(string name)=>Find(name).GetComponent<Renderer>();
        static string Base=>"Assets/AreYouSure";

        static void ValidateScene()
        {
            if(EditorApplication.isPlaying||SceneManager.GetActiveScene().name!="AreYouSure_VerticalSlice"||
               !Application.dataPath.Contains("gamechanger_koncept_zaakcpetowany"))throw new InvalidOperationException("Otwórz scenę gry w URP i w Edit Mode.");
        }

        static void Save()
        {
            var scene=SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException(scene.path);
            AssetDatabase.SaveAssets();
        }

        public static string Salon()
        {
            ValidateScene();
            if(GameObject.Find("Stage 08 • salon"))return "Salon jest już podłączony.";
            var root=new GameObject("Stage 08 • salon").transform;
            Replace("Salon.fbx",livingModels);
            ArrangeLiving(root);
            var count=Paint(true);
            SetSketchbook();
            Save();
            return $"Salon: {count} rendererów z malarskimi materiałami.";
        }

        static void Replace(string file,IEnumerable<string> names)
        {
            string path=Art+"/"+file;
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            importer.generateSecondaryUV=true;
            importer.importNormals=ModelImporterNormals.Import;
            importer.importTangents=ModelImporterTangents.CalculateMikk;
            importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation=ModelImporterMaterialLocation.InPrefab;
            importer.importAnimation=false;
            importer.SaveAndReimport();
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var meshes=model.GetComponentsInChildren<MeshRenderer>().ToDictionary(r=>r.name);
            var mats=AssetDatabase.FindAssets("t:Material",new[]{Base+"/Art/Stage04/Materials",Base+"/Art/Stage05"})
                .Select(guid=>AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(m=>m).GroupBy(m=>m.name).ToDictionary(g=>g.Key,g=>g.First());
            foreach(var name in names)
            {
                string key=$"S04V_{name}_Structure";
                var existing=(MeshRenderer)Surface(key);
                var replacement=meshes[key];
                var target=existing.GetComponent<MeshFilter>();
                target.sharedMesh=replacement.GetComponent<MeshFilter>().sharedMesh;
                existing.sharedMaterials=replacement.sharedMaterials.Select(m=>mats.TryGetValue(m.name,out var known)?known:m).ToArray();
                var flags=GameObjectUtility.GetStaticEditorFlags(existing.gameObject);
                GameObjectUtility.SetStaticEditorFlags(existing.gameObject,flags|StaticEditorFlags.ContributeGI);
                existing.receiveGI=ReceiveGI.Lightmaps;
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
                PrefabUtility.RecordPrefabInstancePropertyModifications(existing);
            }
        }

        static void Move(string name,Vector3 position,float yaw=0)
        {
            var t=Tf(name);
            t.SetPositionAndRotation(position,Quaternion.AngleAxis(yaw,Vector3.up)*t.rotation);
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        }

        static void Fit(string name, Bounds b,Vector3 dimensions)
        {
            var box=Find(name).GetComponent<BoxCollider>();
            box.transform.position=b.center;
            box.center=Vector3.zero;
            box.size=dimensions;
        }

        static void ArrangeLiving(Transform root)
        {
            Move("S04G_Sofa",new Vector3(-8.88f,0,-8.22f),-90);
            var seat=Surface("S04V_Sofa_Structure").bounds;
            Fit("COL_SM_LivingRoom_Sofa_01",seat,seat.size-Vector3.one*.045f);
            Move("S04G_FloorLamp",new Vector3(-10.27f,0,-7.59f));
            var lamp=Find("Salon • lampa stojąca").GetComponent<Light>();
            lamp.transform.position=new Vector3(-10.25f,1.14f,-7.57f);
            lamp.transform.rotation=Quaternion.LookRotation(new Vector3(.38f,-.89f,.24f));
            lamp.color=new Color(1,.82f,.62f);lamp.intensity=2.22f;lamp.range=4.55f;lamp.spotAngle=116;lamp.innerSpotAngle=49;
            var fill=Find("Salon • światło wnętrza").GetComponent<Light>();
            fill.transform.position=new Vector3(-8.55f,2.38f,-6.27f);
            fill.transform.rotation=Quaternion.LookRotation(new Vector3(-.25f,-.71f,-.38f));
            fill.intensity=1.70f;fill.range=5.20f;fill.spotAngle=116;
            var tv=Tool(Source.TV);
            var original=Tf("S04G_CRT_TV").position;
            var dest=new Vector3(-10.32f,.554f,-6.31f);
            var turn=Quaternion.AngleAxis(180,Vector3.up);
            Vector3 Relocate(Vector3 point)=>dest+turn*(point-original);
            Move("S04G_CRT_TV",dest,180);
            Move("INT_TV_01",Relocate(Tf("INT_TV_01").position),180);
            Move("S04G_TV_Cabinet",new Vector3(-10.29f,0,-6.32f),180);
            var cabinet=Surface("S04V_TV_Cabinet_Structure").bounds;
            Fit("COL_SM_LivingRoom_MediaConsole_01",cabinet,cabinet.size);
            var screen=Tf("TV_Screen").position;
            Move(tv.gameObject.name,Relocate(tv.transform.position),180);
            foreach(var mark in new[]{tv.markerPoint,tv.cameraPoint,tv.playerPoint,tv.lookAt})
                if(mark&&!mark.IsChildOf(tv.transform))mark.position=Relocate(mark.position);
            tv.lookAt.position=screen+Vector3.down*.022f;
            tv.playerPoint.position=new Vector3(-8.83f,0,screen.z+.035f);
            tv.cameraPoint.position=screen+new Vector3(.77f,.114f,.021f);
            tv.markerPoint.position=screen+new Vector3(0,.52f,0);
            tv.fieldOfView=47;
            Move("Salon • ekran",screen+Vector3.right*.14f,180);
            Move("Salon • odbicie lampy przy telewizorze",new Vector3(-8.66f,1.71f,-6.47f),180);
            Move("S04G_Armchair",new Vector3(-6.19f,0,-7.62f),22);
            var armchair=Surface("S04V_Armchair_Structure").bounds;
            Fit("COL_SM_LivingRoom_Armchair_01",armchair,armchair.size);
            // The passage in the concept is open. Park the noninteractive coffee table by the short wall.
            Vector3 shift=new Vector3(-1.22f,0,1.66f);
            Move("S04G_CoffeeTable",Tf("S04G_CoffeeTable").position+shift);
            var tableCollider=GameObject.Find("COL_SM_LivingRoom_CoffeeTable_01");
            if(tableCollider)tableCollider.transform.position+=shift;
            foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
            {
                Vector3 c=r.bounds.center;
                if(!r.enabled||c.y<.446f||c.y>.64f || Mathf.Abs(c.x+8.02f)>.55f || Mathf.Abs(c.z+6.59f)>.32f)continue;
                if(r.name.StartsWith("SM_LivingRoom_CoffeeTable_01",StringComparison.Ordinal)&&r.name.Contains("Leg"))continue;
                if(r.transform.IsChildOf(Tf("S04G_CoffeeTable")))continue;
                r.transform.position+=shift;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r.transform);
            }
            var remote=Tf("S04G_TV_Remote");
            if(remote.position.z < -5.40f)remote.position+=shift;
            Frame(root,new Vector3(-10.72f,1.67f,-7.14f),.28f,.350f,"Botanical",-3.1f);
            Frame(root,new Vector3(-10.72f,1.51f,-6.75f),.24f,.27f,"Landscape",1.7f);
            SetView("CAM_LivingRoom_Sofa",new Vector3(-5.82f,1.58f,-5.24f),new Vector3(-8.99f,1.20f,-7.43f),53);
            SetView("CAM_TV_Detail",tv.cameraPoint.position,tv.lookAt.position,47);
        }

        static void SetView(string name,Vector3 position,Vector3 target,float fov)
        {
            var review=UnityEngine.Object.FindFirstObjectByType<AYSReview>();
            var view=review.views.Single(v=>v.name==name);
            view.position=position;view.forward=target-position;view.up=Vector3.up;view.fov=fov;
            EditorUtility.SetDirty(review);
        }

        static GameObject Box(Transform root,string name,Vector3 p,Vector3 dimensions,Material mat)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name=name;go.transform.SetParent(root,false);go.transform.position=p;go.transform.localScale=dimensions;
            if(mat)go.GetComponent<Renderer>().sharedMaterial=mat;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static void Frame(Transform parent,Vector3 position,float w,float h,string print,float angle)
        {
            var group=new GameObject("Rama • "+print).transform;
            group.SetParent(parent,false);group.position=position;
            var wood=PaintMaterial(null,"Walnut");
            Box(group,"Drewniana oprawa",position,new Vector3(.021f,h,w),wood);
            var picture=GameObject.CreatePrimitive(PrimitiveType.Quad);
            picture.name=print;picture.transform.SetParent(group,false);
            picture.transform.SetPositionAndRotation(position+Vector3.right*.012f,Quaternion.LookRotation(Vector3.left));
            picture.transform.localScale=new Vector3(w-.027f,h-.027f,1);
            picture.GetComponent<Renderer>().sharedMaterial=PaintMaterial(null,print);
            UnityEngine.Object.DestroyImmediate(picture.GetComponent<Collider>());
            group.rotation=Quaternion.AngleAxis(angle,Vector3.right);
        }

        static void SetSketchbook()
        {
            var style=Game.style;
            var profile=AssetDatabase.LoadAssetAtPath<AYSStyleProfile>(Art+"/Sketchbook.asset");
            if(!profile){profile=ScriptableObject.CreateInstance<AYSStyleProfile>();AssetDatabase.CreateAsset(profile,Art+"/Sketchbook.asset");}
            profile.strength=.82f;profile.softness=.23f;profile.contrast=.47f;profile.ambient=1.31f;
            profile.shadowStrength=.27f;profile.grain=.71f;profile.edge=.15f;profile.edgeWidth=5;
            profile.ink=.32f;profile.paletteReduction=.13f;
            profile.shadowTint=new Color(.83f,.89f,1f);profile.midTint=new Color(1,.97f,.92f);profile.highlightTint=new Color(1,.96f,.86f);
            style.profiles[0]=profile;style.Apply(0);EditorUtility.SetDirty(style);EditorUtility.SetDirty(profile);
        }

        static int Paint(bool livingOnly)
        {
            int count=0;
            foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
            {
                if(!r.enabled)continue;
                var b=r.bounds.center;
                if(livingOnly && (b.x>-4.58f||b.x< -10.86f||b.z> -3.94f||b.z< -8.88f))continue;
                if(b.x>0||b.x< -11||b.z>.14f||b.z< -9.05f||b.y>2.76f)continue;
                var original=r.sharedMaterials;
                bool changed=false;
                for(int i=0;i<original.Length;i++)
                {
                    var m=original[i];
                    if(!m||m.name.StartsWith("Sketchbook_",StringComparison.Ordinal))continue;
                    string family=Family(m.name,r.name);
                    if(family==null)continue;
                    original[i]=PaintMaterial(m,family);
                    changed=true;
                }
                if(!changed)continue;
                r.sharedMaterials=original;count++;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
            return count;
        }

        static string Family(string material,string mesh)
        {
            string s=material.ToLowerInvariant(),n=mesh.ToLowerInvariant();
            bool Has(params string[] words)=>words.Any(s.Contains);
            if(Has("glass","optical","clear","emissive","screen","led","lampwarm","lightbulb","radial","rug","paper_baked","print","shadow")||
               n.Contains("screen")||n.Contains("newspaper")||n.Contains("fringe")||n.Contains("door_number"))return null;
            if(Has("facade"))return null;
            if(Has("wallpaper","plaster","wall_section","wall_jamb","ceiling"))
                return Has("bath","beige","ceiling")?"PalePlaster":"Plaster";
            if(Has("bath_tile","ceramic_blue","tile_blue"))return "BlueTile";
            if(Has("tile"))return "CreamTile";
            if(Has("paleenamel","enamel_white","enamel_cream","porcelain"))return "Enamel";
            if(Has("patchwork"))return "Patchwork";
            if(Has("oldIvory".ToLowerInvariant(),"agedivory","plastic_keys","modifierkeys","warmkeys","plastic_cream"))return "IvoryPlastic";
            if(Has("graphite","rubber","blackenamel","plastic","laminate"))return "CharcoalPlastic";
            if(Has("linen","creamcloth","sheer"))return Has("sheer")?null:"Linen";
            if(Has("rustcloth","burgundy","terracotta","coat_marta"))return "WineCloth";
            if(Has("olive","fabric","canvas","welt","coat_kamil"))return "MossCloth";
            if(Has("walnuttop","wood_light","s04_oak","oak_"))return "Oak";
            if(Has("darkwood","veneered_dark","veneerdark","wood_dark"))return "Veneer";
            if(Has("wood","walnut","veneer","trims","window_trim","paint_cabinet"))return "Walnut";
            if(Has("steel","metal","copper","brass","radiator"))return Has("dark")?"Graphite":"Pewter";
            if(Has("paper","cardboard"))return "Paper";
            if(Has("plant_leaf"))return "PotGreen";
            return null;
        }

        static Material PaintMaterial(Material old,string family)
        {
            string name=$"Sketchbook_{family}_"+(old?old.name:"Detail");
            string path=$"{Art}/Materials/{name}.mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(mat)return mat;
            var shader=Shader.Find("AYS_Painterly_Surface");
            if(!shader)throw new InvalidOperationException("Brak shadera AYS_Painterly_Surface.");
            mat=new Material(shader){name=name};
            var paint=AssetDatabase.LoadAssetAtPath<Texture2D>($"{Art}/Paint/{family}.png");
            if(!paint)throw new InvalidOperationException(family);
            mat.SetTexture("_BaseMap",paint);
            mat.SetColor("_BaseColor",Color.white);
            float span=family.Contains("Plaster")?1.6f:1;
            mat.SetTextureScale("_BaseMap",new Vector2(span,span));
            mat.SetFloat("_Smoothness",family is "Pewter" or "Enamel"?.25f:.13f);
            mat.SetFloat("_Metallic",family=="Pewter"?.25f:0);
            mat.SetFloat("_DetailAlbedoMapScale",.19f);
            mat.SetFloat("_DetailNormalMapScale",family is "Oak" or "Walnut" or "Veneer"?1:family.Contains("Cloth")?3:0);
            AssetDatabase.CreateAsset(mat,path);
            return mat;
        }
    }
}
