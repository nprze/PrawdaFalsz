using UnityEngine;

[CreateAssetMenu(fileName = "Comment", menuName = "Internet/Comment")]
public class CommentSO : ScriptableObject
{
    public AccountSO Account;
    [TextArea(2, 6)]
    public string text;
}
