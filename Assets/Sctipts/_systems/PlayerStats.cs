using OneHundredDays.Core;
using UnityEngine;

namespace OneHundredDays.Systems
{
    // Start po Awake menedżerów sceny, przed Start interfejsu.
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class PlayerStats : MonoBehaviour
    {
        public static PlayerStats Instance { get; private set; }

        [Header("Statystyki początkowe nowej gry")]
        [SerializeField, Range(0, 100), InspectorName("Samopoczucie")] int mood = 10;
        [SerializeField, Range(0, 100), InspectorName("Kondycja")] int fitness = 5;
        [SerializeField, Range(0, 100), InspectorName("Samoakceptacja")] int selfAcceptance;
        [SerializeField, Range(0, 100), InspectorName("Siła")] int strength = 20;
        [SerializeField, Range(0, 100), InspectorName("Zdrowie")] int health = 12;
        [SerializeField, Range(0, 100), InspectorName("Energia")] int energy = 15;

        internal static GameState CreateInitialState()
        {
            var state = new GameState();
            var player = Instance;
            if (!player) return state;
            state.SetStat(StatType.Samopoczucie, player.mood);
            state.SetStat(StatType.Kondycja, player.fitness);
            state.SetStat(StatType.Samoakceptacja, player.selfAcceptance);
            state.SetStat(StatType.Sila, player.strength);
            state.SetStat(StatType.Zdrowie, player.health);
            state.SetStat(StatType.Energia, player.energy);
            return state;
        }

        public int Mood => GetStat(StatType.Samopoczucie);
        public int Fitness => GetStat(StatType.Kondycja);
        public int SelfAcceptance => GetStat(StatType.Samoakceptacja);
        public int Strength => GetStat(StatType.Sila);
        public int Health => GetStat(StatType.Zdrowie);
        public int Energy => GetStat(StatType.Energia);

        public void AddMood(int delta) => ModifyStat(StatType.Samopoczucie, delta);
        public void AddFitness(int delta) => ModifyStat(StatType.Kondycja, delta);
        public void AddSelfAcceptance(int delta) => ModifyStat(StatType.Samoakceptacja, delta);
        public void AddStrength(int delta) => ModifyStat(StatType.Sila, delta);
        public void AddHealth(int delta) => ModifyStat(StatType.Zdrowie, delta);
        public void AddEnergy(int delta) => ModifyStat(StatType.Energia, delta);

        public bool HasEnoughEnergy(int cost) => Stats.HasEnoughEnergy(cost);
        public StatsManager Stats => GameManager.Instance.Stats;
        public int GetStat(StatType type) => GameManager.Instance.State.GetStat(type);
        public void ModifyStat(StatType type, int delta) => Stats.ModifyStat(type, delta);
        public bool TrySpendEnergy(int cost) => Stats.TrySpendEnergy(cost);

        private void OnEnable()
        {
            Instance = this;
        }

        private void OnDisable()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            var game = GameManager.Instance;
            if (game == null)
                game = new GameObject("GameManager").AddComponent<GameManager>();

            // Do not overwrite an existing campaign before the menu can load it.
            if (game.State == null && !MenuManager.IsMenuOrPauseOpen)
            {
                if (SaveManager.HasSave()) game.ContinueGame();
                else game.StartNewGame();
            }
        }
    }

    // GameState dziedziczy pole stats, żeby zachować format dotychczasowych zapisów.
    [System.Serializable]
    public abstract class PlayerStatValues
    {
        [Header("6 Głównych Statystyk (0-100)")]
        // Samopoczucie: 10, Kondycja: 5, Samoakceptacja: 0, Siła: 20, Zdrowie: 12, Energia: 15
        public int[] stats = new int[6] { 10, 5, 0, 20, 12, 15 };

        // --- Statystyki (0-100) ---

        public int GetStat(StatType type) => stats[(int)type];

        public void SetStat(StatType type, int value)
        {
            stats[(int)type] = Mathf.Clamp(value, 0, 100);
        }

        public void AddStat(StatType type, int delta)
        {
            SetStat(type, GetStat(type) + delta);
        }
    }
}
