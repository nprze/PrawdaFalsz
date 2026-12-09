using UnityEngine;

[CreateAssetMenu(fileName = "AYSSotialPost", menuName = "Scriptable Objects/AYSSotialPost")]
public class AYSSocialPost : ScriptableObject
{
        public string Content;
        public int LikesNumber;
        public AYSSocialUser Creator;
}
