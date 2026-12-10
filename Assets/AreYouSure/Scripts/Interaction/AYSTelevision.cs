using UnityEngine;
using UnityEngine.Video;

namespace AreYouSure
{
    // Plays the TV while it is in use (also behind the raised phone), with sound, onto a texture drawn
    // by the HUD and on the TV screen in the room.
    // Every channel loops through the ads until ShowNews puts a news film on it; ShowAds switches it back.
    public sealed class AYSTelevision : MonoBehaviour
    {
        AYSGame game;
        AYSStation station;
        AYSTvChannels content;
        VideoPlayer player;
        AudioSource sound;
        RenderTexture picture;
        int[] newsOnChannel=new int[0];  // -1 = ads
        int[] adOnChannel=new int[0];    // which ad each channel is at
        int playing=-1;
        VideoClip playingClip;

        public int ChannelCount => newsOnChannel.Length;
        public Texture Picture => playing>=0 && player.isPrepared ? picture : null;
        public int NewsCount => content ? content.news.Length : 0;
        public bool IsNews(VideoClip clip) => content && clip && System.Array.IndexOf(content.news,clip)>=0;

        internal bool TryGetPlayingFilm(out int channel,out VideoClip clip)
        {
            channel=playing;
            clip=null;
            if(playing<0 || !player || !player.isPrepared || !player.isPlaying || player.frame<0)return false;
            clip=player.clip;
            return clip;
        }

        // The news film shown on a channel, or -1 when it plays ads.
        public int NewsOn(int channel) => channel>=0 && channel<newsOnChannel.Length ? newsOnChannel[channel] : -1;

        // Puts news film `news` (index in TvChannels.news) on a channel. It loops until ShowAds is called.
        public void ShowNews(int channel,int news)
        {
            if(channel<0 || channel>=newsOnChannel.Length || !content || news<0 || news>=content.news.Length)return;
            newsOnChannel[channel]=news;
        }

        // Switches a channel back to the ads.
        public void ShowAds(int channel)
        {
            if(channel>=0 && channel<newsOnChannel.Length)newsOnChannel[channel]=-1;
        }

        public void ShowAdsOnAllChannels()
        {
            for(int i=0;i<newsOnChannel.Length;i++)newsOnChannel[i]=-1;
            newsLeft=0;
        }

        // Every channel shows the news (channel 1 the first film, channel 2 the second) for the given
        // number of seconds of play, then goes back to the ads. Time does not run while the game is paused.
        public void ShowNewsFor(float seconds)
        {
            if(!content || content.news.Length==0)return;
            for(int i=0;i<newsOnChannel.Length;i++)ShowNews(i,i%content.news.Length);
            newsLeft=seconds;
        }
        float newsLeft;

        public void Init(AYSGame owner,AYSStation tv)
        {
            game=owner;
            station=tv;
            FrameScreen();
            content=Resources.Load<AYSTvChannels>("TV/TvChannels");
            int channels=content?Mathf.Max(1,content.channelCount):0;
            newsOnChannel=new int[channels];
            adOnChannel=new int[channels];
            for(int i=0;i<channels;i++)
            {
                newsOnChannel[i]=-1;
                adOnChannel[i]=content.ads.Length>0 ? i%content.ads.Length : 0;
            }
            picture=new RenderTexture(1280,720,0) {name="TV picture"};
            sound=gameObject.AddComponent<AudioSource>();
            sound.playOnAwake=false;
            sound.spatialBlend=0;
            if(owner.audioRig)sound.outputAudioMixerGroup=owner.audioRig.devicesBus;
            player=gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake=false;
            player.renderMode=VideoRenderMode.RenderTexture;
            player.targetTexture=picture;
            player.aspectRatio=VideoAspectRatio.FitInside;
            player.audioOutputMode=VideoAudioOutputMode.AudioSource;
            player.SetTargetAudioSource(0,sound);
            player.loopPointReached+=FilmEnded;
            still=new RenderTexture(640,360,0) {name="TV still"};
            stillPlayer=gameObject.AddComponent<VideoPlayer>();
            stillPlayer.playOnAwake=false;
            stillPlayer.isLooping=false;
            stillPlayer.renderMode=VideoRenderMode.RenderTexture;
            stillPlayer.targetTexture=still;
            stillPlayer.aspectRatio=VideoAspectRatio.FitInside;
            stillPlayer.audioOutputMode=VideoAudioOutputMode.None;
            stillPlayer.sendFrameReadyEvents=true;
            stillPlayer.prepareCompleted+=StillPrepared;
            stillPlayer.frameReady+=StillFrameReady;
        }

        // While nobody watches, the screen in the room shows one frame of what the selected channel plays:
        // a frame of the news while they are on, a frame of the ads otherwise.
        RenderTexture still;
        VideoPlayer stillPlayer;
        VideoClip stillClip;
        bool stillReady;
        const float StillAt=2;   // seconds into the film, past any black opening frames

        void ShowStill(VideoClip clip)
        {
            if(clip!=stillClip)
            {
                stillClip=clip;
                stillReady=false;
                stillPlayer.Stop();
                stillPlayer.clip=clip;
                stillPlayer.Prepare();
            }
            if(stillReady)station.ShowPicture(still);
        }

        void StillPrepared(VideoPlayer source)
        {
            source.time=Mathf.Min(StillAt,(float)source.clip.length*.3f);
            source.Play();
        }

        void StillFrameReady(VideoPlayer source,long frame)
        {
            if(stillReady || source.time<Mathf.Min(StillAt,(float)source.clip.length*.3f)-.2f)return;
            source.Pause();
            stillReady=true;
        }

        // While watching, the camera looks straight at the middle of the screen and zooms in,
        // so the picture fills most of the view (about 60% of the width).
        const float WatchingFieldOfView=30;
        void FrameScreen()
        {
            var display=station.ScreenRenderer;
            if(!display && GameObject.Find("TV_Screen") is GameObject original)original.TryGetComponent(out display);
            if(!display||!station.lookAt)return;
            station.lookAt.position=display.bounds.center;
            station.fieldOfView=WatchingFieldOfView;
        }

        VideoClip ClipFor(int channel)
        {
            int news=newsOnChannel[channel];
            if(news>=0)return content.news[news];
            return content.ads.Length>0 ? content.ads[adOnChannel[channel]%content.ads.Length] : null;
        }

        // The next ad starts when one ends; a single ad or a news film simply loops.
        void FilmEnded(VideoPlayer source)
        {
            if(playing<0 || newsOnChannel[playing]>=0 || content.ads.Length<2)return;
            adOnChannel[playing]=(adOnChannel[playing]+1)%content.ads.Length;
            playingClip=null;
        }

        void Update()
        {
            if(newsLeft>0 && !game.Paused)
            {
                newsLeft-=Time.unscaledDeltaTime;
                if(newsLeft<=0)ShowAdsOnAllChannels();
            }
            if(!station||newsOnChannel.Length==0)return;
            bool watching=game.Station==station||game.BehindPhone==station;
            int channel=Mathf.Clamp(game.LastChannel(Source.TV),0,newsOnChannel.Length-1);
            var clip=ClipFor(channel);
            if(!watching)
            {
                if(playing>=0)player.Stop();
                playing=-1;
                playingClip=null;
                if(clip)ShowStill(clip);
                return;
            }
            if(!clip)return;
            if(channel!=playing || clip!=playingClip)
            {
                player.clip=clip;
                player.isLooping=newsOnChannel[channel]>=0 || content.ads.Length<2;
                player.EnableAudioTrack(0,true);
                player.Play();
                playing=channel;
                playingClip=clip;
            }
            if(game.Paused&&player.isPlaying)player.Pause();
            else if(!game.Paused&&!player.isPlaying)player.Play();
            station.ShowPicture(picture);
        }

        [ContextMenu("Test: wiadomości 1 na kanale 1")] void TestNews1() => ShowNews(0,0);
        [ContextMenu("Test: wiadomości 2 na kanale 2")] void TestNews2() => ShowNews(1,1);
        [ContextMenu("Test: reklamy na wszystkich kanałach")] void TestAds() => ShowAdsOnAllChannels();
        [ContextMenu("Test: wiadomości przez minutę")] void TestNewsMinute() => ShowNewsFor(60);

        void OnDestroy()
        {
            if(player){
                player.loopPointReached-=FilmEnded;
                player.Stop();
                player.targetTexture=null;
            }
            if(stillPlayer){
                stillPlayer.prepareCompleted-=StillPrepared;
                stillPlayer.frameReady-=StillFrameReady;
                stillPlayer.Stop();
                stillPlayer.targetTexture=null;
            }
            if(still){still.Release();Destroy(still);}
            if(picture)picture.Release();
            if(picture)Destroy(picture);
        }
    }
}
