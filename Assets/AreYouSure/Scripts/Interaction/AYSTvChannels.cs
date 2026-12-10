using UnityEngine;
using UnityEngine.Video;

namespace AreYouSure
{
    // The films shown on the TV, one per channel. Loaded from Resources/TV/TvChannels.
    [CreateAssetMenu(fileName="TvChannels",menuName="AreYouSure/TV Channels")]
    public sealed class AYSTvChannels : ScriptableObject
    {
        public VideoClip[] channels=new VideoClip[0];
    }
}
