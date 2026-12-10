using System;
using System.Collections.Generic;
using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud : MonoBehaviour
    {
        public AYSGame game;
        static readonly Color Ink=Color32From(36,43,44), Cream=Color32From(251,241,218);
        static readonly Color Pale=Color32From(204,214,209), Dim=Color32From(145,164,159), Night=Color32From(22,31,34);
        static readonly Color Brass=Color32From(230,197,122), Petrol=Color32From(25,75,78);
        enum Face { Sans, Serif, Mono, System, Script }
        readonly Dictionary<(Face,int,Color,bool,TextAnchor,bool),GUIStyle> styles=new();
        Font[] fonts;
        Vector2Int windowedSize;
        bool? phoneHasPointerPress;
        static float HudScale=>Mathf.Min(Screen.width/1280f,Screen.height/720f);

        static Color Color32From(byte red,byte green,byte blue)=>new Color32(red,green,blue,255);
        Font LoadFont(string family)=>Font.CreateDynamicFontFromOSFont(family,22);

        GUIStyle Style(Face face,int size,Color color,bool bold=false,TextAnchor anchor=TextAnchor.UpperLeft,bool wrap=true)
        {
            if(color.a<.999f)
            {
                var opaque=Style(face,size,new Color(color.r,color.g,color.b,1),bold,anchor,wrap);
                return opaque;
            }
            var key=(face,size,color,bold,anchor,wrap);
            if(styles.TryGetValue(key,out var result))return result;
            fonts??=new[]{LoadFont("Segoe UI"),LoadFont("Georgia"),LoadFont("Consolas"),LoadFont("Tahoma"),LoadFont("Segoe Print")};
            result=new GUIStyle(GUI.skin.label)
            {
                font=fonts[(int)face],fontSize=size,fontStyle=bold?FontStyle.Bold:FontStyle.Normal,
                alignment=anchor,wordWrap=wrap,padding=new RectOffset(0,0,0,0),richText=false,
                clipping=TextClipping.Clip
            };
            result.normal.textColor=color; result.hover.textColor=color; result.active.textColor=color;
            result.focused.textColor=color;
            styles.Add(key,result);
            return result;
        }

        void OnDisable()
        {
            StopMediaExposure();
            StopPcPageTiming();
            ReleasePhoneGame();
            if(phonePage==PhonePage.TowerStack)ReturnPhoneToHome();
        }

        void OnDestroy()
        {
            SetUiCursor(false);
            ResetPcPageTimes();
            ResetMediaExposure();
            ReleasePcScrollbarSkin();
            if(fonts!=null)foreach(var font in fonts)if(font)Destroy(font);
        }

        void OnGUI()
        {
            if(!game || game.Round==null || game.HideGui)
            {
                StopMediaExposure();
                return;
            }
            ReadUiSettings();
            var transform=GUI.matrix;
            float scale=HudScale;
            if(scale<.01f)return;
            float w=Screen.width/scale,h=Screen.height/scale;
            GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(scale,scale,1));
            SetUiCursor(game.Station && game.Station.source==Source.Computer &&
                !game.player.Busy && !game.Paused);
            try
            {
                SearchHud(w,h);
            }
            finally { GUI.matrix=transform; }
        }

        void SearchHud(float w,float h)
        {
            if(!game.Station)deviceOpen=null;
            BeginMediaObservation();
            var phone=PhoneShell(w,h);
            FeedSeen();
            bool paused=game.Paused, wasEnabled=GUI.enabled;
            var input=Event.current;
            var eventType=input.type;
            // Scroll views and custom device controls can read events directly.
            bool blockInput=paused && eventType!=EventType.Layout && eventType!=EventType.Repaint;
            if(paused)GUI.enabled=false;
            if(blockInput)input.type=EventType.Ignore;
            try
            {
                RoundHud(w,h);
                DrawDevices(w,h,phone,input);
            }
            finally
            {
                GUI.enabled=wasEnabled;
                if(blockInput)input.type=eventType;
            }

            if(paused)
            {
                Fill(new Rect(0,0,w,h),WithAlpha(Night,.38f));
                if(accessOpen)Accessibility(w,h);
                else if(graphicsPage!=0)GraphicsPanel(w,h);
                else Pause(w,h);
            }
            else accessOpen=false;
        }

        void DrawDevices(float w,float h,Rect phone,Event input)
        {
            bool showStation=game.Station&&!game.player.Busy;
            if(!game.PhoneOpen)
            {
                phoneHasPointerPress=null;
                if(showStation)ShowDevice(w,h);
                PhoneAtRest(phone);
                return;
            }

            if(game.Paused)phoneHasPointerPress=null;
            var type=input.type;
            bool pointerEvent=input.isMouse||type==EventType.ScrollWheel;
            var zoom=PhoneZoom(phone,w,h);
            Vector2 point=zoom.inverse.MultiplyPoint3x4(input.mousePosition);
            bool overPhone=phone.Contains(point)||(!game.IntroActive&&PhoneCloseRect(phone).Contains(point));
            if(type==EventType.MouseDown)phoneHasPointerPress=overPhone;
            // A drag and its release stay with the interface where the press began.
            bool routeToPhone=type is EventType.MouseDrag or EventType.MouseUp
                ? (phoneHasPointerPress??overPhone) : overPhone;

            if(showStation)
            {
                if(routeToPhone)DrawStationUnderPointer(w,h,input,pointerEvent);
                else ShowDevice(w,h);
            }

            var scaled=GUI.matrix;
            var typeAfterStation=input.type;
            if(pointerEvent&&!routeToPhone)input.type=EventType.Ignore;
            GUI.matrix=scaled*zoom;
            try { Phone(phone); }
            finally
            {
                GUI.matrix=scaled;
                if(pointerEvent&&!routeToPhone)input.type=typeAfterStation;
                if(type==EventType.MouseUp)phoneHasPointerPress=null;
            }
            if(playReport!=null)PlayReportPanel(phone,w,h);
        }

        void DrawStationUnderPointer(float w,float h,Event input,bool pointerEvent)
        {
            var type=input.type;
            var pointer=input.mousePosition;
            if(pointerEvent)input.type=EventType.Ignore;
            // Repaint the station normally, with hover only on the visible surface.
            input.mousePosition=new Vector2(-10000,-10000);
            try { ShowDevice(w,h); }
            finally
            {
                input.mousePosition=pointer;
                if(pointerEvent)input.type=type;
            }
        }

        static void Fill(Rect area,Color color)
        {
            if(area.width<=0||area.height<=0)return;
            var old=GUI.color;
            GUI.color=color;
            GUI.DrawTexture(area,Texture2D.whiteTexture);
            GUI.color=old;
        }

        static void Stroke(Rect r,Color color,float width=1)
        {
            Fill(new Rect(r.x,r.y,r.width,width),color);Fill(new Rect(r.x,r.yMax-width,r.width,width),color);
            Fill(new Rect(r.x,r.y,width,r.height),color);Fill(new Rect(r.xMax-width,r.y,width,r.height),color);
        }

        void Text(Rect r,string value,Face face,int size,Color color,bool bold=false,TextAnchor anchor=TextAnchor.UpperLeft)
        {
            if(Event.current.type!=EventType.Repaint || string.IsNullOrEmpty(value) || r.width<=0 || r.height<=0)return;
            var old=GUI.color;
            GUI.color=new Color(old.r,old.g,old.b,old.a*color.a);
            GUI.Label(r,value,Style(face,size,color,bold,anchor));
            GUI.color=old;
        }

        float Height(string s,float width,Face font,int size,bool bold=false)
            =>Mathf.Ceil(Style(font,size,Ink,bold).CalcHeight(new GUIContent(s),Mathf.Max(18,width)))+3;

        bool Link(Rect r,string text,Face face,int size,Color color,Color hover,bool selected=false,bool center=false)
        {
            if(selected||r.Contains(Event.current.mousePosition))Fill(r,hover);
            return GUI.Button(r,text,Style(face,size,color,selected,center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft));
        }

        bool Hit(Rect area)=>GUI.Button(area,GUIContent.none,GUIStyle.none);
        static Rect Center(float w,float h,float width,float height)=>new((w-width)*.5f,(h-height)*.5f,width,height);
        static Color WithAlpha(Color c,float alpha)=>new(c.r,c.g,c.b,alpha);

        void Pause(float w,float h)
        {
            var r=Center(w,h,435,484);
            Shape(r,Night,5);
            Text(new Rect(r.x+25,r.y+19,r.width-50,51),"Pauza",Face.Serif,34,Cream,true);
            float x=r.x+26, width=r.width-52;
            if(QuietButton(new Rect(x,r.y+79,width,35),"Wróć do gry",Icon.Forward,Cream,Petrol))game.SetPause(false);
            if(QuietButton(new Rect(x,r.y+121,width,34),"Grafika i wyświetlanie",Icon.Tv,Cream,Petrol))OpenGraphics();
            if(QuietButton(new Rect(x,r.y+161,width,34),"Dostępność",Icon.Person,Cream,Petrol))accessOpen=true;
            if(Link(new Rect(x+6,r.y+204,width-12,31),"Styl świata    "+AYSStyle.Names[game.style.activeProfile],Face.Sans,16,Pale,Petrol))game.style.Apply((game.style.activeProfile+1)%3);
            if(Link(new Rect(x+6,r.y+240,width-12,29),game.style.school?"Wydajność    School":"Wydajność    Quality",Face.Sans,16,Pale,Petrol))game.style.SetSchool(!game.style.school);
            Text(new Rect(x+7,r.y+287,width-14,22),"Czułość myszy",Face.Sans,15,Pale);
            game.player.sensitivity=GUI.HorizontalSlider(new Rect(x+7,r.y+313,width-14,16),game.player.sensitivity,.032f,.30f);
            Text(new Rect(x+7,r.y+341,width-14,24),$"Kołysanie kamery    {game.player.cameraMotion:P0}",Face.Sans,15,Pale);
            var sway=GUI.HorizontalSlider(new Rect(x+7,r.y+370,width-14,17),game.player.cameraMotion,0,1);
            if(Mathf.Abs(sway-game.player.cameraMotion)>.001f)game.player.SetCameraMotion(sway);
            if(QuietButton(new Rect(x,r.y+421,width,35),"Zakończ grę",Icon.Close,Pale,Petrol))Application.Quit();
        }

        internal void ToggleFullscreen()
        {
            var display=Screen.currentResolution;
            if(Screen.fullScreen)
            {
                var size=windowedSize.x>0?windowedSize:new Vector2Int(1600,900);
                Screen.SetResolution(Mathf.Min(size.x,display.width),Mathf.Min(size.y,display.height),FullScreenMode.Windowed);
                return;
            }
            windowedSize=new Vector2Int(Screen.width,Screen.height);
            Screen.SetResolution(display.width,display.height,FullScreenMode.FullScreenWindow);
        }
    }
}
