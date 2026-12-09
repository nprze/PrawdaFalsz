using UnityEngine;

[CreateAssetMenu(fileName = "AYSSotialUser", menuName = "Scriptable Objects/AYSSotialUser")]
public class AYSSocialUser : ScriptableObject
{
    public string Name;
    public string ShortDescription;
    public int FollowerCount;
}
