using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        enum PhonePage { Lock, Home, Notifications, Sms, Feed, Profile, Incoming, Comments }
        enum PcPage { Desktop, Results, Article, Document, Search, SearchPlaceholder, ResearchArchive, WeatherReport, WikiArticle, NewsArticle, Social, NewsIndex, AtlasIndex, AtlasArticle }
        PhonePage phonePage;
        AYSStation deviceOpen;
        Vector2 readerScroll;
        ref Vector2 ActiveReadingScroll
        {
            get
            {
                if(game.Station&&game.Station.source==Source.Computer&&ActivePcTab is { } tab)return ref tab.readerScroll;
                return ref readerScroll;
            }
        }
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
            phonePage=PhonePage.Lock;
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

        // The phone keeps its own view state, so raising it over another device leaves that device's view intact.
        bool phoneViewOpen;
        Story enlargedBehindPhone;
        void SyncPhoneView()
        {
            if(game.PhoneOpen==phoneViewOpen)return;
            phoneViewOpen=game.PhoneOpen;
            if(phoneViewOpen)
            {
                enlargedBehindPhone=enlargedStory;
                enlargedStory=null;
                phonePage=PhonePage.Lock;
                pageChange=Time.unscaledTime;
            }
            else
            {
                enlargedStory=enlargedBehindPhone;
                enlargedBehindPhone=null;
            }
        }

        // The device in use stays on screen under the raised phone, but it ignores the mouse and keyboard.
        void DeviceBehindPhone(float w,float h)
        {
            var input=Event.current;
            var eventType=input.type;
            bool block=eventType!=EventType.Layout&&eventType!=EventType.Repaint;
            var phoneStory=enlargedStory;
            enlargedStory=enlargedBehindPhone;
            if(block)input.type=EventType.Ignore;
            try { game.AsBehindPhone(()=>ShowDevice(w,h)); }
            finally
            {
                if(block)input.type=eventType;
                enlargedBehindPhone=enlargedStory;
                enlargedStory=phoneStory;
            }
        }

        internal bool DeviceBack()
        {
            if(!game.Station||deviceOpen!=game.Station&&!game.PhoneOpen)return false;
            if(enlargedStory!=null) { enlargedStory=null; ChangedView(); return true; }
            switch(game.Station.source)
            {
                case Source.Phone:
                    if(phonePage==PhonePage.Lock)return false;
                    GoPhone(phonePage==PhonePage.Profile||phonePage==PhonePage.Comments?PhonePage.Feed:
                        phonePage==PhonePage.Home?PhonePage.Lock:PhonePage.Home);
                    return true;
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
            if(deviceOpen!=station&&!game.PhoneOpen)ResetView(station);
            if(enlargedStory!=null)
            {
                PhotoDetail(w,h);
                return;
            }
            var story=game.Current;
            switch(station.source)
            {
                case Source.Phone: Phone(w,h,story); break;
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
            if(resetReaderScroll)ActiveReadingScroll=Vector2.zero;
            game.audioRig?.UiTick();
        }

        void StageEntrance(Rect r)
        {
            float visibility=1-Mathf.SmoothStep(0,1,(Time.unscaledTime-pageChange)/.15f);
            if(visibility>.001f)Fill(r,WithAlpha(Night,.16f*visibility));
        }

        void ReadFragment(Rect r,Story story,int index,Face face,Color color,Color mark)
        {
            if(story==null || index<0 || index>=story.fragments.Length)return;
            bool saved=game.Round.Contains(game.Station.source,story,index);
            bool above=r.Contains(Event.current.mousePosition);
            if(saved||above)
                Fill(new Rect(r.x,r.y+2,r.width,r.height-4),WithAlpha(mark,saved?.7f:.34f));
            int font=ReaderSize(16);
            Text(new Rect(r.x+5,r.y+3,r.width-31,r.height-4),story.fragments[index].text,face,font,color);
            if(saved||above)Glyph(saved?Icon.Check:Icon.Save,new Rect(r.xMax-23,r.y+5,16,16),color);
            if(Hit(r))game.SaveFragment(index);
        }

        void Reader(Rect viewport,Story story,Face face,Color text,Color wash,Color rule,bool showTitle=false)
        {
            if(story==null)return;
            float width=viewport.width-16, total=showTitle?Height(story.title,width-10,face,ReaderSize(22),true)+17:4;
            foreach(var part in story.fragments)
                total+=part.Visual&&game.quarry?width*.52f+Height(part.text,width-17,face,ReaderSize(13))+32:
                    Height(part.text,width-34,face,ReaderSize(16))+20;
            ref var scroll=ref ActiveReadingScroll;
            scroll=GUI.BeginScrollView(viewport,scroll,new Rect(0,0,width,Mathf.Max(total+8,viewport.height-2)));
            float y=4;
            if(showTitle)
            {
                float height=Height(story.title,width-10,face,ReaderSize(22),true);
                Text(new Rect(4,y,width-8,height),story.title,face,ReaderSize(22),text,true);
                y+=height+11;
            }
            for(int i=0;i<story.fragments.Length;i++)
            {
                var part=story.fragments[i];
                if(part.Visual&&game.quarry)
                {
                    var photo=new Rect(5,y,width-10,width*.49f);
                    Photo(photo,story,i,text);
                    y+=photo.height+5;
                    float caption=Height(part.text,width-14,face,ReaderSize(13));
                    Text(new Rect(6,y,width-14,caption),part.text,face,ReaderSize(13),text);
                    y+=caption+15;
                    continue;
                }
                float block=Height(part.text,width-34,face,ReaderSize(16))+11;
                ReadFragment(new Rect(2,y,width-4,block),story,i,face,text,wash);
                y+=block+9;
                Fill(new Rect(6,y-5,width-12,1),rule);
            }
            GUI.EndScrollView();
        }

        static int VisualPart(Story story)=>story==null?-1:Array.FindIndex(story.fragments,f=>f.Visual);

        void Photo(Rect art,Story story,int index,Color ink)
        {
            GUI.DrawTexture(art,game.quarry,ScaleMode.ScaleAndCrop);
            if(game.Round.Contains(game.Station.source,story,index))CropMarks(art,new Color(.99f,.87f,.52f));
            if(Hit(art))
            {
                photographed=index;
                enlargedStory=story;
                ChangedView();
            }
            var control=new Rect(art.xMax-37,art.yMax-34,31,28);
            Fill(control,WithAlpha(Night,.83f));
            Glyph(Icon.Expand,new Rect(control.x+7,control.y+5,18,18),Cream);
        }

        void PhotoDetail(float w,float h)
        {
            var story=enlargedStory;
            if(story==null||!game.quarry)return;
            var area=Center(w,h,Mathf.Min(900,w-120),h-86);
            Fill(new Rect(0,0,w,h),WithAlpha(Night,.69f));
            Fill(area,Night);
            Text(new Rect(area.x+18,area.y+11,area.width-142,29),"Załącznik • "+story.source,Face.Sans,16,Cream,true);
            if(QuietButton(new Rect(area.xMax-105,area.y+8,88,31),"Zamknij",Icon.Close,Cream,Petrol))DeviceBack();
            if(enlargedStory==null)return;
            var photo=new Rect(area.x+18,area.y+47,area.width-36,area.height-154);
            GUI.DrawTexture(photo,game.quarry,ScaleMode.ScaleToFit);
            bool saved=game.Round.Contains(game.Station.source,story,photographed);
            if(saved)CropMarks(photo,Brass);
            Text(new Rect(photo.x,photo.yMax+8,photo.width,38),story.fragments[photographed].text,Face.Sans,ReaderSize(15),Pale);
            if(QuietButton(new Rect(photo.x,area.yMax-46,218,35),saved?"Usuń zapisany kadr":"Zapisz kadr",saved?Icon.Check:Icon.Save,Cream,Petrol))
                game.SaveFragment(photographed);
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
