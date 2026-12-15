using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public class AutoAnimatorSetup : EditorWindow
{
    private DefaultAsset idleFolder;
    private DefaultAsset walkUpFolder;
    private DefaultAsset walkDownFolder;
    private DefaultAsset walkLeftFolder;
    private DefaultAsset walkRightFolder;
    private DefaultAsset walkUpLeftFolder;
    private DefaultAsset walkDownLeftFolder;
    private DefaultAsset walkUpRightFolder;
    private DefaultAsset walkDownRightFolder;

    private float frameRate = 10f;
    private string outputFolder = "Assets/_Project/Animations";

    [MenuItem("Tools/Generator Animacji 8 Kierunków (Do usuniecia)")]
    public static void ShowWindow()
    {
        GetWindow<AutoAnimatorSetup>("Generator Animacji 8D");
    }

    private void OnGUI()
    {
        GUILayout.Label("Przeciągnij 9 FOLDERÓW z osobnymi klatkami:", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        idleFolder = (DefaultAsset)EditorGUILayout.ObjectField("1. Idle (Stanie)", idleFolder, typeof(DefaultAsset), false);
        EditorGUILayout.Space();

        walkUpFolder = (DefaultAsset)EditorGUILayout.ObjectField("2. Góra (Up)", walkUpFolder, typeof(DefaultAsset), false);
        walkDownFolder = (DefaultAsset)EditorGUILayout.ObjectField("3. Dół (Down)", walkDownFolder, typeof(DefaultAsset), false);
        walkLeftFolder = (DefaultAsset)EditorGUILayout.ObjectField("4. Lewo (Left)", walkLeftFolder, typeof(DefaultAsset), false);
        walkRightFolder = (DefaultAsset)EditorGUILayout.ObjectField("5. Prawo (Right)", walkRightFolder, typeof(DefaultAsset), false);
        EditorGUILayout.Space();

        walkUpLeftFolder = (DefaultAsset)EditorGUILayout.ObjectField("6. Lewo-Góra (Up-Left)", walkUpLeftFolder, typeof(DefaultAsset), false);
        walkDownLeftFolder = (DefaultAsset)EditorGUILayout.ObjectField("7. Lewo-Dół (Down-Left)", walkDownLeftFolder, typeof(DefaultAsset), false);
        walkUpRightFolder = (DefaultAsset)EditorGUILayout.ObjectField("8. Prawo-Góra (Up-Right)", walkUpRightFolder, typeof(DefaultAsset), false);
        walkDownRightFolder = (DefaultAsset)EditorGUILayout.ObjectField("9. Prawo-Dół (Down-Right)", walkDownRightFolder, typeof(DefaultAsset), false);

        EditorGUILayout.Space();
        frameRate = EditorGUILayout.FloatField("Klatki na sekundę (FPS)", frameRate);
        outputFolder = EditorGUILayout.TextField("Folder docelowy", outputFolder);

        EditorGUILayout.Space();

        if (GUILayout.Button("Generuj Animator (Idle + 8 kierunków)"))
        {
            Generate();
        }
    }

    private void Generate()
    {
        if (idleFolder == null || walkUpFolder == null || walkDownFolder == null ||
            walkLeftFolder == null || walkRightFolder == null || walkUpLeftFolder == null ||
            walkDownLeftFolder == null || walkUpRightFolder == null || walkDownRightFolder == null)
        {
            EditorUtility.DisplayDialog("Błąd", "Przeciągnij wszystkie 9 folderów z klatkami!", "OK");
            return;
        }

        if (!Directory.Exists(outputFolder))
            Directory.CreateDirectory(outputFolder);

        AnimationClip idleClip = CreateClipFromFolder(idleFolder, "Player_Idle");
        AnimationClip upClip = CreateClipFromFolder(walkUpFolder, "Player_Walk_Up");
        AnimationClip downClip = CreateClipFromFolder(walkDownFolder, "Player_Walk_Down");
        AnimationClip leftClip = CreateClipFromFolder(walkLeftFolder, "Player_Walk_Left");
        AnimationClip rightClip = CreateClipFromFolder(walkRightFolder, "Player_Walk_Right");
        AnimationClip upLeftClip = CreateClipFromFolder(walkUpLeftFolder, "Player_Walk_UpLeft");
        AnimationClip downLeftClip = CreateClipFromFolder(walkDownLeftFolder, "Player_Walk_DownLeft");
        AnimationClip upRightClip = CreateClipFromFolder(walkUpRightFolder, "Player_Walk_UpRight");
        AnimationClip downRightClip = CreateClipFromFolder(walkDownRightFolder, "Player_Walk_DownRight");

        string controllerPath = Path.Combine(outputFolder, "Player_AC.controller");
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

        controller.AddParameter("MoveX", AnimatorControllerParameterType.Float);
        controller.AddParameter("MoveY", AnimatorControllerParameterType.Float);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);

        var rootStateMachine = controller.layers[0].stateMachine;

        var idleState = rootStateMachine.AddState("Idle");
        idleState.motion = idleClip;

        BlendTree walkTree;
        var walkState = controller.CreateBlendTreeInController("Walk", out walkTree);
        walkTree.blendType = BlendTreeType.SimpleDirectional2D;
        walkTree.blendParameter = "MoveX";
        walkTree.blendParameterY = "MoveY";

        // 4 kierunki główne
        walkTree.AddChild(upClip, new Vector2(0f, 1f));
        walkTree.AddChild(downClip, new Vector2(0f, -1f));
        walkTree.AddChild(leftClip, new Vector2(-1f, 0f));
        walkTree.AddChild(rightClip, new Vector2(1f, 0f));

        // 4 kierunki ukośne (znormalizowane wektory 0.707f, żeby idealnie pasowały do input.normalized)
        float diag = 0.7071f;
        walkTree.AddChild(upLeftClip, new Vector2(-diag, diag));
        walkTree.AddChild(downLeftClip, new Vector2(-diag, -diag));
        walkTree.AddChild(upRightClip, new Vector2(diag, diag));
        walkTree.AddChild(downRightClip, new Vector2(diag, -diag));

        var toWalk = idleState.AddTransition(walkState);
        toWalk.hasExitTime = false;
        toWalk.duration = 0f;
        toWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

        var toIdle = walkState.AddTransition(idleState);
        toIdle.hasExitTime = false;
        toIdle.duration = 0f;
        toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("Gotowe!", "Wygenerowano Animator z 9 animacjami w:\n" + outputFolder, "Super!");
    }

    private AnimationClip CreateClipFromFolder(DefaultAsset folder, string clipName)
    {
        string folderPath = AssetDatabase.GetAssetPath(folder);
        string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { folderPath });

        Sprite[] sprites = guids
            .Select(guid => AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid)))
            .OrderBy(s => s.name)
            .ToArray();

        AnimationClip clip = new AnimationClip { frameRate = frameRate };

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        EditorCurveBinding spriteBinding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = "",
            propertyName = "m_Sprite"
        };

        ObjectReferenceKeyframe[] keyFrames = new ObjectReferenceKeyframe[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
        {
            keyFrames[i] = new ObjectReferenceKeyframe
            {
                time = i / frameRate,
                value = sprites[i]
            };
        }

        AnimationUtility.SetObjectReferenceCurve(clip, spriteBinding, keyFrames);

        string clipPath = Path.Combine(outputFolder, clipName + ".anim");
        AssetDatabase.CreateAsset(clip, clipPath);
        return clip;
    }
}
