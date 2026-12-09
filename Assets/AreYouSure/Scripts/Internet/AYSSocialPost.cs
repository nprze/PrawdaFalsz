using UnityEngine;
using AreYouSure;

[CreateAssetMenu(fileName = "AYSSotialPost", menuName = "Scriptable Objects/AYSSotialPost")]
public class AYSSocialPost : ScriptableObject
{
    public string Content;
    [Tooltip("Ukryta klasyfikacja posta w scenariuszu. Gracz nie widzi tego pola.")]
    public AYSPublicationCredibility credibility;
    public int LikesNumber;
    public AYSSocialUser Creator;
}
