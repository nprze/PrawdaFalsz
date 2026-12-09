using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace AreYouSure
{
    internal static class AYSLayoutReview
    {
        internal static IEnumerator Run(AYSReview review)
        {
            var game=review.game;
            game.style.Apply(0);
            AYSGraphics.Bypass=true;
            game.HideGui=true;
            foreach(var shot in new[]{
                ("CAM_Bathroom_Eye","02_Lazienka"),
                ("CAM_Corrected_Bath_Sink","03_Umywalka_i_okno"),
                ("CAM_Corrected_Shower","04_Prysznic_nad_wanna"),
                ("CAM_Corrected_Hall","05_Hol_i_lustro"),
                ("CAM_Corrected_Hooks","06_Wieszak"),
                ("CAM_Corrected_TV_Side","07_Telewizor_od_boku"),
                ("CAM_Corrected_Bookshelf","08_Plecy_regalu")})
            {
                bool exists=review.SetShot(shot.Item1);
                review.Check("Kadr "+shot.Item2,exists);
                if(exists)yield return review.Capture(shot.Item2);
            }
            var camera=game.player.eye;
            review.roof.SetActive(false);
            foreach(var ceiling in review.ceilings)if(ceiling)ceiling.SetActive(false);
            camera.transform.SetPositionAndRotation(new Vector3(-5.5f,20.0f,-4.50f),Quaternion.Euler(90,0,0));
            camera.orthographic=true;
            camera.orthographicSize=5.28f;
            yield return review.Capture("01_Rzut_po_korekcie");
            camera.orthographic=false;
            review.roof.SetActive(true);
            foreach(var ceiling in review.ceilings)if(ceiling)ceiling.SetActive(true);

            var wall=GameObject.Find("Ściana z załamaniem");
            bool closed=wall!=null;
            foreach(float z in new[]{-2.8f,-3.1f,-3.45f,-3.72f})
                closed&=Physics.Raycast(new Vector3(-3.67f,1.31f,z),Vector3.right,out var obstruction,2.1f)
                    && obstruction.collider.gameObject==wall;
            review.Check("Ściana odgradza dawne ślepe przejście od holu",closed && !GameObject.Find("SM_Hallway_GalleryRunner_01"));
            bool continuous=true;
            foreach(float z in new[]{-2.38f,-2.485f,-2.53f,-2.57f,-2.616f,-2.68f,-2.85f})
            {
                var p=new Vector3(-1.330f,.12f,z);
                continuous&=Physics.Raycast(p,Vector3.down,out var floor,.23f) && Mathf.Abs(floor.point.y)<.008f;
            }
            review.Check("Podłoga pod stopami na całej szerokości dawnej ścianki",continuous);
            var mirror=BoundsOf("SM_Hallway_Mirror_Back");
            var bathFrame=BoundsOf("SM_Door_Bathroom_Casing_B_02");
            var cabinet=BoundsOf("SM_Bathroom_Vanity_01_MirroredCabinet_Carcass");
            var window=BoundsOf("SM_Window_Bathroom_Sill");
            review.Check("Lustro w holu ma odstęp od futryny",bathFrame.min.z-mirror.max.z>.45f);
            review.Check("Szafka z lustrem i lampą poza wnęką okna",cabinet.max.z<window.min.z-.60f);
            review.Check("Wieszak bez kurtki",!GameObject.Find("S04G_Jacket"));
            var tub=BoundsOf("S04V_Bathtub_Structure");
            var shower=BoundsOf("Stage 08 • BathShower");
            review.Check("Zestaw prysznicowy jest nad niecką wanny",shower.min.x>tub.min.x&&shower.max.x<tub.max.x&&shower.max.z>tub.min.z+.13f);
            review.Check("Jedna armatura nad wanną",!GameObject.Find("SM_Bathroom_Bathtub_01_ShowerHose")&&!GameObject.Find("SM_Bathroom_Bathtub_01_MixerBar"));
            var tv=BoundsOf("S04V_CRT_TV_Structure");
            var screen=BoundsOf("TV_Screen");
            var stand=BoundsOf("S04V_TV_Cabinet_Structure");
            review.Check("Ekran cofnięty względem obudowy, szafka pod podstawą",tv.max.x-screen.max.x>.017f&&Mathf.Abs(tv.min.y-stand.max.y)<.009f);
            review.Check("Poprzednia dodatkowa tafla CRT jest wyłączona",!GameObject.Find("S04V_CRT_TV_Glazing").GetComponent<Renderer>().enabled);

            game.HideGui=false;
            game.ResetRound(742,180);
            game.StartRound();
            var station=game.stations.Single(s=>s.source==Source.TV);
            var start=station.playerPoint.position+Vector3.up*.016f;
            game.player.PlaceForReview(start,station.lookAt.position-start-Vector3.up*game.player.eyeHeight);
            bool open=game.TryStation(station);
            yield return new WaitForSecondsRealtime(.82f);
            review.Check("Interakcja CRT działa po wymianie obudowy",open&&game.Current!=null&&!game.player.Busy);
            if(open)
            {
                yield return review.Capture("09_Telewizor_w_interakcji");
                game.SelectChannel(2);
                review.Check("Obudowa zachowała kanały i wyświetlanie wiadomości",game.Channel==2&&game.Current!=null);
                game.ExitStation();
                yield return new WaitForSecondsRealtime(.70f);
            }
            AYSGraphics.Bypass=false;
        }

        static Bounds BoundsOf(string name)=>GameObject.Find(name).GetComponent<Renderer>().bounds;
    }
}
