using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public class AYSPhoneVideos : MonoBehaviour
{
    public VideoPlayer SocialsLogo;

    public RectTransform targetRect;
    public VideoClip videoClip;

    private VideoPlayer player;
    private RenderTexture renderTexture;

    void Start()
    {
        renderTexture = new RenderTexture(1920, 1080, 0);

        RawImage image = targetRect.gameObject.GetComponent<RawImage>();
        if (image == null) image = targetRect.gameObject.AddComponent<RawImage>();

        image.texture = renderTexture;

        player = gameObject.AddComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = renderTexture;
        player.clip = videoClip;

        player.Prepare();
        player.prepareCompleted += p => p.Play();
    }
}
