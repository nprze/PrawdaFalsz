using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        internal enum Icon { Close, Back, Forward, Home, Mail, Feed, Phone, Bell, Archive, Paper, Tv, Radio, Globe, Photo, Check, Save, Expand, Person, Comments, Share, Heart, Arrow, Volume, Search, Minus, Pause, Plus, TabClose, NavigateBack, NavigateForward, Stack }
        static float typeScale=1,markerStrength=.8f,interfaceVolume=.72f;
        static bool showHints=true,loadedUi;
        readonly RaycastHit[] visibilityHits=new RaycastHit[32];
        readonly float[] markerFade=new float[6];
        static readonly Texture2D[] glyphs=new Texture2D[(int)Icon.Stack+1];
        int markerFrame=-1;
        Texture2D phoneBackdrop,cursorTexture;
        bool usingPcCursor;

        static void ReadUiSettings()
        {
            if(loadedUi)return;
            loadedUi=true;
            typeScale=Mathf.Clamp(PlayerPrefs.GetFloat("AYS07.text",1),1,1.25f);
            markerStrength=Mathf.Clamp01(PlayerPrefs.GetFloat("AYS07.markers",.8f));
            interfaceVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("AYS07.volume",.72f));
            showHints=PlayerPrefs.GetInt("AYS07.hints",1)!=0;
        }

        internal static float InterfaceVolume { get { ReadUiSettings();return interfaceVolume; } }
        static int ReaderSize(int points)
        {
            ReadUiSettings();
            return Mathf.RoundToInt(points*typeScale);
        }

        void SetUiCursor(bool active)
        {
            if(active==usingPcCursor)return;
            usingPcCursor=active;
            if(active && !cursorTexture)cursorTexture=Resources.Load<Texture2D>("AYS07/Pointer");
            Cursor.SetCursor(active?cursorTexture:null,new Vector2(3,3),CursorMode.Auto);
        }

        static void Shape(Rect r,Color color,float radius=0)
        {
            if(r.width<=0||r.height<=0)return;
            if(radius<=0)Fill(r,color);
            else GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
        }

        static void Rule(float x,float y,float width,Color color)=>Fill(new Rect(x,y,width,1),color);
        static void Vertical(float x,float y,float height,Color color)=>Fill(new Rect(x,y,1,height),color);

        static void Glyph(Icon icon,Rect r,Color c)
        {
            if(Event.current.type!=EventType.Repaint)return;
            var texture=glyphs[(int)icon];
            if(!texture)texture=glyphs[(int)icon]=MakeGlyph(icon);
            DrawGlyphTexture(texture,r,c);
        }

        static void DrawGlyphTexture(Texture2D texture,Rect r,Color c)
        {
            var previous=GUI.color;
            GUI.color=c;
            GUI.DrawTexture(r,texture);
            GUI.color=previous;
        }

        static Texture2D MakeGlyph(Icon icon,float rotationDegrees=0)
        {
            // Bake the normalized line artwork once so nested scrolling and GUI scaling stay independent.
            const int size=48;
            const float edge=1f/size;
            var pixels=new Color32[size*size];
            Array.Fill(pixels,new Color32(255,255,255,0));
            var rotation=Quaternion.Euler(0,0,rotationDegrees);
            var center=new Vector2(.5f,.5f);
            void StrokeLine(Vector2 start,Vector2 end,float radius)
            {
                Vector2 line=end-start;
                float lengthSquared=line.sqrMagnitude;
                for(int y=0;y<size;y++)
                    for(int x=0;x<size;x++)
                    {
                        var offset=new Vector2((x+.5f)*edge,1-(y+.5f)*edge)-start;
                        float t=lengthSquared>0?Mathf.Clamp01(Vector2.Dot(offset,line)/lengthSquared):0;
                        float distance=(offset-t*line).magnitude;
                        byte alpha=(byte)Mathf.RoundToInt(255*Mathf.Clamp01((radius+edge*.5f-distance)/edge));
                        int index=y*size+x;
                        if(alpha>pixels[index].a)pixels[index]=new Color32(255,255,255,alpha);
                    }
            }
            void L(float x,float y,float z,float k)
            {
                var start=new Vector2(x,y);
                var end=new Vector2(z,k);
                if(rotationDegrees!=0)
                {
                    start=center+(Vector2)(rotation*(start-center));
                    end=center+(Vector2)(rotation*(end-center));
                }
                var mid=(start+end)*.5f+new Vector2(.009f,-.008f);
                StrokeLine(start,mid,.037f);
                StrokeLine(mid,end,.031f);
            }
            void Box(float x,float y,float width,float height)
            {
                L(x,y,x+width,y);L(x+width,y,x+width,y+height);
                L(x+width,y+height,x,y+height);L(x,y+height,x,y);
            }
            void Dot(float x,float y,float diameter)
                =>StrokeLine(new Vector2(x,y),new Vector2(x,y),diameter*.5f);
            switch(icon)
            {
                case Icon.Stack:
                    Box(.14f,.65f,.72f,.16f);Box(.23f,.40f,.54f,.15f);Box(.36f,.15f,.46f,.15f);break;
                case Icon.Pause:L(.39f,.21f,.39f,.80f);L(.62f,.22f,.62f,.78f);break;
                case Icon.Close:L(.24f,.24f,.76f,.76f);L(.76f,.24f,.24f,.76f);break;
                case Icon.Back:L(.69f,.18f,.30f,.5f);L(.30f,.5f,.69f,.82f);break;
                case Icon.Forward:L(.31f,.18f,.70f,.5f);L(.70f,.5f,.31f,.82f);break;
                case Icon.NavigateBack:
                    L(.17f,.50f,.84f,.50f);L(.17f,.50f,.47f,.20f);L(.17f,.50f,.47f,.80f);break;
                case Icon.NavigateForward:
                    L(.16f,.50f,.83f,.50f);L(.83f,.50f,.53f,.20f);L(.83f,.50f,.53f,.80f);break;
                case Icon.Arrow:L(.16f,.34f,.50f,.67f);L(.50f,.67f,.84f,.34f);break;
                case Icon.Home:L(.13f,.46f,.50f,.16f);L(.50f,.16f,.87f,.46f);L(.24f,.41f,.24f,.82f);L(.24f,.82f,.76f,.82f);L(.76f,.82f,.76f,.41f);break;
                case Icon.Mail:Box(.10f,.22f,.80f,.58f);L(.13f,.26f,.50f,.57f);L(.50f,.57f,.87f,.26f);break;
                case Icon.Feed:Box(.19f,.14f,.62f,.72f);L(.33f,.34f,.67f,.34f);L(.33f,.50f,.64f,.50f);L(.33f,.66f,.55f,.66f);break;
                case Icon.Phone:L(.19f,.20f,.30f,.18f);L(.30f,.18f,.41f,.39f);L(.41f,.39f,.34f,.46f);L(.34f,.46f,.54f,.66f);L(.54f,.66f,.63f,.58f);L(.63f,.58f,.81f,.71f);L(.81f,.71f,.81f,.82f);L(.81f,.82f,.54f,.82f);L(.54f,.82f,.18f,.46f);L(.18f,.46f,.19f,.20f);break;
                case Icon.Bell:L(.28f,.68f,.32f,.33f);L(.32f,.33f,.50f,.20f);L(.50f,.20f,.68f,.33f);L(.68f,.33f,.72f,.68f);L(.17f,.68f,.83f,.68f);Dot(.50f,.81f,.16f);break;
                case Icon.Archive:Box(.13f,.22f,.74f,.60f);L(.13f,.40f,.87f,.40f);L(.38f,.56f,.62f,.56f);break;
                case Icon.Paper:Box(.10f,.18f,.80f,.64f);L(.22f,.32f,.73f,.32f);L(.22f,.49f,.45f,.49f);L(.58f,.49f,.75f,.49f);L(.22f,.65f,.45f,.65f);L(.58f,.65f,.75f,.65f);break;
                case Icon.Tv:Box(.12f,.25f,.76f,.51f);L(.34f,.10f,.51f,.24f);L(.68f,.10f,.51f,.24f);L(.30f,.85f,.70f,.85f);break;
                case Icon.Radio:Box(.10f,.30f,.80f,.52f);L(.15f,.27f,.71f,.09f);Dot(.66f,.57f,.22f);L(.23f,.51f,.43f,.51f);L(.23f,.64f,.43f,.64f);break;
                case Icon.Globe:
                    for(int i=0;i<16;i++)
                    {
                        float a=i*Mathf.PI/8,b=(i+1)*Mathf.PI/8;
                        L(.5f+.36f*Mathf.Cos(a),.5f+.36f*Mathf.Sin(a),.5f+.36f*Mathf.Cos(b),.5f+.36f*Mathf.Sin(b));
                        L(.5f+.17f*Mathf.Cos(a),.5f+.36f*Mathf.Sin(a),.5f+.17f*Mathf.Cos(b),.5f+.36f*Mathf.Sin(b));
                    }
                    L(.17f,.50f,.83f,.50f);break;
                case Icon.Photo:
                    Box(.11f,.30f,.78f,.51f);L(.30f,.29f,.38f,.17f);L(.38f,.17f,.63f,.17f);L(.63f,.17f,.72f,.29f);
                    for(int i=0;i<14;i++)
                    {
                        float a=i*Mathf.PI/7,b=(i+1)*Mathf.PI/7;
                        L(.50f+.16f*Mathf.Cos(a),.55f+.16f*Mathf.Sin(a),.50f+.16f*Mathf.Cos(b),.55f+.16f*Mathf.Sin(b));
                    }
                    Dot(.77f,.41f,.082f);break;
                case Icon.Check:L(.19f,.52f,.42f,.74f);L(.42f,.74f,.81f,.29f);break;
                case Icon.Save:L(.24f,.14f,.76f,.14f);L(.76f,.14f,.76f,.86f);L(.76f,.86f,.5f,.67f);L(.50f,.67f,.24f,.86f);L(.24f,.86f,.24f,.14f);break;
                case Icon.Expand:L(.16f,.40f,.16f,.16f);L(.16f,.16f,.40f,.16f);L(.60f,.16f,.84f,.16f);L(.84f,.16f,.84f,.40f);L(.16f,.60f,.16f,.84f);L(.16f,.84f,.40f,.84f);L(.60f,.84f,.84f,.84f);L(.84f,.84f,.84f,.60f);break;
                case Icon.Person:Dot(.5f,.32f,.30f);L(.21f,.80f,.27f,.65f);L(.27f,.65f,.50f,.54f);L(.50f,.54f,.73f,.65f);L(.73f,.65f,.79f,.80f);break;
                case Icon.Comments:L(.15f,.25f,.85f,.25f);L(.85f,.25f,.85f,.68f);L(.85f,.68f,.46f,.68f);L(.46f,.68f,.26f,.83f);L(.26f,.83f,.26f,.68f);L(.26f,.68f,.15f,.68f);L(.15f,.68f,.15f,.25f);break;
                case Icon.Share:L(.22f,.76f,.47f,.49f);L(.47f,.49f,.75f,.49f);L(.75f,.49f,.56f,.28f);L(.75f,.49f,.56f,.68f);break;
                case Icon.Heart:L(.50f,.77f,.18f,.44f);L(.18f,.44f,.24f,.24f);L(.24f,.24f,.50f,.35f);L(.50f,.35f,.76f,.24f);L(.76f,.24f,.82f,.44f);L(.82f,.44f,.50f,.77f);break;
                case Icon.Volume:L(.16f,.42f,.32f,.42f);L(.32f,.42f,.53f,.25f);L(.53f,.25f,.53f,.76f);L(.53f,.76f,.32f,.59f);L(.32f,.59f,.16f,.59f);L(.16f,.59f,.16f,.42f);L(.68f,.35f,.79f,.5f);L(.79f,.5f,.68f,.65f);break;
                case Icon.Search:
                    for(int i=0;i<12;i++)
                    {
                        float a=i*Mathf.PI/6,b=(i+1)*Mathf.PI/6;
                        L(.43f+.25f*Mathf.Cos(a),.43f+.25f*Mathf.Sin(a),.43f+.25f*Mathf.Cos(b),.43f+.25f*Mathf.Sin(b));
                    }
                    L(.61f,.61f,.83f,.83f);break;
                case Icon.Minus:L(.23f,.55f,.77f,.55f);break;
                case Icon.Plus:
                    StrokeLine(new Vector2(.23f,.5f),new Vector2(.77f,.5f),.066f);
                    StrokeLine(new Vector2(.5f,.23f),new Vector2(.5f,.77f),.066f);
                    break;
                case Icon.TabClose:
                    StrokeLine(new Vector2(.26f,.26f),new Vector2(.74f,.74f),.062f);
                    StrokeLine(new Vector2(.74f,.26f),new Vector2(.26f,.74f),.062f);
                    break;
            }
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false,true)
            {
                name="UI glyph "+icon,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear,
                hideFlags=HideFlags.HideAndDontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            return texture;
        }

        bool QuietButton(Rect r,string value,Icon icon,Color ink,Color hover,bool enabled=true,bool selected=false)
        {
            bool over=r.Contains(Event.current.mousePosition);
            if(enabled&&(selected||over))
            {
                bool down=over&&Mouse.current!=null&&Mouse.current.leftButton.isPressed;
                Shape(r,down?Color.Lerp(hover,Night,.22f):hover,3);
            }
            if(!enabled)ink=WithAlpha(ink,ink.a*.38f);
            if(string.IsNullOrEmpty(value))
                Glyph(icon,new Rect(r.center.x-8,r.center.y-8,16,16),ink);
            else
            {
                Glyph(icon,new Rect(r.x+8,r.center.y-8,16,16),ink);
                Text(new Rect(r.x+30,r.y,r.width-32,r.height),value,Face.Sans,14,ink,selected,TextAnchor.MiddleLeft);
            }
            return enabled&&Hit(r);
        }

        void Key(Rect r,string label,Color ink,bool light=false)
        {
            Shape(r,light?new Color(.13f,.18f,.18f,.1f):WithAlpha(Cream,.13f),3);
            Text(r,label,Face.Mono,12,ink,false,TextAnchor.MiddleCenter);
        }

        void DeviceHints(float w,float h,Source source)
        {
            ReadUiSettings();
            var browser=source==Source.Computer?BrowserContent:null;
            if(source==Source.Computer&&!browser)return;
            string[] keys,labels;
            if(!showHints)
            {
                if(QuietButton(new Rect(w-105,17,88,31),browser?browser.exitLabel:"Wyjdź",Icon.Close,Cream,Petrol))game.ExitStation();
                return;
            }
            switch(source)
            {
                case Source.Computer when PcBrowserVisible:
                    keys=new[]{browser.clickKey,browser.scrollKey};
                    labels=new[]{pcPage==PcPage.Search?browser.openResultHint:browser.openItemHint,browser.scrollHint};break;
                case Source.Computer when PcVisiblePage==PcPage.Social:
                    keys=new[]{browser.backKey};
                    labels=new[]{browser.backHint};break;
                case Source.Computer:
                    keys=new[]{browser.clickKey,browser.scrollKey,browser.backKey};
                    labels=new[]{browser.openItemHint,browser.scrollHint,browser.backHint};break;
                case Source.Newspaper: keys=new[]{"← →","LPM","Esc"};labels=new[]{"Strony",newspaperZoom?"Zaznacz fragment":"Otwórz artykuł","Wróć"};break;
                case Source.Radio: keys=new[]{"Scroll","← →","Esc"};labels=new[]{"Strojenie","Częstotliwość","Wyjdź"};break;
                case Source.TV: keys=new[]{"← →","LPM","Esc"};labels=new[]{"Kanały","Zapisz kadr","Wyjdź"};break;
                default: keys=new[]{"Spacja","Esc"};labels=new[]{"Następna wypowiedź","Wyjdź"};break;
            }
            float width=0;
            for(int i=0;i<keys.Length;i++)width+=keys[i].Length*8+23+Style(Face.Sans,13,Cream,false,TextAnchor.MiddleLeft,false).CalcSize(new GUIContent(labels[i])).x;
            var strip=new Rect((w-width-9)*.5f,h-38,width+9,28);
            Shape(strip,WithAlpha(Night,.90f),3);
            float x=strip.x+8;
            for(int i=0;i<keys.Length;i++)
            {
                float keyWidth=keys[i].Length*8+8;
                Key(new Rect(x,strip.y+4,keyWidth,20),keys[i],Cream);
                float measure=Style(Face.Sans,13,Cream,false,TextAnchor.MiddleLeft,false).CalcSize(new GUIContent(labels[i])).x;
                Text(new Rect(x+keyWidth+5,strip.y,measure+3,28),labels[i],Face.Sans,13,Cream,false,TextAnchor.MiddleLeft);
                x+=keyWidth+measure+15;
            }
        }

        void Accessibility(float w,float h)
        {
            ReadUiSettings();
            var r=Center(w,h,455,401);
            Shape(r,Night,5);
            Text(new Rect(r.x+24,r.y+21,390,40),"Dostępność",Face.Serif,29,Cream,true);
            if(QuietButton(new Rect(r.xMax-45,r.y+15,29,30),"",Icon.Close,Cream,Petrol))accessOpen=false;
            float y=r.y+79;
            Vector4 before=new(typeScale,markerStrength,interfaceVolume,showHints?1:0);
            typeScale=Slider7(r,ref y,"Wielkość tekstu treści",typeScale,1,1.25f);
            markerStrength=Slider7(r,ref y,"Widoczność znaczników",markerStrength,0,1);
            float oldVolume=interfaceVolume;
            interfaceVolume=Slider7(r,ref y,"Głośność interfejsu",interfaceVolume,0,1);
            if(!Mathf.Approximately(oldVolume,interfaceVolume))game.audioRig?.UiTick();
            if(QuietButton(new Rect(r.x+23,y+5,r.width-46,34),showHints?"Podpowiedzi włączone":"Podpowiedzi wyłączone",Icon.Bell,Cream,Petrol,true,showHints))
                showHints=!showHints;
            if(QuietButton(new Rect(r.x+23,r.yMax-53,r.width-46,32),"Wróć do pauzy",Icon.Back,Cream,Petrol))accessOpen=false;
            if(before!=new Vector4(typeScale,markerStrength,interfaceVolume,showHints?1:0))
            {
                PlayerPrefs.SetFloat("AYS07.text",typeScale);
                PlayerPrefs.SetFloat("AYS07.markers",markerStrength);
                PlayerPrefs.SetFloat("AYS07.volume",interfaceVolume);
                PlayerPrefs.SetInt("AYS07.hints",showHints?1:0);
            }
        }

        bool accessOpen;
        internal bool CloseAccess()
        {
            if(!accessOpen)return false;
            accessOpen=false;
            return true;
        }
        float Slider7(Rect panel,ref float y,string name,float value,float min,float max)
        {
            Text(new Rect(panel.x+23,y,310,25),name,Face.Sans,16,Cream);
            Text(new Rect(panel.xMax-105,y,82,25),$"{value:P0}",Face.Mono,14,Brass,false,TextAnchor.UpperRight);
            float next=GUI.HorizontalSlider(new Rect(panel.x+23,y+28,panel.width-46,18),value,min,max);
            y+=65;
            return next;
        }

        internal bool CanSeeWorld(Vector3 from,Vector3 to,Transform target=null)
        {
            var line=to-from;
            var distance=line.magnitude;
            if(distance<.03f)return true;
            int count=Physics.RaycastNonAlloc(from,line/distance,visibilityHits,distance-.014f,~0,QueryTriggerInteraction.Ignore);
            if(count==visibilityHits.Length)return false;
            for(int i=0;i<count;i++)
            {
                var hit=visibilityHits[i].collider;
                if(!hit||hit.transform.IsChildOf(game.player.transform)||hit.transform==game.player.transform||
                    (target&&(hit.transform==target||hit.transform.IsChildOf(target))))continue;
                return false;
            }
            return true;
        }

        static Vector2 ScreenPoint(Camera camera,Vector3 world,float w,float h)
        {
            var p=camera.WorldToViewportPoint(world);
            return new Vector2(p.x*w,(1-p.y)*h);
        }

        void Markers(float w,float h)
        {
            if(Event.current.type!=EventType.Repaint||markerStrength<=.001f)return;
            var cam=game.player.eye;
            bool step=markerFrame!=Time.frameCount;
            if(step)markerFrame=Time.frameCount;
            var side=Vector3.ProjectOnPlane(cam.transform.right,Vector3.up).normalized;
            var from=cam.transform.position;
            foreach(var station in game.stations)
            {
                if(!station||!station.markerPoint||station.source==Source.Phone)continue;
                int idx=(int)station.source;
                var point=station.markerPoint.position+Vector3.up*(Mathf.Sin(Time.unscaledTime*2.52f+idx*.73f)*.031f);
                var viewport=cam.WorldToViewportPoint(point);
                float distance=Vector3.Distance(from,point);
                if(viewport.z<=0||viewport.x<-.025f||viewport.x>1.025f||viewport.y<-.025f||viewport.y>1.025f||
                    distance>5.6f||!CanSeeWorld(from,point,station.transform))
                {
                    markerFade[idx]=0;
                    continue;
                }
                float target=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.8f,5.6f,distance));
                target*=game.player.Hovered==station?1:.82f;
                if(step)markerFade[idx]=Mathf.MoveTowards(markerFade[idx],target,Time.unscaledDeltaTime*4.4f);
                var center=ScreenPoint(cam,point,w,h);
                var end=ScreenPoint(cam,point+side*.078f,w,h);
                float width=Mathf.Clamp(Vector2.Distance(center,end),11,23f);
                Color ink=WithAlpha(Cream,markerFade[idx]*markerStrength);
                Glyph(Icon.Arrow,new Rect(center.x-width*.5f,center.y-width*.5f,width,width),ink);
            }
        }
    }
}
