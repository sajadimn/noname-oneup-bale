using UnityEditor;

[CustomEditor(typeof(BaleConfig))]
public class BaleConfigEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.LabelField("Bale", EditorStyles.boldLabel);
        Draw(nameof(BaleConfig.botUsername));
        Draw(nameof(BaleConfig.expandOnStart));
        Draw(nameof(BaleConfig.confirmClosing));
        Draw(nameof(BaleConfig.headerColor));

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Server", EditorStyles.boldLabel);
        Draw(nameof(BaleConfig.useServer));
        if (serializedObject.FindProperty(nameof(BaleConfig.useServer)).boolValue)
        {
            Draw(nameof(BaleConfig.serverUrl));
            Draw(nameof(BaleConfig.gameId));
            Draw(nameof(BaleConfig.requestTimeoutSeconds));
            Draw(nameof(BaleConfig.sendErrors));
            if (!((BaleConfig)target).HasServer)
                EditorGUILayout.HelpBox("Enter the server address and the game id. Until then the game runs without a server.", MessageType.Warning);
        }
        else
        {
            EditorGUILayout.HelpBox("Without a server there are no wallet payments, cloud saves or leaderboards.", MessageType.Info);
        }

        serializedObject.ApplyModifiedProperties();
    }

    private void Draw(string field)
    {
        EditorGUILayout.PropertyField(serializedObject.FindProperty(field));
    }
}
