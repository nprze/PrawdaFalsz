using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        static readonly Color BubblePaper=new(.943f,.909f,.822f), BubbleInk=new(.111f,.148f,.145f);

        void Window(float w,float h,Story story)
        {
            if(story==null||story.fragments.Length==0)return;
            StartBroadcast(story);
            fragment=Mathf.Clamp(fragment,0,story.fragments.Length-1);
            var cam=game.player.eye;
            var speaker=fragment%2;
            var head=atmosphere?atmosphere.SpeakerHead(speaker):null;
            var other=atmosphere?atmosphere.SpeakerHead(1-speaker):null;
            var line=story.fragments[fragment].text;
            var panel=new Rect((w-465)*.5f,h-91,465,43);
            Shape(panel,WithAlpha(Night,.94f),6);
            if(QuietButton(new Rect(panel.x+7,panel.y+6,91,31),"Wstecz",Icon.Back,Cream,Petrol,fragment>0))AdvanceWindow(-1);
            if(QuietButton(new Rect(panel.x+100,panel.y+6,92,31),"Dalej",Icon.Forward,Cream,Petrol,fragment+1<story.fragments.Length))AdvanceWindow(1);
            Text(new Rect(panel.x+200,panel.y+5,82,31),$"{fragment+1}/{story.fragments.Length}",Face.Mono,13,Pale,false,TextAnchor.MiddleCenter);
            if(QuietButton(new Rect(panel.xMax-108,panel.y+6,99,31),"Odejdź",Icon.Close,Cream,Petrol))game.ExitStation();
            if(!game.Station)return;

            var selector=new Rect(w-218,21,200,34);
            Shape(selector,WithAlpha(Night,.91f),3);
            if(QuietButton(new Rect(selector.x+4,selector.y+2,29,30),"",Icon.Back,Cream,Petrol))game.ChangeStationBy(-1);
            Text(selector,$"Rozmowa {game.Channel+1} z 3",Face.Sans,14,Cream,false,TextAnchor.MiddleCenter);
            if(QuietButton(new Rect(selector.xMax-33,selector.y+2,29,30),"",Icon.Forward,Cream,Petrol))game.ChangeStationBy(1);

            var raw=head?cam.WorldToViewportPoint(head.position):Vector3.zero;
            if(head&&raw.z>0&&raw.x>.014f&&raw.x<.986f&&raw.y>.12f&&raw.y<.92f&&CanSeeWorld(cam.transform.position,head.position))
                DrawSpeech(w,h,line,speaker,head,other,raw,story);
            else
            {
                bubbleSpeaker=-1;
                if(showHints)Text(new Rect(panel.x,panel.y-27,panel.width,23),"Rozmówca jest poza widokiem",Face.Sans,14,Pale,false,TextAnchor.MiddleCenter);
            }
            var e=Event.current;
            if(e.type==EventType.KeyDown&&e.keyCode==KeyCode.Space)
            {
                AdvanceWindow(1);
                e.Use();
            }
        }

        void DrawSpeech(float w,float h,string line,int speaker,Transform head,Transform other,Vector3 raw,Story story)
        {
            var cam=game.player.eye;
            var anchor=ScreenPoint(cam,head.position+Vector3.up*.10f,w,h);
            var pane=atmosphere.SpeakerPane(cam,raw.x);
            float left=Mathf.Max(17,pane.x*w+8),right=Mathf.Min(w-17,pane.y*w-8);
            if(right-left<270) { left=18;right=w-18; }
            int type=ReaderSize(17);
            float measure=Style(Face.Script,type,BubbleInk,false,TextAnchor.UpperLeft,false).CalcSize(new GUIContent(line)).x;
            float width=Mathf.Clamp(measure+39,229,Mathf.Min(384,right-left));
            float height=Height(line,width-31,Face.Script,type)+63;
            if(other)
            {
                var p=cam.WorldToViewportPoint(other.position);
                if(p.z>0)anchor.y=Mathf.Min(anchor.y,(1-p.y)*h-20);
            }
            var goal=new Vector2(Mathf.Clamp(anchor.x-width*.5f,left,right-width),Mathf.Clamp(anchor.y-height-23,42,h-height-112));
            if(speaker!=bubbleSpeaker)
            {
                bubbleSpeaker=speaker;
                bubblePosition=goal;
                bubbleReveal=Time.unscaledTime;
            }
            else if(bubbleFrame!=Time.frameCount)bubblePosition=Vector2.Lerp(bubblePosition,goal,1-Mathf.Exp(-16*Time.unscaledDeltaTime));
            bubbleFrame=Time.frameCount;
            var body=new Rect(Mathf.Clamp(bubblePosition.x,left,right-width),Mathf.Min(bubblePosition.y,goal.y+4),width,height);
            float reveal=Mathf.Lerp(.76f,1,Mathf.SmoothStep(0,1,(Time.unscaledTime-bubbleReveal)/.13f));
            Shape(new Rect(body.x+2,body.y+3,width,height),new Color(.029f,.054f,.055f,.40f),12);
            Shape(body,WithAlpha(BubblePaper,reveal),12);
            float tip=Mathf.Clamp(raw.x*w,body.x+19,body.xMax-19);
            for(int i=0;i<12;i++)
                Fill(new Rect(tip-(17-i)*.51f,body.yMax-1+i,17-i,1),WithAlpha(BubblePaper,reveal));
            Text(new Rect(body.x+14,body.y+9,width-28,19),speaker==0?"Marta":"Kamil",Face.Mono,13,new Color(.34f,.23f,.16f),true);
            Text(new Rect(body.x+14,body.y+30,width-28,height-53),line,Face.Script,type,BubbleInk);
            bool saved=game.Round.Contains(Source.Window,story,fragment);
            if(QuietButton(new Rect(body.x+8,body.yMax-28,width-16,24),saved?"Usuń zapis":"Zapisz wypowiedź",saved?Icon.Check:Icon.Save,BubbleInk,new Color(.87f,.80f,.63f)))
                game.SaveFragment(fragment);
        }

        internal void AdvanceWindow(int direction)
        {
            var story=game.Current;
            if(!game.Station||game.Station.source!=Source.Window||story==null||story.fragments.Length==0)return;
            StartBroadcast(story);
            MoveTranscript(direction,story);
        }
    }
}
