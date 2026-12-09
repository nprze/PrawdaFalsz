using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace AreYouSure
{
    sealed class AYSStage06EnvironmentReview
    {
        readonly AYSReview review;
        readonly AYSGame game;

        internal AYSStage06EnvironmentReview(AYSReview review)
        {
            this.review=review;
            game=review.game;
        }

        internal IEnumerator Capture()
        {
            game.ResetRound(742,180);
            game.StartRound();
            game.HideGui=true;
            AYSGraphics.Bypass=true;
            game.style.Apply(1);
            var camera=game.player.eye;
            var shots=new (string,Vector3,Vector3,float)[]
            {
                ("A_Biurko",new(-1.85f,1.51f,-6.62f),new(-.67f,.98f,-7.08f),63),
                ("B_Sufit_holu",new(-3.76f,1.72f,-3.15f),new(-4.64f,2.56f,-1.72f),72),
                ("C_Polka_i_oscieznica",new(-5.31f,1.57f,-2.95f),new(-6.48f,1.16f,-2.43f),53),
                ("D_Sufit_kuchni",new(-7.52f,1.62f,-2.65f),new(-8.54f,2.52f,-2.11f),58),
                ("E_Plyta_i_blat",new(-9.34f,1.48f,-1.31f),new(-9.34f,.93f,-.58f),62),
                ("F_Dywan_sypialni",new(-2.39f,1.53f,-4.82f),new(-2.12f,.47f,-6.06f),54),
                ("G_Lawka_w_holu",new(-4.11f,1.31f,-1.52f),new(-3.11f,.29f,-.62f),50),
                ("H_Lazienka_okno",new(-2.10f,1.60f,-1.44f),new(-1.25f,1.46f,-.31f),57),
                ("I_Salon_karnisz",new(-7.96f,1.54f,-7.46f),new(-8.83f,1.35f,-8.81f),58),
                ("J_Kuchnia_przejscie",new(-5.71f,1.65f,-3.69f),new(-7.00f,1.31f,-3.10f),65),
                ("K_Sufit_gabinetu",new(-2.59f,1.60f,-5.51f),new(-1.18f,2.64f,-7.93f),70),
            };
            foreach(var (name,position,target,fov) in shots)
            {
                camera.transform.SetPositionAndRotation(position,Quaternion.LookRotation(target-position,Vector3.up));
                camera.fieldOfView=fov;
                camera.orthographic=false;
                yield return review.Capture(name);
            }
            AYSGraphics.Bypass=false;
            game.HideGui=false;
        }

        internal IEnumerator NativeWindow(string folder)
        {
            const string key="AYS.graphics.v06";
            string original=PlayerPrefs.GetString(key,"");
            game.ResetRound(742,180);
            game.StartRound();
            game.player.controls=false;
            AYSGraphics.Filter=AYSFilter.Organic;
            File.WriteAllText(Path.Combine(folder,"round_ready"),"Ready");
            float end=Time.realtimeSinceStartup+35;
            while(Time.realtimeSinceStartup<end && !File.Exists(Path.Combine(folder,"open_phone"))) yield return null;
            var station=Array.Find(game.stations,s=>s.source==Source.Phone);
            var position=station.playerPoint.position+Vector3.up*.015f;
            game.player.PlaceForReview(position,station.lookAt.position-position-Vector3.up*game.player.eyeHeight);
            bool open=game.TryStation(station);
            yield return new WaitForSecondsRealtime(.8f);
            review.Check("Telefon otwarty przed maksymalizacją",open && !game.player.Busy && game.Current!=null);
            File.WriteAllText(Path.Combine(folder,"phone_ready"),"Ready");
            end=Time.realtimeSinceStartup+35;
            int width=Screen.width,height=Screen.height;
            string last="";
            while(Time.realtimeSinceStartup<end)
            {
                string state=File.Exists(Path.Combine(folder,"command"))?File.ReadAllText(Path.Combine(folder,"command")).Trim():"";
                if(state!=last)
                {
                    if(state=="exit")break;
                    yield return new WaitForSecondsRealtime(.35f);
                    width=Screen.width; height=Screen.height;
                    if(state.Length>0)
                    {
                        yield return review.Capture("Native_"+state);
                        File.WriteAllText(Path.Combine(folder,"done_"+state),$"{width}x{height}; {game.Station?.source}; {AYSGraphics.Filter}");
                    }
                    last=state;
                }
                yield return null;
            }
            review.Check("Telefon i profil aktywne po skalowaniu systemowym",open && game.Current!=null && AYSGraphics.Filter==AYSFilter.Organic);
            if(string.IsNullOrEmpty(original))PlayerPrefs.DeleteKey(key);
            else PlayerPrefs.SetString(key,original);
            PlayerPrefs.Save();
            AYSGraphics.Reload();
        }
    }
}
