using UnityEngine;
using OneHundredDays.Systems;

namespace OneHundredDays.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Referencje systemów")]
        [SerializeField] private DayManager dayManager;
        [SerializeField] private StatsManager statsManager;
        [SerializeField] private ConsequenceManager consequenceManager;
        [SerializeField] private StoryManager storyManager;

        public GameState State { get; private set; }
        public DayManager Day => dayManager;
        public StatsManager Stats => statsManager;
        public ConsequenceManager Consequences => consequenceManager;
        public StoryManager Story => storyManager;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnsureComponentsExist();
            if (!TryGetComponent<ObstacleManager>(out _)) gameObject.AddComponent<ObstacleManager>();
        }

        private void EnsureComponentsExist()
        {
            if (dayManager == null) dayManager = GetComponent<DayManager>() ?? gameObject.AddComponent<DayManager>();
            if (statsManager == null) statsManager = GetComponent<StatsManager>() ?? gameObject.AddComponent<StatsManager>();
            if (consequenceManager == null) consequenceManager = GetComponent<ConsequenceManager>() ?? gameObject.AddComponent<ConsequenceManager>();
            if (storyManager == null) storyManager = GetComponent<StoryManager>() ?? gameObject.AddComponent<StoryManager>();
        }

        // --- Rozpoczęcie nowej rozgrywki (obsługuje też Nową Grę+) ---
        public void StartNewGame()
        {
            State = PlayerStats.CreateInitialState();

            // Sprawdzamy, czy istnieje zapisany profil z poprzedniego przejścia (Nowa Gra+)
            PlayerProfile profile = SaveManager.LoadProfile();
            if (!string.IsNullOrEmpty(profile.lastNotebookEntryForNGPlus))
            {
                State.SetFact("is_new_game_plus", 1);
                Debug.Log($"[GameManager] Uruchomiono Nową Grę+! Poprzedni wpis: {profile.lastNotebookEntryForNGPlus}");
            }

            InitializeAllSystems();
            dayManager.StartDay();
        }

        // --- Wczytanie gry z save.json ---
        public bool ContinueGame()
        {
            GameState loaded = SaveManager.LoadGame();
            if (loaded == null)
            {
                Debug.LogWarning("[GameManager] Brak pliku zapisu. Rozpoczynam nową grę.");
                StartNewGame();
                return false;
            }

            State = loaded;
            InitializeAllSystems();

            // Odświeżamy UI dla wczytanego dnia bez ponownego przeliczania porannej energii
            dayManager.SetPhase(State.currentPhase);
            Debug.Log($"[GameManager] Wczytano grę: Dzień {State.day}/100 ({dayManager.GetFormattedCalendarDate()})");
            return true;
        }

        private void InitializeAllSystems()
        {
            statsManager.Initialize(State);
            consequenceManager.Initialize(State);
            storyManager.Initialize(State);
            dayManager.Initialize(State, statsManager, consequenceManager, storyManager);
        }
    }
}
