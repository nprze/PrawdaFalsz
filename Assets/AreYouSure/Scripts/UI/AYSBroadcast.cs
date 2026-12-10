using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        string broadcastKey;
        Vector2 bubblePosition;
        int bubbleSpeaker=-1,bubbleFrame=-1;
        float bubbleReveal,dragFrequency,dragVolume;

        void ResetBroadcast()
        {
            broadcastKey=null;
            bubbleSpeaker=-1;
            bubbleFrame=-1;
            bubbleReveal=0;
        }

        void StartBroadcast(Story story)
        {
            if(story==null||broadcastKey==story.id)return;
            broadcastKey=story.id;
            fragment=0;
        }

        // The TV shows the film of the selected channel, framed by the TV screen as seen from the camera.
        void Television(float w,float h,Story story)
        {
            int channel=game.Channel;
            var normalized=game.Station.ScreenRect(game.player.eye);
            var picture=new Rect(normalized.x*w,normalized.y*h,normalized.width*w,normalized.height*h);
            picture=Rect.MinMaxRect(Mathf.Max(21,picture.xMin),Mathf.Max(38,picture.yMin),Mathf.Min(w-22,picture.xMax),Mathf.Min(h-22,picture.yMax));
            if(picture.width>=40&&picture.height>=24)
            {
                Fill(picture,Color.black);
                var film=game.television?game.television.Picture:null;
                if(film)GUI.DrawTexture(picture,film,ScaleMode.ScaleToFit);
                if(game.SwitchFx>.03f)Fill(picture,WithAlpha(Night,.17f*game.SwitchFx/.16f));
            }
            int channels=game.ChannelCount(Source.TV);
            var remote=new Rect(w-18-(channels*56+130),22,channels*56+130,38);
            Shape(remote,WithAlpha(Night,.94f),5);
            for(int i=0;i<channels;i++)
            {
                var btn=new Rect(remote.x+5+i*56,remote.y+4,52,30);
                if(QuietButton(btn,$"{i+1}",Icon.Tv,Cream,i==channel?Brass:Petrol,true,i==channel))
                    game.SelectChannel(i);
            }
            if(QuietButton(new Rect(remote.x+11+channels*56,remote.y+4,31,30),"",Icon.Pause,Cream,Petrol))game.SetPause(true);
            if(QuietButton(new Rect(remote.xMax-87,remote.y+4,82,30),"Wyjdź",Icon.Close,Cream,Petrol))game.ExitStation();
        }

        void Radio(float w,float h,Story story)
        {
            var station=game.Station;
            var tint=new Color(.91f,.79f,.57f);
            DrawKnob(station.tuningKnob,true,w,h);
            DrawKnob(station.volumeKnob,false,w,h);
            var info=new Rect(w-263,21,245,64);
            Shape(info,WithAlpha(Night,.93f),3);
            Glyph(Icon.Radio,new Rect(info.x+11,info.y+12,27,27),tint);
            Text(new Rect(info.x+50,info.y+10,info.width-59,27),$"{game.Frequency:0.0} MHz",Face.Mono,21,tint,true);
            Text(new Rect(info.x+51,info.y+40,info.width-58,20),game.Tuned?"Stacja dostrojona":"Szukaj stacji na skali",Face.Sans,13,Pale);
            if(QuietButton(new Rect(w-106,92,87,28),"Wyjdź",Icon.Close,Cream,Petrol))game.ExitStation();
            if(!game.Station)return;
            if(story==null)
            {
                var bar=Center(w,h,410,40);
                bar.y=h-106;
                Shape(bar,WithAlpha(Night,.94f),4);
                Text(bar,"Szmer między stacjami",Face.Sans,15,Pale,false,TextAnchor.MiddleCenter);
                return;
            }
            StartBroadcast(story);
            Transcript(w,h,story,$"FM {game.Frequency:0.0}    /    {Byline(story).publisher}",-1);
        }

        void DrawKnob(Transform knob,bool tune,float w,float h)
        {
            if(!knob)return;
            var camera=game.player.eye;
            if(camera.WorldToViewportPoint(knob.position).z<0)return;
            Vector2 point=ScreenPoint(camera,knob.position,w,h);
            float radius=tune?22:14;
            var target=new Rect(point.x-radius,point.y-radius,radius*2,radius*2);
            int handle=GUIUtility.GetControlID(tune?70201:70202,FocusType.Passive);
            var e=Event.current;
            bool over=(point-e.mousePosition).sqrMagnitude<radius*radius;
            bool moving=GUIUtility.hotControl==handle;
            if(e.type==EventType.MouseDown&&e.button==0&&over)
            {
                GUIUtility.hotControl=handle;
                moving=true;
                dragFrequency=game.Frequency;
                dragVolume=game.audioRig.RadioVolume;
                e.Use();
            }
            else if(moving&&e.type==EventType.MouseDrag)
            {
                float drift=e.delta.x-e.delta.y;
                if(tune)
                {
                    dragFrequency=Mathf.Clamp(dragFrequency+drift*.054f,87.5f,108);
                    if(Mathf.Abs(dragFrequency-game.Frequency)>=.075f)game.SetFrequency(dragFrequency);
                }
                else
                {
                    dragVolume=Mathf.Clamp01(dragVolume+drift*.009f);
                    game.audioRig.SetRadioVolume(dragVolume);
                    game.Station.SetVolume(dragVolume);
                }
                e.Use();
            }
            else if(moving&&e.type==EventType.MouseUp)
            {
                GUIUtility.hotControl=0;
                e.Use();
            }
            if(!over&&!moving)
            {
                if(tune&&showHints)CropMarks(target,WithAlpha(Cream,.28f));
                return;
            }
            CropMarks(target,WithAlpha(Brass,moving?.85f:.67f));
            var legend=new Rect(point.x-80,point.y+radius+7,160,29);
            Shape(legend,WithAlpha(Night,.93f),3);
            Text(legend,tune?"Przeciągnij, aby stroić":$"Głośność  {game.audioRig.RadioVolume:P0}",Face.Sans,13,Cream,false,TextAnchor.MiddleCenter);
        }

        void Transcript(float w,float h,Story story,string source,int photo)
        {
            if(story.fragments.Length==0)return;
            fragment=Mathf.Clamp(fragment,0,story.fragments.Length-1);
            var line=story.fragments[fragment];
            float width=Mathf.Min(675,w*.59f);
            int text=ReaderSize(16);
            var voice=game.Station.source==Source.Radio?Face.Script:Face.Sans;
            float textHeight=Height(line.text,width-36,voice,text)+3;
            var bar=new Rect((w-width)*.5f,h-(43+textHeight+66),width,textHeight+63);
            Shape(bar,new Color(.036f,.065f,.069f,.98f),5);
            Text(new Rect(bar.x+16,bar.y+7,bar.width-32,21),source,Face.Mono,12,Brass,true);
            bool saved=game.Round.Contains(game.Station.source,story,fragment);
            if(saved)Fill(new Rect(bar.x+15,bar.y+29,bar.width-30,textHeight),WithAlpha(Brass,.16f));
            Text(new Rect(bar.x+16,bar.y+28,bar.width-32,textHeight),line.text,voice,text,Cream);
            float y=bar.yMax-30;
            if(QuietButton(new Rect(bar.x+6,y,29,25),"",Icon.Back,Cream,Petrol,fragment>0))MoveTranscript(-1,story);
            if(QuietButton(new Rect(bar.x+37,y,29,25),"",Icon.Forward,Cream,Petrol,fragment+1<story.fragments.Length))MoveTranscript(1,story);
            Text(new Rect(bar.x+71,y+3,98,23),$"{fragment+1} z {story.fragments.Length}",Face.Mono,12,Pale);
            if(photo>=0&&photo!=fragment&&QuietButton(new Rect(bar.xMax-296,y,125,25),"Zapisz kadr",Icon.Photo,Cream,Petrol))
                game.SaveFragment(photo);
            if(QuietButton(new Rect(bar.xMax-170,y,163,25),saved?"Usuń zapis":"Zapisz fragment",saved?Icon.Check:Icon.Save,Cream,Petrol))
                game.SaveFragment(fragment);
        }

        void MoveTranscript(int direction,Story story)
        {
            int next=Mathf.Clamp(fragment+direction,0,story.fragments.Length-1);
            if(next==fragment)return;
            fragment=next;
            game.audioRig?.UiTick();
        }
    }
}
