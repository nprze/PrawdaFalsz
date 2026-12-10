using UnityEngine;

// What kind of content a post is; the end-of-round report weighs the time spent on each kind.
public enum PostKind
{
    [InspectorName("Nieoznaczony")] Unclassified,
    [InspectorName("Rzetelny")] Reliable,
    [InspectorName("Dezinformacja")] Disinformation,
    [InspectorName("Clickbait / sensacja")] Clickbait,
    [InspectorName("Opinia / pytanie")] Opinion,
    [InspectorName("Lekka treść")] Fluff
}

[CreateAssetMenu(fileName = "Post", menuName = "Internet/Post")]
public class PostSO : ScriptableObject
{
    // Non-changing data
    [Tooltip("Stable id, filled automatically from the asset GUID.")]
    public string Id;
    public AccountSO Account;
    [TextArea(3, 8)]
    public string text;
    [Tooltip("Relative time shown in the feed, e.g. \"2 godz.\", \"3 dni\"")]
    public string timeAgo;
    public int likes;
    public CommentSO[] Comments = new CommentSO[0];
    [Tooltip("Content kind used by the end-of-round report.")]
    public PostKind Kind;
    [Tooltip("When this post appears in the feed, the TV switches from the ads to the news for TvNewsSeconds.")]
    public bool StartsTvNews;
    public float TvNewsSeconds = 60;

    // Runtime data
    private bool displayComments = false;
    public void SetDisplayComments(bool displayCommentsIn)
    {
        displayComments = displayCommentsIn;
    }
    public bool GetDisplayComments()
    {
        return displayComments;
    }
    private bool visited = false;
    public void SetVisited(bool visitedIn)
    {
        visited = visitedIn;
    }
    public bool GetVisited()
    {
        return visited;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (!string.IsNullOrEmpty(Id)) return;
        string path = UnityEditor.AssetDatabase.GetAssetPath(this);
        if (string.IsNullOrEmpty(path)) return;
        Id = UnityEditor.AssetDatabase.AssetPathToGUID(path);
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}
