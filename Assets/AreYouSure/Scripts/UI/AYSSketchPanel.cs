using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        void DrawSketchbook(float height)
        {
            var settings=AYSSketchSettings.Current;
            float y=7;
            string before=JsonUtility.ToJson(settings);
            graphicsScroll=GUI.BeginScrollView(new Rect(32,159,365,height-228),graphicsScroll,new Rect(0,0,347,681));
            settings.paint=SliderOption(6,333,ref y,"Stylizacja malarska",settings.paint,0,1.25f,100,"%");
            settings.ink=SliderOption(6,333,ref y,"Intensywność grafitu",settings.ink,0,.75f,100,"%");
            settings.width=SliderOption(6,333,ref y,"Grubość konturu",settings.width,.6f,1.9f,100,"%");
            settings.grain=SliderOption(6,333,ref y,"Ziarno powierzchni",settings.grain,0,1,100,"%");
            settings.contrast=SliderOption(6,333,ref y,"Kontrast faktury",settings.contrast,0,1,100,"%");
            settings.tones=SliderOption(6,333,ref y,"Uproszczenie półcieni",settings.tones,0,1,100,"%");
            settings.saturation=SliderOption(6,333,ref y,"Saturacja pigmentu",settings.saturation,0,1.35f,100,"%");
            settings.focus=SliderOption(6,333,ref y,"Rozmycie tła interakcji",settings.focus,0,1,100,"%");
            if(AYSGraphics.Filter!=AYSFilter.Off)
            {
                var filter=AYSGraphics.Profile(AYSGraphics.Filter);
                float intensity=SliderOption(6,333,ref y,"Intensywność ditheringu",filter.intensity,0,1,100,"%");
                if(!Mathf.Approximately(intensity,filter.intensity)){filter.intensity=intensity;AYSGraphics.Changed();}
            }
            GUI.EndScrollView();
            if(before!=JsonUtility.ToJson(settings))
            {
                game.style.Apply(0);
                settings.Save();
            }
            if(Link(new Rect(34,height-62,362,34),"Ustawienia domyślne Sketchbook",Face.Sans,15,Cream,Petrol,false,true))
            {
                AYSSketchSettings.RestoreDefaults();
                AYSSketchSettings.Current.Save();
                game.style.Apply(0);
            }
        }
    }
}
