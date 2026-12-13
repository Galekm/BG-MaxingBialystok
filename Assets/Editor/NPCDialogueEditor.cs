#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>Wygodny Inspector dialogu. Plik musi leżeć w folderze Assets/Editor.</summary>
[CustomEditor(typeof(NPCDialogue))]
public class NPCDialogueEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var dialogue = (NPCDialogue)target;

        if (dialogue.dialoguePanel == null || dialogue.bodyText == null)
        {
            EditorGUILayout.HelpBox("Brak okna dialogu, więc E nic nie zrobi.", MessageType.Warning);
            if (GUILayout.Button("Utwórz okno dialogu", GUILayout.Height(28)))
            {
                DialogueCreator.Create(dialogue.gameObject);
                GUIUtility.ExitGUI();
            }
        }
        if (GameObject.FindGameObjectWithTag("Player") == null)
            EditorGUILayout.HelpBox("W scenie nie ma obiektu z tagiem Player.", MessageType.Warning);

        DrawPropertiesExcluding(serializedObject, "m_Script", "parts", "conversations");

        SerializedProperty conversations = serializedObject.FindProperty("conversations");
        int slots = dialogue.optionTexts != null ? dialogue.optionTexts.Length : 0;
        int remove = -1, moveUp = -1;

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Rozmowy (kolejność od góry)", EditorStyles.boldLabel);

        for (int c = 0; c < conversations.arraySize; c++)
        {
            SerializedProperty talk = conversations.GetArrayElementAtIndex(c);

            EditorGUILayout.BeginVertical(GUI.skin.box);
            EditorGUILayout.BeginHorizontal();
            talk.isExpanded = EditorGUILayout.Foldout(talk.isExpanded, "Rozmowa " + (c + 1), true);
            if (c > 0 && GUILayout.Button("▲", GUILayout.Width(28))) moveUp = c;
            if (GUILayout.Button("Usuń rozmowę", GUILayout.Width(110))) remove = c;
            EditorGUILayout.EndHorizontal();

            if (talk.isExpanded)
            {
                Field(talk, "maxUses", "Ile razy (0 = bez limitu)");
                Field(talk, "autoStart", "Start bez klikania E");
                Field(talk, "requiredFlags", "Wymaga warunku");
                Field(talk, "blockingFlags", "Znika po warunku");
                Field(talk, "flagOnEnd", "Po rozmowie spełnij");
                DrawParts(talk.FindPropertyRelative("parts"), slots);
            }

            EditorGUILayout.EndVertical();
        }

        if (moveUp > 0) conversations.MoveArrayElement(moveUp, moveUp - 1);
        if (remove >= 0) conversations.DeleteArrayElementAtIndex(remove);
        if (GUILayout.Button("+ Nowa rozmowa", GUILayout.Height(32))) AddConversation(conversations);

        serializedObject.ApplyModifiedProperties();
    }

    void OnEnable()
    {
        // Przenosi części dodane w poprzedniej wersji do "Rozmowa 1"
        var dialogue = (NPCDialogue)target;
        if (dialogue.Migrate()) EditorUtility.SetDirty(dialogue);
    }

    static void Field(SerializedProperty parent, string name, string label)
    {
        EditorGUILayout.PropertyField(parent.FindPropertyRelative(name), new GUIContent(label));
    }

    static void AddConversation(SerializedProperty conversations)
    {
        conversations.arraySize++;
        SerializedProperty talk = conversations.GetArrayElementAtIndex(conversations.arraySize - 1);
        talk.isExpanded = true;
        talk.FindPropertyRelative("maxUses").intValue = 1;
        talk.FindPropertyRelative("autoStart").boolValue = false;
        talk.FindPropertyRelative("requiredFlags").stringValue = "";
        talk.FindPropertyRelative("blockingFlags").stringValue = "";
        talk.FindPropertyRelative("flagOnEnd").stringValue = "";
        SerializedProperty parts = talk.FindPropertyRelative("parts");
        parts.arraySize = 0;
        AddPart(parts, NPCDialogue.PartType.Zwykly);
    }

    static void DrawParts(SerializedProperty parts, int slots)
    {
        int removePart = -1;
        for (int i = 0; i < parts.arraySize; i++)
        {
            SerializedProperty part = parts.GetArrayElementAtIndex(i);
            SerializedProperty type = part.FindPropertyRelative("type");

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Część " + (i + 1), EditorStyles.boldLabel);
            if (GUILayout.Button("Usuń", GUILayout.Width(60))) removePart = i;
            EditorGUILayout.EndHorizontal();

            SerializedProperty speaker = part.FindPropertyRelative("speaker");
            speaker.enumValueIndex = EditorGUILayout.Popup("Kto mówi", speaker.enumValueIndex,
                new[] { "Postać", "Własne myśli", "Otoczenie" });
            type.enumValueIndex = EditorGUILayout.Popup("Typ", type.enumValueIndex,
                new[] { "Zwykły dialog", "Dialog z opcjami" });
            EditorGUILayout.PropertyField(part.FindPropertyRelative("text"), new GUIContent("Tekst"));
            EditorGUILayout.PropertyField(part.FindPropertyRelative("typingSound"), new GUIContent("Dźwięk liter"));
            EditorGUILayout.PropertyField(part.FindPropertyRelative("speed"), new GUIContent("Prędkość (0 = domyślna)"));

            if (type.enumValueIndex == (int)NPCDialogue.PartType.Zwykly)
                NextPopup(part.FindPropertyRelative("goTo"), parts.arraySize);
            else
                DrawOptions(part.FindPropertyRelative("options"), parts.arraySize, slots);

            EditorGUILayout.EndVertical();
        }

        if (removePart >= 0) RemovePart(parts, removePart);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("+ Zwykły dialog", GUILayout.Height(28)))
            AddPart(parts, NPCDialogue.PartType.Zwykly);
        if (GUILayout.Button("+ Dialog z opcjami", GUILayout.Height(28)))
            AddPart(parts, NPCDialogue.PartType.ZOpcjami);
        EditorGUILayout.EndHorizontal();
    }

    static void DrawOptions(SerializedProperty options, int partCount, int slots)
    {
        int remove = -1;

        for (int i = 0; i < options.arraySize; i++)
        {
            SerializedProperty option = options.GetArrayElementAtIndex(i);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(option.FindPropertyRelative("label"), new GUIContent("Opcja " + (i + 1)));
            if (GUILayout.Button("X", GUILayout.Width(24))) remove = i;
            EditorGUILayout.EndHorizontal();
            NextPopup(option.FindPropertyRelative("goTo"), partCount);
            EditorGUILayout.PropertyField(option.FindPropertyRelative("onSelected"), new GUIContent("Akcja"));
            EditorGUILayout.EndVertical();
        }

        if (remove >= 0) options.DeleteArrayElementAtIndex(remove);
        if (options.arraySize > slots)
            EditorGUILayout.HelpBox("Okno ma tylko " + slots + " pola na opcje (Option Texts).", MessageType.Warning);
        if (GUILayout.Button("+ Dodaj opcję")) AddOption(options);
    }

    static void NextPopup(SerializedProperty goTo, int partCount)
    {
        var names = new string[partCount + 2];
        var values = new int[partCount + 2];
        names[0] = "Następna część"; values[0] = 0;
        names[1] = "Koniec dialogu"; values[1] = -1;
        for (int i = 1; i <= partCount; i++)
        {
            names[i + 1] = "Skocz do części " + i;
            values[i + 1] = i;
        }
        goTo.intValue = EditorGUILayout.IntPopup("Potem", goTo.intValue, names, values);
    }

    static void AddPart(SerializedProperty parts, NPCDialogue.PartType type)
    {
        parts.arraySize++;
        SerializedProperty part = parts.GetArrayElementAtIndex(parts.arraySize - 1);
        // Dźwięk i prędkość kopiują się z poprzedniej części
        part.FindPropertyRelative("speaker").enumValueIndex = (int)NPCDialogue.Speaker.Postac;
        part.FindPropertyRelative("type").enumValueIndex = (int)type;
        part.FindPropertyRelative("text").stringValue = "";
        part.FindPropertyRelative("goTo").intValue = 0;
        SerializedProperty options = part.FindPropertyRelative("options");
        options.arraySize = 0;
        if (type == NPCDialogue.PartType.ZOpcjami)
        {
            AddOption(options);
            AddOption(options);
        }
    }

    static void AddOption(SerializedProperty options)
    {
        options.arraySize++;
        SerializedProperty option = options.GetArrayElementAtIndex(options.arraySize - 1);
        option.FindPropertyRelative("label").stringValue = "Opcja " + options.arraySize;
        option.FindPropertyRelative("goTo").intValue = 0;
        // Nowa opcja nie kopiuje akcji z poprzedniej
        option.FindPropertyRelative("onSelected.m_PersistentCalls.m_Calls").arraySize = 0;
    }

    // Usuwa część i poprawia numery skoków
    static void RemovePart(SerializedProperty parts, int removed)
    {
        parts.DeleteArrayElementAtIndex(removed);
        for (int i = 0; i < parts.arraySize; i++)
        {
            SerializedProperty part = parts.GetArrayElementAtIndex(i);
            FixJump(part.FindPropertyRelative("goTo"), removed + 1);
            SerializedProperty options = part.FindPropertyRelative("options");
            for (int j = 0; j < options.arraySize; j++)
                FixJump(options.GetArrayElementAtIndex(j).FindPropertyRelative("goTo"), removed + 1);
        }
    }

    static void FixJump(SerializedProperty goTo, int removedNumber)
    {
        if (goTo.intValue == removedNumber) goTo.intValue = 0;
        else if (goTo.intValue > removedNumber) goTo.intValue--;
    }
}
#endif
