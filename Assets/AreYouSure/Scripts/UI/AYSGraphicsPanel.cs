using System;
using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        int graphicsPage;
        Vector2 graphicsScroll;
        AYSDisplaySettings.Display displayDraft;
        bool editLight=true;

        void OpenGraphics()
        {
            graphicsPage=1;
            graphicsScroll=Vector2.zero;
            displayDraft=AYSDisplaySettings.Actual;
        }

        void CloseGraphics()
        {
            graphicsPage=0;
            AYSGraphics.Bypass=false;
            AYSGraphics.Save();
        }

        void LateUpdate()
        {
            if(graphicsPage!=0 && game && !game.Paused)CloseGraphics();
        }

        void GraphicsPanel(float w,float h)
        {
            var display=AYSDisplaySettings.Instance;
            if(!display) { CloseGraphics(); return; }
            const float width=398;
            var panel=new Rect(16,54,width,h-70);
            Fill(panel,WithAlpha(Night,.97f));
            Stroke(panel,WithAlpha(Dim,.64f));
            Text(new Rect(33,67,252,40),"Grafika",Face.Serif,29,Cream,true);
            if(Link(new Rect(311,71,86,27),"‹  Pauza",Face.Sans,15,Pale,Petrol,false,true))
            {
                if(display.Pending)display.Revert();
                CloseGraphics();
                return;
            }

            if(Link(new Rect(32,112,119,32),"Styl obrazu",Face.Sans,16,Cream,Petrol,graphicsPage==1,true))
            {
                graphicsPage=1;
                graphicsScroll=Vector2.zero;
            }
            if(Link(new Rect(154,112,124,32),"Wyświetlanie",Face.Sans,16,Cream,Petrol,graphicsPage==2,true))
            {
                graphicsPage=2;
                displayDraft=AYSDisplaySettings.Actual;
            }
            if(Link(new Rect(282,112,116,32),"Sketchbook",Face.Sans,16,Cream,Petrol,graphicsPage==3,true))
            {
                graphicsPage=3;
                graphicsScroll=Vector2.zero;
            }
            Fill(new Rect(32,150,366,1),Dim);

            if(graphicsPage==3)DrawSketchbook(h);
            else if(graphicsPage==2)DrawDisplayOptions(h,display);
            else DrawImageOptions(h);
            if(display.Pending)DrawDisplayConfirmation(w,h,display);
        }

        void DrawImageOptions(float height)
        {
            const float x=34, width=362;
            float y=160;
            int filter=(int)AYSGraphics.Filter;
            Text(new Rect(x,y,width,21),"Filtr",Face.Mono,13,Brass,true); y+=23;
            for(int i=0;i<AYSGraphics.Names.Length;i++)
            {
                var button=new Rect(x+(i%2)*183,y+i/2*32,177,28);
                if(Link(button,AYSGraphics.Names[i],Face.Sans,14,Cream,Petrol,i==filter,true))
                {
                    if(i!=filter)graphicsScroll=Vector2.zero;
                    AYSGraphics.Filter=(AYSFilter)i;
                    AYSGraphics.Bypass=false;
                }
            }
            y+=103;
            if(Link(new Rect(x,y,width,29),AYSGraphics.Bypass?"Pokaż aktualny filtr i pixelizację":"Porównaj z oryginalnym obrazem",Face.Sans,15,Cream,Petrol,AYSGraphics.Bypass,true))
                AYSGraphics.Bypass=!AYSGraphics.Bypass;
            y+=36;
            float row=y;
            AYSGraphics.Pixelation=ToggleOption(x,width,ref row,"Pixelizacja świata",AYSGraphics.Pixelation);
            if(AYSGraphics.Pixelation)
            {
                var heights=AYSGraphics.VirtualHeights;
                int current=Array.IndexOf(heights,AYSGraphics.VirtualHeight);
                int chosen=StepOption(x,width,ref row,"Rozdzielczość świata",heights[current]>0?$"{heights[current]}p":"Natywna",current,heights.Length);
                AYSGraphics.VirtualHeight=heights[chosen];
            }
            y=row+4;
            var view=new Rect(x-3,y,width+5,height-y-65);
            if(AYSGraphics.Filter!=AYSFilter.Off)
            {
                var selected=AYSGraphics.Filter;
                var p=AYSGraphics.Profile(selected);
                float contentHeight=selected switch
                {
                    AYSFilter.TwoTone=>p.twoTone?520:690,
                    AYSFilter.Halftone=>545,
                    AYSFilter.Shadows=>680,
                    _=>380
                };
                graphicsScroll=GUI.BeginScrollView(view,graphicsScroll,new Rect(0,0,width-19,contentHeight));
                DrawFilterOptions(selected,p);
                GUI.EndScrollView();
            }
            float footer=height-61;
            if(AYSGraphics.Filter!=AYSFilter.Off && Link(new Rect(x,footer,179,34),"Resetuj bieżący filtr",Face.Sans,14,Cream,Petrol,false,true))
                AYSGraphics.ResetFilter();
            if(Link(new Rect(x+183,footer,179,34),"Wyłącz efekt",Face.Sans,14,Cream,Petrol,false,true))
            {
                AYSGraphics.Filter=AYSFilter.Off;
                AYSGraphics.Pixelation=false;
                AYSGraphics.Bypass=false;
                AYSGraphics.Save();
            }
        }

        void DrawFilterOptions(AYSFilter filter,AYSFilterProfile p)
        {
            const float x=3, w=333;
            float y=4;
            bool twoTone=filter==AYSFilter.TwoTone;
            bool bands=!(twoTone && p.twoTone);
            p.intensity=SliderOption(x,w,ref y,filter==AYSFilter.Halftone?"Intensywność rastra":"Intensywność ditheringu",p.intensity,0,1,100,"%");
            p.pattern=Mathf.RoundToInt(SliderOption(x,w,ref y,"Wielkość wzoru",p.pattern,1,8,1," px",true));
            if(bands)
            {
                p.levels=Mathf.RoundToInt(SliderOption(x,w,ref y,"Poziomy tonalne",p.levels,2,64,1,"",true));
                p.quantization=SliderOption(x,w,ref y,"Kwantyzacja",p.quantization,0,1,100,"%");
                p.saturation=SliderOption(x,w,ref y,"Saturacja",p.saturation,0,1.5f,100,"%");
                p.monochrome=SliderOption(x,w,ref y,"Monochromatyczność",p.monochrome,0,1,100,"%");
            }
            p.contrast=SliderOption(x,w,ref y,"Kontrast",p.contrast,.5f,1.5f,100,"%");
            if(twoTone)
            {
                p.twoTone=ToggleOption(x,w,ref y,"Paleta dwutonowa",p.twoTone,true);
                p.organicPattern=ToggleOption(x,w,ref y,"Wzór",p.organicPattern,true,"Blue Noise","Bayer");
                DrawPalette(x,w,ref y,p);
            }
            if(filter==AYSFilter.Classic || (twoTone && !p.organicPattern))
            {
                int n=p.bayer==2?0:p.bayer==4?1:2;
                int index=StepOption(x,w,ref y,"Macierz Bayera",$"{p.bayer} × {p.bayer}",n,3,true);
                p.bayer=2<<index;
            }
            if(filter==AYSFilter.Halftone)
            {
                p.dotSize=SliderOption(x,w,ref y,"Średnica punktów",p.dotSize,.35f,1.4f,100,"%");
                p.dotAngle=SliderOption(x,w,ref y,"Kąt rastra",p.dotAngle,0,90,1,"°",true);
                p.sharpDots=ToggleOption(x,w,ref y,"Krawędzie punktów",p.sharpDots,true,"Ostre","Miękkie");
            }
            if(filter==AYSFilter.Shadows)
            {
                p.shadowWeight=SliderOption(x,w,ref y,"Wpływ na cienie",p.shadowWeight,0,1,100,"%");
                p.midWeight=SliderOption(x,w,ref y,"Wpływ na półcienie",p.midWeight,0,1,100,"%");
                p.lightWeight=SliderOption(x,w,ref y,"Wpływ na światła",p.lightWeight,0,1,100,"%");
                p.shadowEnd=SliderOption(x,w,ref y,"Granica cieni",p.shadowEnd,.03f,.57f,100,"%");
                p.midEnd=SliderOption(x,w,ref y,"Granica półcieni",p.midEnd,p.shadowEnd+.05f,.98f,100,"%");
                p.transition=SliderOption(x,w,ref y,"Miękkość przejścia",p.transition,.02f,.30f,100,"%");
            }
        }

        void DrawPalette(float x,float width,ref float y,AYSFilterProfile p)
        {
            Text(new Rect(x,y,width,24),"Paleta",Face.Mono,13,Brass,true); y+=25;
            for(int i=0;i<4;i++)
            {
                if(!Link(new Rect(x+i*83,y,80,27),paletteNames[i],Face.Sans,13,Cream,Petrol,false,true))continue;
                p.dark=paletteDark[i];
                p.light=paletteLight[i];
                AYSGraphics.Changed();
            }
            y+=33;
            Fill(new Rect(x,y+5,23,20),p.dark);
            Fill(new Rect(x+width/2,y+5,23,20),p.light);
            if(Link(new Rect(x+27,y,width/2-29,30),"Ciemny ton",Face.Sans,13,Cream,Petrol,!editLight,true))editLight=false;
            if(Link(new Rect(x+width/2+27,y,width/2-29,30),"Jasny ton",Face.Sans,13,Cream,Petrol,editLight,true))editLight=true;
            y+=32;
            Color color=editLight?p.light:p.dark;
            color.r=SliderOption(x,width,ref y,"Czerwony",color.r,0,1,255,"");
            color.g=SliderOption(x,width,ref y,"Zielony",color.g,0,1,255,"");
            color.b=SliderOption(x,width,ref y,"Niebieski",color.b,0,1,255,"");
            if(editLight)p.light=color; else p.dark=color;
        }

        static readonly string[] paletteNames={"Czerń / biel","Krem","Oliwka","Bursztyn"};
        static readonly Color[] paletteDark={Color.black,new(.13f,.09f,.055f),new(.09f,.13f,.075f),new(.12f,.064f,.028f)};
        static readonly Color[] paletteLight={Color.white,new(.98f,.89f,.72f),new(.85f,.88f,.68f),new(1,.77f,.35f)};

        void DrawDisplayOptions(float height,AYSDisplaySettings display)
        {
            const float x=34,w=362;
            float y=163;
            int mode=Array.IndexOf(AYSDisplaySettings.Modes,displayDraft.mode);
            mode=Mathf.Max(0,mode);
            mode=StepOption(x,w,ref y,"Tryb",AYSDisplaySettings.ModeName(AYSDisplaySettings.Modes[mode]),mode,AYSDisplaySettings.Modes.Length);
            displayDraft.mode=AYSDisplaySettings.Modes[mode];
            var modes=AYSDisplaySettings.Resolutions(displayDraft.mode,new(displayDraft.width,displayDraft.height));
            int index=Array.FindIndex(modes,m=>m.x==displayDraft.width && m.y==displayDraft.height);
            index=index>=0?index:modes.Length-1;
            var size=modes[index];
            index=StepOption(x,w,ref y,"Rozdzielczość",$"{size.x} × {size.y}",index,modes.Length);
            displayDraft.width=modes[index].x;
            displayDraft.height=modes[index].y;
            if(Link(new Rect(x,y,w,33),"Zastosuj tryb i rozdzielczość",Face.Sans,16,Cream,Petrol,false,true) && !display.Pending)
                display.Trial(displayDraft);
            y+=49;
            display.VSync=ToggleOption(x,w,ref y,"VSync",display.VSync);
            int fps=Array.IndexOf(AYSDisplaySettings.Caps,display.Cap);
            fps=StepOption(x,w,ref y,"Limit FPS",display.Cap<0?"Bez limitu":$"{display.Cap} FPS",fps,AYSDisplaySettings.Caps.Length);
            display.Cap=AYSDisplaySettings.Caps[fps];
            if(display.VSync)
            {
                Text(new Rect(x,y+3,w,40),"VSync ustala tempo według odświeżania monitora.",Face.Sans,14,Dim);
                y+=42;
            }
            Text(new Rect(x,y+9,w,61),"W trybie okienkowym maksymalizuj przyciskiem Windows i zmieniaj rozmiar, przeciągając krawędzie.",Face.Sans,15,Dim);
            if(Link(new Rect(x,height-69,w,41),"Przywróć domyślne ustawienia grafiki",Face.Sans,15,Cream,Petrol,false,true))
            {
                if(display.Pending)display.Revert();
                AYSGraphics.ResetAll();
                AYSGraphics.Save();
                display.ResetFrameRate();
                displayDraft=AYSDisplaySettings.Default;
                display.Trial(displayDraft);
            }
        }

        void DrawDisplayConfirmation(float w,float h,AYSDisplaySettings display)
        {
            var area=Center(w,h,420,155);
            Fill(area,Night);
            Stroke(area,Brass);
            Text(new Rect(area.x+19,area.y+16,382,32),"Zachować ustawienia obrazu?",Face.Serif,24,Cream,true);
            string message=display.UsingBorderlessFallback
                ? $"Dostępny jest pełny ekran bez ramek. Powrót za {display.SecondsLeft} s."
                : $"Powrót do poprzedniego trybu za {display.SecondsLeft} s.";
            Text(new Rect(area.x+19,area.y+53,382,47),message,Face.Sans,16,Pale);
            if(Link(new Rect(area.x+19,area.y+106,183,30),"Zachowaj",Face.Sans,16,Cream,Petrol,false,true))display.Confirm();
            if(Link(new Rect(area.x+213,area.y+106,188,30),"Cofnij  ·  Esc",Face.Sans,16,Cream,Petrol,false,true))
            {
                display.Revert();
                displayDraft=AYSDisplaySettings.Actual;
            }
        }

        float SliderOption(float x,float w,ref float y,string label,float value,float min,float max,int unit,string suffix,bool discrete=false)
        {
            Text(new Rect(x,y,w-78,21),label,Face.Sans,15,Cream);
            Text(new Rect(x+w-85,y,85,21),$"{Mathf.RoundToInt(value*unit)}{suffix}",Face.Mono,13,Brass,false,TextAnchor.UpperRight);
            float next=GUI.HorizontalSlider(new Rect(x,y+22,w,18),value,min,max);
            if(discrete)next=Mathf.Round(next);
            y+=44;
            if(!Mathf.Approximately(value,next))AYSGraphics.Changed();
            return next;
        }

        bool ToggleOption(float x,float w,ref float y,string label,bool value,bool profile=false,string yes="Wł.",string no="Wył.")
        {
            Text(new Rect(x,y+4,w-133,23),label,Face.Sans,15,Cream);
            if(Link(new Rect(x+w-133,y,133,26),value?yes:no,Face.Sans,14,Cream,Petrol,value,true))
            {
                value=!value;
                if(profile)AYSGraphics.Changed();
            }
            y+=33;
            return value;
        }

        int StepOption(float x,float w,ref float y,string label,string value,int index,int count,bool profile=false)
        {
            Text(new Rect(x,y,w,20),label,Face.Sans,14,Cream);
            var line=new Rect(x,y+20,w,26);
            Fill(line,WithAlpha(Petrol,.45f));
            Text(line,value,Face.Sans,14,Pale,false,TextAnchor.MiddleCenter);
            int next=index;
            if(count>1)
            {
                if(Link(new Rect(x,y+20,39,26),"‹",Face.Sans,20,Cream,Petrol,false,true))next=(index+count-1)%count;
                if(Link(new Rect(x+w-39,y+20,39,26),"›",Face.Sans,20,Cream,Petrol,false,true))next=(index+1)%count;
            }
            if(profile && next!=index)AYSGraphics.Changed();
            y+=53;
            return next;
        }
    }
}
