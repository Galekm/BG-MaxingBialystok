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
            window.minSize = new Vector2(280, 485);
        }

        void OnGUI()
        {
            GUILayout.Space(6);
            if (GUILayout.Button("Spadające krążki", GUILayout.Height(36))) SelectGame(2);
            if (GUILayout.Button("Rosnące koła", GUILayout.Height(36))) SelectGame(3);
            if (GUILayout.Button("Spadające ścianki", GUILayout.Height(36))) SelectGame(4);
            if (GUILayout.Button("Matematyka", GUILayout.Height(36))) SelectGame(5);

            GUILayout.Space(6);
            if (GUILayout.Button("Wyciskanie sztangi (Siłownia)", GUILayout.Height(36))) SelectGame(6);
            if (GUILayout.Button("Padel z Piotrulą", GUILayout.Height(36))) SelectGame(7);
            if (GUILayout.Button("Zdrowe zakupy (Market)", GUILayout.Height(36))) SelectGame(8);
            if (GUILayout.Button("Jazda starą Toyotą", GUILayout.Height(36))) SelectGame(9);

            GUILayout.Space(6);
            if (GUILayout.Button("Walka o skupienie (Pokusy)", GUILayout.Height(36))) SelectGame(10);
            if (GUILayout.Button("Wchodzenie po schodach", GUILayout.Height(36))) SelectGame(11);
            if (GUILayout.Button("Tłok w markecie", GUILayout.Height(36))) SelectGame(12);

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
                string key = test switch
                {
                    2 => "FallingBalls",
                    3 => "GrowingCircles",
                    4 => "FallingWalls",
                    5 => "MathQuadrants",
                    6 => "BenchPress",
                    7 => "PadelRally",
                    8 => "HealthyMeal",
                    9 => "TrafficDodge",
                    10 => "FocusLock",
                    11 => "StairClimb",
                    12 => "CrowdWeave",
                    _ => "FallingBalls"
                };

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
