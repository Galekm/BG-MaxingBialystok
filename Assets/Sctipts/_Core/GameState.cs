using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneHundredDays.Core
{
    [Serializable]
    public class GameState
    {
        [Header("Wersja i czas (100 dni do 30. urodzin)")]
        public int saveVersion = 3;
        public int day = 1; // 1 - 100
        public DayPhase currentPhase = DayPhase.Poranek;

        [Header("6 Głównych Statystyk (0-100)")]
        // Samopoczucie: 10, Kondycja: 5, Samoakceptacja: 0, Siła: 20, Zdrowie: 12, Energia: 15
        public int[] stats = new int[6] { 10, 5, 0, 20, 12, 15 };

        [Header("Budżet i parametry Adama")]
        public int money = 1800;          // 1800 zł na przeżycie miesiąca
        public float currentWeight = 90f; // Start: 90 kg (wzrost 1,79 m)
        public int skippedObstaclesCount = 0; // Licznik ominiętych przeszkód (przywołuje mentora Gigi)

        [Header("Relacje z postaciami (0-10)")]
        public int[] bonds = new int[8] { 5, 0, 7, 5, 0, 0, 0, 0 };

        [Header("Stany fizyczne i liczniki")]
        public int pathScore = 0;
        public int overloadCounter = 0;   // Ryzyko kontuzji przy zbyt ciężkim treningu
        public int resilience = 0;        // Wytrwałość i wygrane minigry w przeszkodach
        public bool isInjured = false;    // Kontuzja (obniża Kondycję i Zdrowie)
        public bool isSick = false;       // Choroba (chwilowo zmniejsza Zdrowie)
        public bool grandmaVisitUnlocked = false; // Odblokowane telefonem w sobotę

        [Header("Pamięć gry (Fakty, Echa, Historia)")]
        public List<FactEntry> facts = new List<FactEntry>();
        public List<ScheduledEcho> echoes = new List<ScheduledEcho>();
        public List<DayRecord> history = new List<DayRecord>();
        public string[] lastPlan = new string[3];
        public int rngSeed;

        [NonSerialized] private Dictionary<string, int> factCache;

        public GameState()
        {
            rngSeed = Environment.TickCount;
        }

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

        // --- Relacje (0-10) ---

        public int GetBond(CharacterId character) => bonds[(int)character];

        public void SetBond(CharacterId character, int value)
        {
            bonds[(int)character] = Mathf.Clamp(value, 0, 10);
        }

        public void AddBond(CharacterId character, int delta)
        {
            SetBond(character, GetBond(character) + delta);
        }

        public int GetRelationsStat()
        {
            // Średnia z kluczowych relacji (Piotrula, Kasia, Babcia Bogusia)
            int sum = bonds[(int)CharacterId.Piotrula] + bonds[(int)CharacterId.Kasia] + bonds[(int)CharacterId.BabciaBogusia];
            return Mathf.RoundToInt((sum / 3f) * 10f);
        }

        // --- Fakty ---

        private void EnsureFactCache()
        {
            if (factCache != null) return;
            factCache = new Dictionary<string, int>();
            foreach (var entry in facts)
            {
                if (!string.IsNullOrEmpty(entry.key))
                    factCache[entry.key] = entry.value;
            }
        }

        public int GetFact(string key, int defaultValue = 0)
        {
            EnsureFactCache();
            return factCache.TryGetValue(key, out int val) ? val : defaultValue;
        }

        public void SetFact(string key, int value)
        {
            EnsureFactCache();
            factCache[key] = value;
        }

        public void AddFact(string key, int delta)
        {
            SetFact(key, GetFact(key) + delta);
        }

        public void PrepareForSerialization()
        {
            if (factCache == null) return;
            facts.Clear();
            foreach (var kvp in factCache)
            {
                facts.Add(new FactEntry { key = kvp.Key, value = kvp.Value });
            }
        }

        public void OnAfterDeserialization()
        {
            factCache = null;
            EnsureFactCache();
        }
    }

    [Serializable]
    public class FactEntry
    {
        public string key;
        public int value;
    }

    [Serializable]
    public class ScheduledEcho
    {
        public string eventId;
        public int dueDay;
        public int latestDay;
        public int causeDay;
        public string causeText;
    }

    [Serializable]
    public class DayRecord
    {
        public int day;
        public int direction;
        public string notebookLine;
        public List<int> echoCauseDays = new List<int>();
    }
}
