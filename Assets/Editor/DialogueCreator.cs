#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>Jednym kliknięciem tworzy okno dialogu i podpina je do zaznaczonej postaci.</summary>
public static class DialogueCreator
{
    [MenuItem("Tools/Dodaj dialog do zaznaczonej postaci")]
    static void CreateForSelected()
    {
        Create(Selection.activeGameObject);
    }

    public static void Create(GameObject npc)
    {
        if (npc == null || !npc.scene.IsValid())
        {
            EditorUtility.DisplayDialog("Dialog", "Wybierz obiekt w scenie, nie plik prefabu.", "OK");
            return;
        }

        if (npc == null || !npc.scene.IsValid())
        {
            EditorUtility.DisplayDialog("Dialog", "Najpierw zaznacz postać (np. GG) w Hierarchy.", "OK");
            return;
        }

        var dialogue = npc.GetComponent<NPCDialogue>();
        if (dialogue == null) dialogue = Undo.AddComponent<NPCDialogue>(npc);

        if (dialogue.dialoguePanel != null)
        {
            if (!EditorUtility.DisplayDialog("Dialog", "Zastąpić obecne okno dialogu nowym?", "Zastąp", "Anuluj"))
                return;
            // Nie usuwamy okna, z którego korzysta też inna postać (np. po Ctrl+D)
            bool shared = false;
            foreach (var other in Resources.FindObjectsOfTypeAll<NPCDialogue>())
                if (other != dialogue && other.dialoguePanel == dialogue.dialoguePanel) shared = true;

            if (!shared)
            {
                var oldCanvas = dialogue.dialoguePanel.GetComponentInParent<Canvas>(true);
                Undo.DestroyObjectImmediate(oldCanvas != null ? oldCanvas.gameObject : dialogue.dialoguePanel);
            }
        }

        var canvasObject = new GameObject("DialogueCanvas_" + npc.name,
            typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
        Undo.RegisterCreatedObjectUndo(canvasObject, "Dodaj dialog");

        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50; // pod menu pauzy (100)

        var scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(640, 360);
        scaler.matchWidthOrHeight = 0.5f;

        // Biała ramka przy dolnej krawędzi ekranu
        var panel = CreateRect("Panel", canvasObject.transform,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(40f, 12f), new Vector2(-40f, 122f));
        AddImage(panel, Color.white);

        // Czarne wnętrze; odstęp od krawędzi to grubość obwódki
        var inner = CreateRect("Inner", panel.transform,
            Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
        AddImage(inner, Color.black);

        var nameText = CreateText("Name", inner.transform, new Vector2(0.04f, 0.72f), new Vector2(0.96f, 0.96f),
            dialogue.speakerName);
        var bodyText = CreateText("Text", inner.transform, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.70f),
            "Tutaj pojawi się dialog.");
        bodyText.alignment = TextAnchor.UpperLeft;

        var options = new[]
        {
            CreateText("Option1", inner.transform, new Vector2(0.08f, 0.42f), new Vector2(0.48f, 0.70f), "* Opcja1"),
            CreateText("Option2", inner.transform, new Vector2(0.58f, 0.42f), new Vector2(0.98f, 0.70f), "Opcja2"),
            CreateText("Option3", inner.transform, new Vector2(0.33f, 0.10f), new Vector2(0.73f, 0.38f), "Opcja3")
        };

        Undo.RecordObject(dialogue, "Dodaj dialog");
        dialogue.dialoguePanel = panel;
        dialogue.nameText = nameText;
        dialogue.bodyText = bodyText;
        dialogue.optionTexts = options;
        dialogue.ApplyStyle();
        EditorUtility.SetDirty(dialogue);
    }

    static void AddImage(GameObject go, Color color)
    {
        var image = go.AddComponent<UnityEngine.UI.Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    static GameObject CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 offsetMin, Vector2 offsetMax)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        return go;
    }

    static UnityEngine.UI.Text CreateText(string name, Transform parent, Vector2 anchorMin,
        Vector2 anchorMax, string content)
    {
        var go = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        var text = go.AddComponent<UnityEngine.UI.Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.alignment = TextAnchor.MiddleLeft;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.text = content;
        text.raycastTarget = false;
        return text;
    }
}
#endif
