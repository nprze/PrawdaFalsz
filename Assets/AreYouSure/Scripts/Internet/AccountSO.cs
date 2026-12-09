using UnityEngine;

[CreateAssetMenu(fileName = "Account", menuName = "Internet/Account")]
public class AccountSO : ScriptableObject
{
    // "fullName" instead of "name" so it does not hide UnityEngine.Object.name.
    public string fullName;
    public string nick;
    [Tooltip("Account creation date, e.g. 2019-03-14")]
    public string created;
    public int postCount;
    public int followers;
    public bool verified;
    [TextArea(2, 5)]
    public string description;
}
