using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace AreYouSure
{
    sealed class AYSStage07InputReview
    {
        readonly AYSReview review;
        readonly AYSGame game;
        readonly AYSHud hud;
        readonly string folder;

        internal AYSStage07InputReview(AYSReview review,string folder)
        {
            this.review=review;
            game=review.game;
            this.folder=folder;
            hud=UnityEngine.Object.FindFirstObjectByType<AYSHud>();
        }

        internal IEnumerator Run()
        {
            float initialRadio=game.audioRig.RadioVolume;
            game.ResetRound(742,180);
            game.StartRound();
            yield return Open(Source.Phone);
            State("ready");
            string seen="";
            string path=Path.Combine(folder,"command");
            double until=Time.realtimeSinceStartupAsDouble+110;
            while(Time.realtimeSinceStartupAsDouble<until)
            {
                string text="";
                try
                {
                    using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
                    using var reader=new StreamReader(stream);
                    text=reader.ReadToEnd().Trim();
                }
                catch(IOException) { }
                if(text.Length==0||text==seen) { yield return null;continue; }
                seen=text;
                var args=text.Split(':');
                if(args[0]=="exit")break;
                if(args[0]=="restore"&&float.TryParse(args[1],NumberStyles.Float,CultureInfo.InvariantCulture,out float vol))initialRadio=vol;
                if(args[0]=="open"&&Enum.TryParse<Source>(args[1],out var source))yield return Open(source);
                else yield return new WaitForSecondsRealtime(.22f);
                if(args[0]=="shot")yield return review.Capture(args[1]);
                State(args.Length>2?args[2]:args[1]);
            }
            if(!Mathf.Approximately(game.audioRig.RadioVolume,initialRadio))game.audioRig.SetRadioVolume(initialRadio);
        }

        IEnumerator Open(Source source)
        {
            if(game.Notebook)game.ToggleNotebook();
            if(game.Station)
            {
                game.ExitStation();
                yield return new WaitForSecondsRealtime(.63f);
            }
            var station=game.stations.Single(s=>s.source==source);
            var p=station.playerPoint.position+Vector3.up*.016f;
            game.player.PlaceForReview(p,station.lookAt.position-p-Vector3.up*game.player.eyeHeight);
            bool open=game.TryStation(station);
            if(open&&source==Source.Window)
                for(int i=0;i<3;i++)
                    if(game.Round.Get(source,i).fragments.Length>1) { game.SelectChannel(i); break; }
            yield return new WaitForSecondsRealtime(.74f);
            review.Check("Gotowe urządzenie do fizycznego kliknięcia "+source,open&&!game.player.Busy);
        }

        void State(string name)
        {
            var actual=hud.ReadStage07InputState();
            var cam=game.player.eye;
            if(game.Station&&game.Station.source==Source.Radio)
            {
                string Point(Transform t)
                {
                    var q=cam.WorldToViewportPoint(t.position);
                    return string.Format(CultureInfo.InvariantCulture,"{0:0}|{1:0}",q.x*Screen.width,(1-q.y)*Screen.height);
                }
                actual+="|"+game.Frequency.ToString(CultureInfo.InvariantCulture)+"|"+Point(game.Station.tuningKnob)+"|"+Point(game.Station.volumeKnob);
            }
            if(game.Station&&game.Station.source==Source.Phone)actual+="|"+hud.HasSentReply;
            File.WriteAllText(Path.Combine(folder,"state_"+name),actual);
        }
    }
}
