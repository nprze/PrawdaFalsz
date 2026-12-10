using UnityEngine;
using UnityEngine.Video;

namespace AreYouSure
{
    // What the TV can show. Loaded from Resources/TV/TvChannels.
    // By default every channel loops the ads; a channel can be switched to one of the news films and back.
    [CreateAssetMenu(fileName="TvChannels",menuName="AreYouSure/TV Channels")]
    public sealed class AYSTvChannels : ScriptableObject
    {
        [Min(1)] public int channelCount=2;
        [Tooltip("Played one after another, in a loop, on every channel that is not showing news.")]
        public VideoClip[] ads=new VideoClip[0];
        [Tooltip("News films. A channel shows one of them only after AYSTelevision.ShowNews is called.")]
        public VideoClip[] news=new VideoClip[0];
    }
}
