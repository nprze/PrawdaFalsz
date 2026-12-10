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

        [Header("Radio")]
        [Tooltip("Played while the radio is tuned between stations.")]
        public AudioClip radioNoise;
        [Range(0,1)] public float radioNoiseVolume=.45f;
        [Tooltip("Stations that only play sound, on AYSGame.MusicFrequencies.")]
        public AudioClip birdStation,musicStation;
        [Tooltip("Sound of the story stations, one per AYSGame.Frequencies entry.")]
        public AudioClip[] storyStations=new AudioClip[0];
        [Range(0,1)] public float stationVolume=.8f;
        [Tooltip("The broadcast on AYSGame.BroadcastFrequency, played part after part once the announcing post is in the feed.")]
        public AudioClip[] broadcast=new AudioClip[0];
        [Tooltip("What is said in each part of the broadcast, shown while it plays.")]
        [TextArea(3,10)] public string[] broadcastTranscript=new string[0];
        public PostSO broadcastAnnouncement;
    }
}
