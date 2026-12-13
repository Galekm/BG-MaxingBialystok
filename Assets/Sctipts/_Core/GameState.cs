using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneHundredDays.Core
{
    [Serializable]
    public class GameState
    {
        [Header("Wersja i postęp czasu")]
        public int saveVersion = 1;
        public int day = 1; // 1 - 100 (1 marca - 8 czerwca)
        public DayPhase currentPhase = DayPhase.Poranek;
        public int energy = 3; // 1 - 5

        [Header("Statystyki (0-100) i Więzi (0-10)")]
        // Indeksy odpowiadają enumowi StatType
        public int[] stats = new int[6] { 15, 40, 35, 20, 10, 20 };
        // Indeksy odpowiadają enumowi CharacterId (Kuba: 5, Bartek: 0, Mama: 6, Natalia: 0)
        public int[] bonds = new int[4] { 5, 0, 6, 0 };

        [Header("Ukryte liczniki i wynik drogi")]
        public int pathScore = 0; // Zakres -300 do +300
        public int overloadCounter = 0; // Licznik przeciążenia (warunek kontuzji >= 4)
        public int resilience = 0; // Konstruktywnie rozwiązane przeszkody (W6)
        public bool isFatigued = false; // Flaga Przemęczenie na następny dzień

        [Header("Pamięć gry (Fakty, Echa, Historia)")]
        public List<FactEntry> facts = new List<FactEntry>();
        public List<ScheduledEcho> echoes = new List<ScheduledEcho>();
        public List<DayRecord> history = new List<DayRecord>();
        public string[] lastPlan = new string[3]; // ID opcji ze slotów A, B, C
        public int rngSeed;

        // Szybki słownik w pamięci RAM (przepisywany do listy facts przed zapisem)
        [NonSerialized] private Dictionary<string, int> factCache;

        public GameState()
        {
            rngSeed = Environment.TickCount;
        }

        // --- Metody dostępu do Statystyk i Więzi ---

        public int GetStat(StatType type) => stats[(int)type];

        public void SetStat(StatType type, int value)
        {
            stats[(int)type] = Mathf.Clamp(value, 0, 100);
        }

        public void AddStat(StatType type, int delta)
        {
            SetStat(type, GetStat(type) + delta);
        }

        public int GetBond(CharacterId character) => bonds[(int)character];

        public void SetBond(CharacterId character, int value)
        {
            bonds[(int)character] = Mathf.Clamp(value, 0, 10);
        }

        public void AddBond(CharacterId character, int delta)
        {
            SetBond(character, GetBond(character) + delta);
        }

        // Wyliczana dynamicznie: średnia Więzi z 4 bliskich * 10 (skala 0-100)
        public int GetRelationsStat()
        {
            int sum = bonds[0] + bonds[1] + bonds[2] + bonds[3];
            return Mathf.RoundToInt((sum / 4f) * 10f);
        }

        // --- Metody obsługi Faktów (flagi 0/1 oraz liczniki) ---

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

        // Wywoływane przez SaveManager tuż przed zapisem JSON
        public void PrepareForSerialization()
        {
            if (factCache == null) return;
            facts.Clear();
            foreach (var kvp in factCache)
            {
                facts.Add(new FactEntry { key = kvp.Key, value = kvp.Value });
            }
        }

        // Wywoływane przez SaveManager tuż po wczytaniu JSON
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
        public string causeText; // Tekst na turkusowej pieczątce Echa
    }

    [Serializable]
    public class DayRecord
    {
        public int day;
        public int direction; // +1 budujący, 0 neutralny, -1 zaniedbujący (kolor na Mapie 100 dni)
        public string notebookLine;
        public List<int> echoCauseDays = new List<int>(); // Nici łączące przyczyny ze skutkiem
    }
}
