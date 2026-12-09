using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        static readonly string[] ChannelName={"DOLINA 1","LOKALNA 2","PRYZMAT 3"};
        static readonly Color[] ChannelColor={new(.105f,.30f,.39f),new(.40f,.16f,.16f),new(.21f,.31f,.23f)};
        string broadcastKey;
        Texture2D newsPresenter;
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

        void Television(float w,float h,Story story)
        {
            if(story==null)return;
            StartBroadcast(story);
            int channel=game.Channel;
            var camera=game.player.eye;
            var normalized=game.Station.ScreenRect(camera);
            var picture=new Rect(normalized.x*w,normalized.y*h,normalized.width*w,normalized.height*h);
            picture=Rect.MinMaxRect(Mathf.Max(21,picture.xMin),Mathf.Max(38,picture.yMin),Mathf.Min(w-22,picture.xMax),Mathf.Min(h-196,picture.yMax));
            int image=VisualPart(story);
            if(picture.width>=185&&picture.height>=102)
            {
                var tint=ChannelColor[channel];
                TvStudio(picture,channel,tint);
                var report=new Rect(picture.x+picture.width*.07f,picture.y+picture.height*.13f,picture.width*.47f,picture.height*.44f);
                if(image>=0&&game.quarry)
                {
                    GUI.DrawTexture(report,game.quarry,ScaleMode.ScaleAndCrop);
                    if(Hit(report))game.SaveFragment(image);
                    if(game.Round.Contains(Source.TV,story,image))CropMarks(report,Brass);
                }
                else Text(report,Byline(story).publisher,Face.System,Mathf.Clamp((int)(picture.width*.036f),16,26),Cream,true);
                if(!newsPresenter)newsPresenter=Resources.Load<Texture2D>("AYS08/Presenter");
                var anchor=new Rect(picture.x+picture.width*.49f,picture.y+picture.height*.07f,picture.width*.49f,picture.height*.70f);
                if(newsPresenter)GUI.DrawTexture(anchor,newsPresenter,ScaleMode.ScaleToFit);
                for(float line=picture.y+4;line<picture.yMax-60;line+=4)
                    Rule(picture.x,line,picture.width,new Color(.03f,.06f,.07f,.065f));
                var bug=new Rect(picture.xMax-125,picture.y+9,114,22);
                Fill(bug,tint);
                Text(bug,ChannelName[channel],Face.Mono,12,Cream,true,TextAnchor.MiddleCenter);
                float lowerHeight=Mathf.Min(74,Mathf.Max(47,picture.height*.24f));
                var lower=new Rect(picture.x,picture.yMax-lowerHeight,picture.width,lowerHeight);
                Fill(lower,tint);
                Text(new Rect(lower.x+8,lower.y+5,lower.width-16,lower.height-23),story.title,channel==1?Face.Serif:Face.System,
                    Mathf.Clamp(Mathf.RoundToInt(picture.width*.036f),14,23),Cream,true);
                var crawl=new Rect(lower.x,lower.yMax-19,lower.width,19);
                Fill(crawl,new Color(.045f,.084f,.09f));
                Text(new Rect(crawl.x+7,crawl.y+2,crawl.width-15,16),Byline(story).publisher+"  /  "+story.date,Face.Mono,11,Cream);
                if(game.SwitchFx>.03f)Fill(picture,WithAlpha(Night,.17f*game.SwitchFx/.16f));
            }
            var remote=new Rect(w-316,22,298,38);
            Shape(remote,WithAlpha(Night,.94f),5);
            for(int i=0;i<3;i++)
            {
                var btn=new Rect(remote.x+5+i*56,remote.y+4,52,30);
                if(QuietButton(btn,$"{i+1}",Icon.Tv,Cream,i==channel?ChannelColor[i]:Petrol,true,i==channel))
                    game.SelectChannel(i);
            }
            if(QuietButton(new Rect(remote.x+174,remote.y+4,31,30),"",Icon.Pause,Cream,Petrol))game.SetPause(true);
            if(QuietButton(new Rect(remote.xMax-87,remote.y+4,82,30),"Wyjdź",Icon.Close,Cream,Petrol))game.ExitStation();
            if(game.Station)Transcript(w,h,story,ChannelName[channel]+"    /    "+Byline(story).publisher,image);
        }

        void TvStudio(Rect r,int channel,Color tint)
        {
            Fill(r,Color.Lerp(new Color(.085f,.13f,.16f),tint,.72f));
            int bands=7;
            for(int i=0;i<bands;i++)
            {
                float x=r.x+r.width*(i/(float)bands);
                Fill(new Rect(x,r.y,r.width/bands,r.height),WithAlpha(tint,.12f+.042f*i));
            }
            var field=new Rect(r.x+r.width*.065f,r.y+r.height*.117f,r.width*.48f,r.height*.47f);
            Stroke(field,WithAlpha(Cream,.38f),1);
            Rule(r.x,r.y+r.height*.69f,r.width,WithAlpha(Cream,.48f));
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
