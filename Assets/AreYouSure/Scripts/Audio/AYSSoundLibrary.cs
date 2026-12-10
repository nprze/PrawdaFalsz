using UnityEngine;

namespace AreYouSure
{
    // Recorded sound files used by the game, loaded from Resources/Audio/SoundLibrary.
    [CreateAssetMenu(fileName="SoundLibrary",menuName="AreYouSure/Sound Library")]
    public sealed class AYSSoundLibrary : ScriptableObject
    {
        [Tooltip("Played when a phone notification comes in (a new feed post).")]
        public AudioClip notification;
        [Range(0,1)] public float notificationVolume=.6f;
    }
}
