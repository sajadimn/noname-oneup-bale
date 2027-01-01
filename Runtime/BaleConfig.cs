using UnityEngine;

public class BaleConfig : ScriptableObject
{
    public const string FileName = "BaleConfig";

    public string botUsername = "";
    public bool expandOnStart = true;
    public bool confirmClosing;
    public string headerColor = "";

    public bool useServer;
    public string serverUrl = "";
    public string gameId = "";
    public int requestTimeoutSeconds = 15;
    public bool sendErrors = true;

    public bool HasServer => useServer && !string.IsNullOrWhiteSpace(serverUrl) && !string.IsNullOrWhiteSpace(gameId);
}
