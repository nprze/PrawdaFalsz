using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        enum PhonePage { Lock, Home, Notifications, Sms, Incoming, TowerStack }
        enum PcPage { Desktop, Search, SearchPlaceholder, ResearchArchive, WeatherReport, WikiArticle, NewsArticle, Social, NewsIndex, AtlasIndex, AtlasArticle }
        AYSStation deviceOpen;
        Vector2 readerScroll;
        int fragment, photographed=-1;
        float pageChange;
        bool newspaperZoom;
        Story enlargedStory;
        public AYSStage05Atmosphere atmosphere;
        internal int WindowSpeaker=>game && game.Station && game.Station.source==Source.Window && !game.player.Busy ? fragment%2 : -1;
        internal int WindowLine=>fragment;

        void ResetView(AYSStation station)
        {
            deviceOpen=station;
            ResetPcBrowser();
            pcSocialOpen=false;
            newspaperZoom=false;
            enlargedStory=null;
            photographed=-1;
            readerScroll=Vector2.zero;
            fragment=0;
            ResetBroadcast();
            pageChange=Time.unscaledTime;
        }

        internal bool DeviceBack()
        {
            if(!game.Station||deviceOpen!=game.Station)return false;
            if(enlargedStory!=null) { enlargedStory=null; ChangedView(); return true; }
            switch(game.Station.source)
            {
                case Source.Computer:
                    if(pcSocialOpen)
                    {
                        SetPcSocialOpen(false);
                        return true;
                    }
                    if(PcDesktopVisible)return false;
                    if(pcPage==PcPage.Search)return true;
                    if(!PcHistory(-1))GoPc(PcPage.Desktop,game.Channel);
                    return true;
                case Source.Newspaper:
                    if(!newspaperZoom)return false;
                    SetNewspaperZoom(false);
                    return true;
                default: return false;
            }
        }

        void ShowDevice(float w,float h)
        {
            var station=game.Station;
            if(deviceOpen!=station)ResetView(station);
            if(enlargedStory!=null)
            {
                Fill(new Rect(0,0,w,h),WithAlpha(Night,.69f));
                PhotoDetail(Center(w,h,Mathf.Min(900,w-120),h-86),station.source);
                return;
            }
            var story=game.Current;
            switch(station.source)
            {
                case Source.Computer: Computer(w,h); break;
                case Source.Newspaper: Newspaper(w,h,story); break;
                case Source.Radio: Radio(w,h,story); break;
                case Source.TV: Television(w,h,story); break;
                case Source.Window: Window(w,h,story); break;
            }
            DeviceHints(w,h,station.source);
        }

        void ChangedView(bool resetReaderScroll=true)
        {
            pageChange=Time.unscaledTime;
            if(resetReaderScroll)readerScroll=Vector2.zero;
            game.audioRig?.UiTick();
        }

        void StageEntrance(Rect r)
        {
            float visibility=1-Mathf.SmoothStep(0,1,(Time.unscaledTime-pageChange)/.15f);
            if(visibility>.001f)Fill(r,WithAlpha(Night,.16f*visibility));
        }

        void ReadFragment(Rect r,Story story,int index,Face face,Color color,Color mark,Source source)
        {
            if(story==null || index<0 || index>=story.fragments.Length)return;
            bool saved=game.Round.Contains(source,story,index);
            bool above=r.Contains(Event.current.mousePosition);
            if(saved||above)
                Fill(new Rect(r.x,r.y+2,r.width,r.height-4),WithAlpha(mark,saved?.7f:.34f));
            int font=ReaderSize(16);
            Text(new Rect(r.x+5,r.y+3,r.width-31,r.height-4),story.fragments[index].text,face,font,color);
            if(saved||above)Glyph(saved?Icon.Check:Icon.Save,new Rect(r.xMax-23,r.y+5,16,16),color);
            if(Hit(r))game.SaveFragment(index,source,story);
        }

        void Reader(Rect viewport,Story story,Face face,Color text,Color wash,Color rule,Source source)
        {
            if(story==null)return;
            ref Vector2 scroll=ref (source==Source.Phone?ref phoneScroll:ref readerScroll);
            float width=viewport.width-16,total=4;
            foreach(var part in story.fragments)
                total+=part.Visual&&game.quarry?width*.52f+Height(part.text,width-17,face,ReaderSize(13))+32:
                    Height(part.text,width-34,face,ReaderSize(16))+20;
            scroll=GUI.BeginScrollView(viewport,scroll,new Rect(0,0,width,Mathf.Max(total+8,viewport.height-2)));
            float y=4;
            for(int i=0;i<story.fragments.Length;i++)
            {
                var part=story.fragments[i];
                if(part.Visual&&game.quarry)
                {
                    var photo=new Rect(5,y,width-10,width*.49f);
                    Photo(photo,story,i,text,source);
                    y+=photo.height+5;
                    float caption=Height(part.text,width-14,face,ReaderSize(13));
                    Text(new Rect(6,y,width-14,caption),part.text,face,ReaderSize(13),text);
                    y+=caption+15;
                    continue;
                }
                float block=Height(part.text,width-34,face,ReaderSize(16))+11;
                ReadFragment(new Rect(2,y,width-4,block),story,i,face,text,wash,source);
                y+=block+9;
                Fill(new Rect(6,y-5,width-12,1),rule);
            }
            GUI.EndScrollView();
        }

        static int VisualPart(Story story)=>story==null?-1:Array.FindIndex(story.fragments,f=>f.Visual);

        void Photo(Rect art,Story story,int index,Color ink,Source source)
        {
            GUI.DrawTexture(art,game.quarry,ScaleMode.ScaleAndCrop);
            if(game.Round.Contains(source,story,index))CropMarks(art,new Color(.99f,.87f,.52f));
            if(Hit(art))
            {
                if(source==Source.Phone)
                {
                    phonePhotoIndex=index;
                    phonePhotoStory=story;
                    game.audioRig?.UiTick();
                }
                else
                {
                    photographed=index;
                    enlargedStory=story;
                    ChangedView();
                }
            }
            var control=new Rect(art.xMax-37,art.yMax-34,31,28);
            Fill(control,WithAlpha(Night,.83f));
            Glyph(Icon.Expand,new Rect(control.x+7,control.y+5,18,18),Cream);
        }

        void PhotoDetail(Rect area,Source source)
        {
            bool onPhone=source==Source.Phone;
            var story=onPhone?phonePhotoStory:enlargedStory;
            int index=onPhone?phonePhotoIndex:photographed;
            if(story==null||!game.quarry)return;

            Shape(area,Night,onPhone?10:0);
            Text(new Rect(area.x+18,area.y+11,area.width-142,29),"Załącznik • "+story.source,Face.Sans,16,Cream,true);
            if(QuietButton(new Rect(area.xMax-105,area.y+8,88,31),"Zamknij",Icon.Close,Cream,Petrol))
            {
                if(onPhone)PhoneBack();
                else DeviceBack();
                return;
            }
            var photo=new Rect(area.x+18,area.y+47,area.width-36,area.height-154);
            GUI.DrawTexture(photo,game.quarry,ScaleMode.ScaleToFit);
            bool saved=game.Round.Contains(source,story,index);
            if(saved)CropMarks(photo,Brass);
            Text(new Rect(photo.x,photo.yMax+8,photo.width,54),story.fragments[index].text,Face.Sans,ReaderSize(15),Pale);
            if(QuietButton(new Rect(photo.x,area.yMax-46,218,35),saved?"Usuń zapisany kadr":"Zapisz kadr",saved?Icon.Check:Icon.Save,Cream,Petrol))
                game.SaveFragment(index,source,story);
        }

        static void CropMarks(Rect r,Color color)
        {
            const float size=15, line=2;
            foreach(var side in new[]{-1,1})
            foreach(var vertical in new[]{-1,1})
            {
                float x=side<0?r.x:r.xMax-size, y=vertical<0?r.y:r.yMax-size;
                Fill(new Rect(x,vertical<0?y:y+size-line,size,line),color);
                Fill(new Rect(side<0?x:x+size-line,y,line,size),color);
            }
        }

        static (string publisher,string author) Byline(Story story)
        {
            if(story?.source==null)return ("",""); 
            int split=story.source.IndexOf(" / ",StringComparison.Ordinal);
            return split<0?(story.source,""):(story.source[..split],story.source[(split+3)..]);
        }
    }
}
