using UnityEngine;
using UnityEngine.Video;

namespace AreYouSure
{
    // Plays the film of the selected TV channel while the TV is in use (also behind the raised phone),
    // with its sound, looped, onto a texture drawn by the HUD and on the TV screen in the room.
    public sealed class AYSTelevision : MonoBehaviour
    {
        AYSGame game;
        AYSStation station;
        VideoClip[] clips=new VideoClip[0];
        VideoPlayer player;
        AudioSource sound;
        RenderTexture picture;
        int playing=-1;

        public int ChannelCount => clips.Length;
        public Texture Picture => playing>=0 && player.isPrepared ? picture : null;

        internal bool TryGetPlayingFilm(out int channel,out VideoClip clip)
        {
            channel=playing;
            clip=null;
            if(playing<0 || !player || !player.isPrepared || !player.isPlaying || player.frame<0)return false;
            clip=player.clip;
            return clip;
        }

        public void Init(AYSGame owner,AYSStation tv)
        {
            game=owner;
            station=tv;
            FrameScreen();
            var list=Resources.Load<AYSTvChannels>("TV/TvChannels");
            if(list)clips=list.channels;
            picture=new RenderTexture(1280,720,0) {name="TV picture"};
            sound=gameObject.AddComponent<AudioSource>();
            sound.playOnAwake=false;
            sound.spatialBlend=0;
            player=gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake=false;
            player.isLooping=true;
            player.renderMode=VideoRenderMode.RenderTexture;
            player.targetTexture=picture;
            player.aspectRatio=VideoAspectRatio.FitInside;
            player.audioOutputMode=VideoAudioOutputMode.AudioSource;
            player.SetTargetAudioSource(0,sound);
        }

        // While watching, the camera looks straight at the middle of the screen and zooms in,
        // so the picture fills most of the view (about 60% of the width).
        const float WatchingFieldOfView=30;
        void FrameScreen()
        {
            var screen=GameObject.Find("TV_Screen");
            if(!screen||!screen.TryGetComponent(out Renderer display)||!station.lookAt)return;
            station.lookAt.position=display.bounds.center;
            station.fieldOfView=WatchingFieldOfView;
        }

        void Update()
        {
            if(!station||clips.Length==0)return;
            bool watching=game.Station==station||game.BehindPhone==station;
            if(!watching)
            {
                if(playing>=0)player.Stop();
                playing=-1;
                return;
            }
            int channel=Mathf.Clamp(game.LastChannel(Source.TV),0,clips.Length-1);
            if(channel!=playing)
            {
                player.clip=clips[channel];
                player.EnableAudioTrack(0,true);
                player.Play();
                playing=channel;
            }
            if(game.Paused&&player.isPlaying)player.Pause();
            else if(!game.Paused&&!player.isPlaying)player.Play();
            station.ShowPicture(picture);
        }

        void OnDestroy()
        {
            if(picture)picture.Release();
            if(picture)Destroy(picture);
        }
    }
}
