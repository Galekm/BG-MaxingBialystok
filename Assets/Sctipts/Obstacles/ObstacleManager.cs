using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using OneHundredDays.Systems;
using Random = UnityEngine.Random;

namespace OneHundredDays.Core
{
    [DisallowMultipleComponent]
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public sealed partial class ObstacleManager : MonoBehaviour
    {
        public static ObstacleManager Instance { get; private set; }
        public static bool Active => Instance && Instance.open;
        [Min(1)] public int minDays = 3, maxDays = 6;
        public string[] excludedScenes = Array.Empty<string>();
        public Font font;
        public ObstacleData previewEvent;
        public MinigameBase previewGame;
        [Tooltip("Poziom tylko dla minigier bez przypisanego wydarzenia.")]
        [Range(1,5)] public int previewLevel = 1;

        ObstacleData[] catalog;
        ObstacleData current;
        MinigameBase game;
        GameState state;
        bool open, preview, fight;
        float previousScale;
        UnityEngine.EventSystems.EventSystem suspendedUI;
        string result;
        GUIStyle style;

        void Awake()
        {
            if (Instance && Instance != this) { Destroy(this); return; }
            Instance = this;
            catalog = Resources.LoadAll<ObstacleData>("Obstacles");
            if (!previewEvent && catalog.Length > 0) previewEvent = catalog[0];
            if (!previewGame) previewGame = Resources.Load<GameObject>("FallingBalls")?.GetComponent<MinigameBase>();
            if (!font && previewGame) font = previewGame.displayFont;
            SceneManager.activeSceneChanged += SceneChanged;
        }

        void SceneChanged(Scene oldScene, Scene newScene) => Close();
        void OnDisable() => Close();
        void OnDestroy()
        {
            SceneManager.activeSceneChanged -= SceneChanged;
            if (Instance == this) Instance = null;
        }

        int Next(int day) => day + Random.Range(minDays, Mathf.Max(minDays, maxDays) + 1);

        public void Schedule(GameState data)
        {
            var p = data.obstacles ??= new ObstacleProgress();
            if (p.checkedDay == data.day) return;
            string scene = SceneManager.GetActiveScene().name;
            if (Array.IndexOf(excludedScenes, scene) >= 0) return;
            p.checkedDay = data.day;
            p.pending = "";
            if (p.nextDay == 0) p.nextDay = Next(data.day);
            ObstacleData selected = null;
            int sum = 0;
            foreach (var item in catalog)
            {
                if (!item.Eligible(data, scene)) continue;
                if (item.storyDay > 0) { selected = item; break; }
                if (data.day < p.nextDay) continue;
                sum += item.weight;
                if (Random.Range(0, sum) < item.weight) selected = item;
            }
            if (!selected) return;
            p.pending = selected.Id;
            if (selected.storyDay == 0) p.nextDay = Next(data.day);
        }

        bool Ready => Time.timeScale > 0 && !MenuManager.IsMenuOrPauseOpen &&
                      !PhoneSlideUI.IsPhoneOpen && !SceneFader.Busy;

        bool CanTest(bool eventTest)
        {
            string reason = null;
            if (!Application.isPlaying) reason = "Włącz Play Mode.";
            else if (!isActiveAndEnabled) reason = "Włącz komponent ObstacleManager.";
            else if (Active) reason = "Najpierw zakończ obecną przeszkodę.";
            else if (SceneFader.Busy) reason = "Poczekaj na zakończenie zmiany sceny.";
            else if (eventTest && (!previewEvent || !previewEvent.minigamePrefab))
                reason = "Przypisz Preview Event z uzupełnionym Minigame Prefab.";
            else if (!eventTest && !previewGame)
                reason = "Nie znaleziono Resources/FallingBalls. Przypisz Preview Game.";
            if (reason == null) return true;
            Debug.LogWarning("[Przeszkody] " + reason, this);
            return false;
        }

        [ContextMenu("Test/Force event")]
        public void ForceEvent()
        {
            if (CanTest(true)) Open(previewEvent, true);
        }

        [ContextMenu("Test/Play minigame")]
        public void TestGame()
        {
            if (!CanTest(false)) return;
            // Prefer the selected event when several events share a prefab.
            var item = previewEvent && previewEvent.minigamePrefab == previewGame
                ? previewEvent
                : Array.Find(catalog, e => e.minigamePrefab == previewGame);
            Open(item, true);
            Launch();
        }

        void Open(ObstacleData item, bool test)
        {
            current = item;
            state = GameManager.Instance?.State;
            preview = test;
            fight = true;
            open = true;
            // Prevent Enter/Space from activating menu buttons behind the overlay.
            suspendedUI = UnityEngine.EventSystems.EventSystem.current;
            if (suspendedUI) suspendedUI.enabled = false;
            previousScale = Time.timeScale;
            Time.timeScale = 0;
        }

        void Launch()
        {
            var prefab = current ? current.minigamePrefab : previewGame;
            int level = current ? current.difficulty : previewLevel;
            // Testing from the title screen must not initialize or overwrite the campaign.
            var stats = state ?? SaveManager.LoadGame() ?? new GameState();
            game = Instantiate(prefab, transform);
            game.Begin(level, stats.GetStat(StatType.Kondycja), stats.GetStat(StatType.Sila),
                stats.GetStat(StatType.Zdrowie));
        }

        void Update()
        {
            var data = GameManager.Instance?.State;
            if (!open)
            {
                if (data == null || data.currentPhase != DayPhase.Poranek || !Ready || !PlayerStats.Instance) return;
                if (data.obstacles == null || data.obstacles.checkedDay != data.day)
                {
                    Schedule(data);
                    if (data.obstacles.checkedDay == data.day) SaveManager.SaveGame(data);
                }
                string id = data.obstacles.pending;
                if (string.IsNullOrEmpty(id)) return;
                string scene = SceneManager.GetActiveScene().name;
                if (Array.IndexOf(excludedScenes, scene) >= 0) return;
                var item = Array.Find(catalog, e => e.Id == id);
                if (item && item.Eligible(data, scene)) Open(item, false);
                return;
            }
            if (state != data) { Close(); return; }
            var k = Keyboard.current;
            if (k == null) return;
            if (preview && k.escapeKey.wasPressedThisFrame) { Close(); return; }
            if (game)
            {
                int x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0)
                      - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
                int y = (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0)
                      - (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0);
                bool? won = game.Tick(Time.unscaledDeltaTime, new Vector2(x, y));
                if (won.HasValue) Finish(won.Value ? Outcome.Win : Outcome.Loss);
                return;
            }
            if (k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame) fight = false;
            if (k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame) fight = true;
            if (!k.enterKey.wasPressedThisFrame && !k.spaceKey.wasPressedThisFrame) return;
            if (result != null) Close();
            else if (fight) Launch();
            else Finish(Outcome.Skip);
        }

        void Finish(Outcome outcome)
        {
            if (game) Destroy(game.gameObject);
            game = null;
            result = outcome == Outcome.Win ? "Udało się!" :
                     outcome == Outcome.Skip ? "Odpuszczasz." : "Próba nieudana.";
            if (preview) { result += "\nTest bez zapisu"; return; }
            var stats = GameManager.Instance.Stats;
            int[] before = (int[])state.stats.Clone();
            foreach (var effect in current.effects)
                stats.ModifyStat(effect.stat, effect.Delta(outcome, current.difficulty));
            if (!current.positive && outcome != Outcome.Loss)
                stats.RecordObstacleChoice(outcome == Outcome.Win);
            for (int i = 0; i < before.Length; i++)
            {
                int delta = state.stats[i] - before[i];
                if (delta != 0) result += $"\n{(StatType)i}  {delta:+0;-0}";
            }
            state.obstacles.pending = "";
            state.obstacles.history.Add(new ObstacleProgress.Entry
                { day = state.day, id = current.Id, result = outcome });
            SaveManager.SaveGame(state);
        }

        void Close()
        {
            if (!open) return;
            if (game) Destroy(game.gameObject);
            game = null;
            open = false;
            result = null;
            Time.timeScale = previousScale;
            if (suspendedUI) suspendedUI.enabled = true;
            suspendedUI = null;
        }

        void OnGUI()
        {
            if (!open) return;
            GUI.depth = -1000;
            style ??= new GUIStyle(GUI.skin.label)
            {
                wordWrap = true, alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };
            style.font = game && game.displayFont ? game.displayFont : font;
            style.fontSize = 32;
            var matrix = GUI.matrix;
            var color = GUI.color;
            void Fill(Rect r, Color c)
            {
                GUI.color = c;
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            Fill(new Rect(0,0,Screen.width,Screen.height), new Color(0,0,0,.88f));
            float scale = Mathf.Min(Screen.width / 1000f, Screen.height / 600f);
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width / 2f - 500 * scale,
                Screen.height / 2f - 300 * scale, 0), Quaternion.identity, Vector3.one * scale);
            Vector2 size = game ? game.ArenaSize : new Vector2(936, 430);
            Rect r = new Rect(new Vector2(500, 300) - size * .5f, size);
            Fill(new Rect(r.x-4,r.y-4,r.width+8,r.height+8), Color.white);
            Fill(r, Color.black);
            if (preview) GUI.Label(new Rect(0,0,1000,38), "TEST    |    Esc - zakończ", style);
            if (game)
            {
                style.fontSize = 40;
                game.Draw(r, style);
            }
            else if (result != null) GUI.Label(r, result, style);
            else
            {
                GUI.Label(new Rect(64,105,872,185), current.description, style);
                GUI.Label(new Rect(60,285,880,54), "Co robisz?", style);
                GUI.Label(new Rect(50,350,435,140), (fight ? "" : "> ") + current.skip, style);
                GUI.Label(new Rect(515,350,435,140), (fight ? "> " : "") + current.fight, style);
            }
            style.fontSize = game ? 30 : 22;
            GUI.Label(new Rect(0,r.yMax + 10,1000,48), game ? game.Controls :
                result != null ? "Enter / Spacja    Dalej" : "A / D    Wybór          Enter / Spacja    Zatwierdź", style);
            GUI.color = color;
            GUI.matrix = matrix;
        }
    }
}
