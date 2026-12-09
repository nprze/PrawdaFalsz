using System.Collections;
using System.Linq;
using UnityEngine;

namespace AreYouSure
{
    sealed class AYSModelPolishReview
    {
        readonly AYSReview review;
        readonly AYSGame game;
        public AYSModelPolishReview(AYSReview review)
        {
            this.review=review;
            game=review.game;
        }

        static Renderer Surface(string name)=>GameObject.Find(name).GetComponent<Renderer>();
        static bool Hidden(string name)=>!GameObject.Find(name);

        internal IEnumerator Run()
        {
            game.ResetRound(742,180);
            game.StartRound();
            game.HideGui=true;
            AYSGraphics.Bypass=true;
            Physics.SyncTransforms();
            var chair=Surface("S04V_OfficeChair_Structure").bounds;
            var chairCollider=GameObject.Find("COL_OfficeChair_Stage07").GetComponent<Collider>().bounds;
            var station=game.stations.Single(s=>s.source==Source.Computer);
            review.Check("Krzesło zaparkowane obok biurka, collider podąża za modelem",
                chair.center.z < -7.9f && Vector3.Distance(chair.center,chairCollider.center)<.002f &&
                !chairCollider.Contains(station.playerPoint.position+Vector3.up*.39f));
            var pad=Surface("S04V_Mousepad_Structure").bounds;
            var mouse=Surface("S04V_Mouse_Structure").bounds;
            review.Check("Mysz oparta na podkładce po obróceniu o 180°",Mathf.Abs(pad.max.y-mouse.min.y)<.003f&&
                Mathf.Abs(pad.center.x-mouse.center.x)<.001f&&Mathf.Abs(pad.center.z-mouse.center.z)<.001f);
            review.Check("Przewody biurka ukryte",Hidden("PC_Cables")&&!Surface("SM_Bedroom_Desk_Detail_AnglepoiseLamp_Cord").enabled&&
                !Surface("SM_Bedroom_Desk_Detail_USB_Lead").enabled);
            review.Check("Niebieska kurtka usunięta z holu",Hidden("S04G_Jacket_Blue")&&Surface("S04V_Jacket_Structure").enabled);
            var curtain=Surface("S04V_Curtains_Structure");
            review.Check("Przy głównym oknie jedna warstwa zasłon",curtain.sharedMaterials.All(m=>!m.name.Contains("CreamCloth"))&&
                !Surface("SM_Hallway_Window_Linen_Left").enabled&&!Surface("SM_Hallway_Window_Linen_Right").enabled);
            var light=GameObject.Find("Gabinet • lampka").GetComponent<Light>();
            Vector3 hit=light.transform.position+light.transform.forward*((.749f-light.transform.position.y)/light.transform.forward.y);
            var desk=Surface("S04V_Desk_Structure").bounds;
            review.Check("Oś światła przechodzi przez blat od otworu klosza",light.spotAngle<=63&&hit.x>desk.min.x&&hit.x<desk.max.x&&hit.z>desk.min.z&&hit.z<desk.max.z);
            var baseboard=Surface("SM_Skirting_BathEastPartition_3_03").bounds;
            var plaster=Surface("SM_Wall_BathEastPartition").bounds;
            review.Check($"Ciągły tynk i listwa przy łazience ({plaster.min.z:F3} m, {baseboard.min.z:F3} m)",
                baseboard.min.z < -2.635f && baseboard.max.z > -2.03f && plaster.min.z < -2.615f);
            var wallCabinet=GameObject.Find("Korpus z półką • 2").GetComponentsInChildren<Renderer>();
            var hood=Surface("SM_Kitchen_SouthCabinets_RangeHood_Hood").bounds;
            review.Check("Korpus górnej szafki ma odstęp od okapu",wallCabinet.Max(r=>r.bounds.max.x)<hood.min.x-.020f);
            checkRug("SM_Bedroom_GeometricRug","Rug_Bedroom_Mosaic");
            checkRug("SM_LivingRoom_MedallionRug","Rug_Living_Mosaic");

            yield return Shot("01_Biurko",new(-2.74f,1.52f,-7.21f),new(-.97f,.78f,-7.32f),64);
            yield return Shot("02_Mysz_i_lampka",new(-1.32f,1.47f,-7.52f),new(-.62f,.98f,-7.36f),66);
            yield return Shot("03_Listwa_przy_lazience",new(-3.85f,1.33f,-1.42f),new(-2.91f,.64f,-2.51f),65);
            yield return Shot("04_Glowne_okno",new(-4.22f,1.63f,-1.67f),new(-4.42f,1.53f,-.28f),70);
            yield return Shot("05_Polka_i_wieszak",new(-5.23f,1.58f,-2.69f),new(-6.4f,1.50f,-2.00f),58);
            yield return Shot("06_Oparcie_krzesla",new(-7.71f,1.26f,-.88f),new(-8.08f,.60f,-1.34f),65);
            Vector3 kitchenEye=new(-8.81f,1.60f,-2.26f),kitchenFocus=new(-8.84f,1.87f,-.56f);
            yield return Shot("07_Kuchnia_fronty_zamkniete",kitchenEye,kitchenFocus,66);
            var doors=UnityEngine.Object.FindObjectsByType<AYSDoor>(FindObjectsSortMode.None).Where(door=>door.IsCabinet).ToArray();
            review.Check("Cztery fronty mają dwa położenia",doors.Length==4&&doors.All(d=>d.Openness==0));
            var left=doors.Single(d=>d.name=="Front unoszony 2.2");
            // Check the same collider hit used when pressing E while looking at the front.
            var center=left.GetComponent<Collider>().bounds.center;
            var from=center+Vector3.back*.86f+Vector3.down*.14f;
            bool found=Physics.Raycast(from,center-from,out var ray,1.05f,~0,QueryTriggerInteraction.Ignore)&&ray.collider.GetComponent<AYSDoor>()==left;
            review.Check("Front można wskazać z wnętrza kuchni",found);
            var rest=doors.ToDictionary(d=>d,d=>d.GetComponent<Collider>().bounds.center);
            foreach(var d in doors)d.Toggle();
            yield return new WaitForSecondsRealtime(1.05f);
            foreach(var d in doors)
                review.Check(d.name+" wznosi się i wysuwa nad blat",d.Openness>.97f&&
                    d.GetComponent<Collider>().bounds.center.y>rest[d].y+.16f&&d.GetComponent<Collider>().bounds.center.z<rest[d].z-.17f);
            yield return Shot("08_Kuchnia_fronty_otwarte",kitchenEye,kitchenFocus,66);
            foreach(var d in doors)d.Toggle();
            yield return new WaitForSecondsRealtime(1.05f);
            review.Check("Po zamknięciu fronty wracają do korpusów",doors.All(d=>d.Openness<.025f&&
                Vector3.Distance(d.GetComponent<Collider>().bounds.center,rest[d])<.005f));
            yield return Shot("09_Koc_na_kanapie",new(-9.13f,1.24f,-6.24f),new(-10.16f,.53f,-6.17f),58);
            yield return Shot("10_Dywan_gabinet",new(-2.29f,2.37f,-5.13f),new(-2.16f,.03f,-6.06f),63);
            yield return Shot("11_Dywan_salon",new(-8.04f,2.39f,-5.16f),new(-8.06f,.06f,-6.63f),73);
            game.HideGui=false;
            AYSGraphics.Bypass=false;

            void checkRug(string geometry,string motif)
            {
                var r=Surface(geometry);
                var tex=r.sharedMaterial.GetTexture("_BaseMap");
                review.Check("Tkana mozaika "+motif,tex&&tex.name==motif&&r.bounds.min.y>=0&&r.bounds.max.y<.024f);
            }
        }

        IEnumerator Shot(string name,Vector3 start,Vector3 target,float fov)
        {
            var eye=game.player.eye;
            eye.orthographic=false;
            eye.transform.SetPositionAndRotation(start,Quaternion.LookRotation(target-start,Vector3.up));
            eye.fieldOfView=fov;
            yield return new WaitForSecondsRealtime(.18f);
            yield return review.Capture(name);
        }
    }
}
