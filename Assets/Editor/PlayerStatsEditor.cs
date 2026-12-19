using OneHundredDays.Core;
using OneHundredDays.Systems;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PlayerStats))]
public sealed class PlayerStatsEditor : Editor
{
    bool Live => Application.isPlaying && target == PlayerStats.Instance &&
                 GameManager.Instance && GameManager.Instance.State != null;

    public override bool RequiresConstantRepaint() => Live;

    public override void OnInspectorGUI()
    {
        if (!Live)
        {
            DrawDefaultInspector();
            return;
        }

        var player = (PlayerStats)target;
        EditorGUILayout.LabelField("Bieżące statystyki", EditorStyles.boldLabel);
        DrawStat(StatType.Samopoczucie, "Samopoczucie");
        DrawStat(StatType.Kondycja, "Kondycja");
        DrawStat(StatType.Samoakceptacja, "Samoakceptacja");
        DrawStat(StatType.Sila, "Siła");
        DrawStat(StatType.Zdrowie, "Zdrowie");
        DrawStat(StatType.Energia, "Energia");
        EditorGUILayout.HelpBox("Zmiany dotyczą bieżącej gry i trafią do następnego zapisu.", MessageType.Info);

        void DrawStat(StatType type, string label)
        {
            int current = player.GetStat(type);
            int value = EditorGUILayout.IntSlider(label, current, 0, 100);
            if (value != current) player.Stats.SetStat(type, value);
        }
    }
}
