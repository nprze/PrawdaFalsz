using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud : MonoBehaviour
    {
        public AYSGame game;
        static readonly Color Ink=Color32From(36,43,44), Cream=Color32From(251,241,218);
        static readonly Color Pale=Color32From(204,214,209), Dim=Color32From(145,164,159), Night=Color32From(22,31,34);
        static readonly Color Brass=Color32From(230,197,122), Petrol=Color32From(25,75,78);
        // Bright orange for the end-of-round actions, which have to stand out; EndInk is the text on it.
        static readonly Color EndOrange=new(1f,.56f,.10f), EndInk=new(.13f,.09f,.04f);
        enum Face { Sans, Serif, Mono, System, Script }
        readonly Dictionary<(Face,int,Color,bool,TextAnchor,bool),GUIStyle> styles=new();
        Font[] fonts;
        Vector2Int windowedSize;
        bool? phoneHasPointerPress;
        const string MouseSensitivityControl = "PauseMouseSensitivity";
        const float MouseSensitivityMin = 0f, MouseSensitivityMax = 1f;
        const float MouseSensitivityDisplayScale = 10f;
        string mouseSensitivityInput;
        int mouseSensitivityControlId;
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
                var display=AYSDisplaySettings.Instance;
                bool confirmingDisplay=display && display.Pending;
                if(accessOpen && !confirmingDisplay)Accessibility(w,h);
                else
                {
                    GUI.enabled=wasEnabled && !confirmingDisplay;
                    try { Pause(w,h,display); }
                    finally { GUI.enabled=wasEnabled; }
                    if(confirmingDisplay)DrawDisplayConfirmation(w,h,display);
                }
            }
            else
            {
                accessOpen=false;
                displayDraft=null;
            }
        }

        void DrawDevices(float w,float h,Rect phone,Event input)
        {
            bool showStation=game.Station&&!game.player.Busy;
            if(!game.PhoneOpen)
            {
                phoneHasPointerPress=null;
                if(showStation)ShowDevice(w,h,phone);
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
                if(routeToPhone)DrawStationUnderPointer(w,h,phone,input,pointerEvent);
                else ShowDevice(w,h,phone);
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
        }

        void DrawStationUnderPointer(float w,float h,Rect phone,Event input,bool pointerEvent)
        {
            var type=input.type;
            var pointer=input.mousePosition;
            if(pointerEvent)input.type=EventType.Ignore;
            // Repaint the station normally, with hover only on the visible surface.
            input.mousePosition=new Vector2(-10000,-10000);
            try { ShowDevice(w,h,phone); }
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

        void Pause(float w,float h,AYSDisplaySettings display)
        {
            var r=Center(w,h,455,474);
            Shape(r,Night,5);
            Text(new Rect(r.x+25,r.y+19,r.width-50,51),"Pauza",Face.Serif,34,Cream,true);
            float x=r.x+26, width=r.width-52;
            Text(new Rect(x+7,r.y+280,width-14,22),"Czułość myszy",Face.Sans,15,Pale);
            var field=new Rect(x+width-104,r.y+305,97,30);
            DrawMouseSensitivity(new Rect(x+7,field.center.y-8,field.x-x-23,16),field);
            Text(new Rect(x+7,r.y+337,width-14,20),
                $"Zakres {FormatMouseSensitivity(MouseSensitivityMin)}–{FormatMouseSensitivity(MouseSensitivityMax)}",Face.Sans,12,Dim);
            if(QuietButton(new Rect(x,r.y+70,width,35),"Wróć do gry",Icon.Forward,Cream,Petrol))game.SetPause(false);
            if(QuietButton(new Rect(x,r.y+110,width,34),"Dostępność",Icon.Person,Cream,Petrol))accessOpen=true;
            if(display)DrawPauseDisplay(new Rect(x+7,r.y+155,width-14,31),display);
            // Ends the round early: one second is left on the timer, so the ending follows right after the pause.
            bool wasEnabled=GUI.enabled;
            bool canFinish=game.RoundRunning;
            GUI.enabled=wasEnabled && canFinish;
            var finish=new Rect(x,r.y+374,width,35);
            Shape(finish,canFinish?EndOrange:WithAlpha(EndOrange,.25f),3);
            if(QuietButton(finish,"Zakończ rozgrywkę",Icon.Check,EndInk,Color.Lerp(EndOrange,Color.white,.25f),canFinish))game.FinishRoundEarly();
            GUI.enabled=wasEnabled;
            if(QuietButton(new Rect(x,r.y+416,width,35),"Zakończ grę",Icon.Close,Pale,Petrol))
            {
                CommitMouseSensitivity();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying=false;
#else
                Application.Quit();
#endif
            }
        }

        void DrawMouseSensitivity(Rect slider,Rect field)
        {
            var inputEvent=Event.current;
            bool focused=GUI.GetNameOfFocusedControl()==MouseSensitivityControl;
            bool submit=focused && inputEvent.type==EventType.KeyDown &&
                inputEvent.keyCode is KeyCode.Return or KeyCode.KeypadEnter;
            bool clickOutside=inputEvent.type==EventType.MouseDown && !field.Contains(inputEvent.mousePosition);
            if(submit || !focused || clickOutside)CommitMouseSensitivity();
            if(submit)inputEvent.Use();

            game.player.sensitivity=GUI.HorizontalSlider(slider,game.player.sensitivity,MouseSensitivityMin,MouseSensitivityMax);
            Fill(field,Petrol);
            Stroke(field,focused && !submit && !clickOutside ? Brass : Dim);
            var textArea=new Rect(field.x+8,field.y,field.width-16,field.height);
            var draft=mouseSensitivityInput ?? FormatMouseSensitivity(game.player.sensitivity);
            GUI.SetNextControlName(MouseSensitivityControl);
            draft=GUI.TextField(textArea,draft,12,Style(Face.Mono,15,Cream,false,TextAnchor.MiddleLeft,false));
            if(GUI.GetNameOfFocusedControl()==MouseSensitivityControl)
            {
                mouseSensitivityInput=draft;
                mouseSensitivityControlId=GUIUtility.keyboardControl;
            }
        }

        static string FormatMouseSensitivity(float sensitivity) =>
            (sensitivity*MouseSensitivityDisplayScale).ToString("0.00",CultureInfo.InvariantCulture);

        internal void CommitMouseSensitivity()
        {
            if(mouseSensitivityInput==null)return;
            if(mouseSensitivityInput!=FormatMouseSensitivity(game.player.sensitivity) &&
                float.TryParse(mouseSensitivityInput.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out float displayedSensitivity)
                && !float.IsNaN(displayedSensitivity) && !float.IsInfinity(displayedSensitivity))
                game.player.sensitivity=Mathf.Clamp(displayedSensitivity/MouseSensitivityDisplayScale,MouseSensitivityMin,MouseSensitivityMax);
            if(GUIUtility.keyboardControl==mouseSensitivityControlId)GUIUtility.keyboardControl=0;
            mouseSensitivityInput=null;
            mouseSensitivityControlId=0;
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
