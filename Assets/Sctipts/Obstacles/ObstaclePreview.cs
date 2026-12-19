#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace OneHundredDays.Core
{
    [InitializeOnLoad]
    internal sealed class ObstaclePreview : EditorWindow
    {
        const string Pending = "OneHundredDays.ObstaclePreview";

        static ObstaclePreview()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem("Tools/Przeszkody/Test wydarzenia _F6")]
        static void EventTest() => Request(1);

        [MenuItem("Tools/Przeszkody/Test minigry _F7")]
        static void GameTest()
        {
            var window = GetWindow<ObstaclePreview>(true, "Test minigry", true);
            window.minSize = new Vector2(280, 180);
        }

        void OnGUI()
        {
            GUILayout.Space(6);
            if (GUILayout.Button("Spadające krążki", GUILayout.Height(36))) SelectGame(2);
            if (GUILayout.Button("Rosnące koła", GUILayout.Height(36))) SelectGame(3);
            if (GUILayout.Button("Spadające ścianki", GUILayout.Height(36))) SelectGame(4);
            if (GUILayout.Button("Matematyka", GUILayout.Height(36))) SelectGame(5);
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
                Close();
        }

        void SelectGame(int test)
        {
            Close();
            EditorApplication.delayCall += () => Request(test);
            GUIUtility.ExitGUI();
        }

        static void Request(int test)
        {
            if (EditorApplication.isPlaying)
            {
                Run(test);
                return;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            SessionState.SetInt(Pending, test);
            EditorApplication.EnterPlaymode();
        }

        static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode || change == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.update -= StartPendingTest;
                SessionState.EraseInt(Pending);
            }
            if (change != PlayModeStateChange.EnteredPlayMode) return;
            if (SessionState.GetInt(Pending, 0) != 0)
                EditorApplication.update += StartPendingTest;
        }

        static void StartPendingTest()
        {
            // PlayerStats.Start can load the campaign on the first frame.
            if (!EditorApplication.isPlaying || EditorApplication.isPaused ||
                Time.frameCount < 1 || SceneFader.Busy) return;
            EditorApplication.update -= StartPendingTest;
            int test = SessionState.GetInt(Pending, 0);
            SessionState.EraseInt(Pending);
            if (test != 0) Run(test);
        }

        static void Run(int test)
        {
            if (!EditorApplication.isPlaying) return;
            if (EditorApplication.isPaused)
            {
                Debug.LogWarning("Wyłącz pauzę edytora Unity i ponów test.");
                return;
            }
            var manager = ObstacleManager.Instance;
            if (!manager)
                manager = new GameObject("Test przeszkód").AddComponent<ObstacleManager>();
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            if (test == 1) manager.ForceEvent();
            else
            {
                string key = test == 2 ? "FallingBalls" : test == 3 ? "GrowingCircles" : test == 5 ? "MathQuadrants" : "FallingWalls";
                var prefab = Resources.Load<GameObject>(key);
                if (!prefab || !prefab.TryGetComponent<MinigameBase>(out var selected))
                {
                    Debug.LogError($"Brak minigry w Resources/{key}.prefab");
                    return;
                }
                manager.previewGame = selected;
                manager.TestGame();
                if (ObstacleManager.Active) Debug.Log($"[Przeszkody] Uruchomiono test minigry {key}.");
            }
        }
    }
}
#endif
