using UnityEngine;

[CreateAssetMenu(fileName = "Comment", menuName = "Internet/Comment")]
public class CommentSO : ScriptableObject
{
    public AccountSO Account;
    [Tooltip("Post this comment is written under.")]
    public PostSO Post;
    [TextArea(2, 6)]
    public string text;
}
