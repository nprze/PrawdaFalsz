using UnityEngine;

[CreateAssetMenu(fileName = "AYSSocialComment", menuName = "Scriptable Objects/AYSSocialComment")]
public class AYSSocialComment : ScriptableObject
{
    public string Comment;
    public int Likes;
    public AYSSocialPost RelatedPost;
    public AYSSocialUser Creator;
}
