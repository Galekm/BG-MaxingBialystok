using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneHundredDays.Core
{
    public enum Outcome { Win, Loss, Skip }

    [Serializable]
    public class ObstacleProgress
    {
        public int nextDay, checkedDay;
        public string pending;
        public List<Entry> history = new List<Entry>();

        [Serializable]
        public struct Entry
        {
            public string id;
            public int day;
            public Outcome result;
        }
    }

    [CreateAssetMenu(menuName = "Obstacles/New Obstacle")]
    public sealed class ObstacleData : ScriptableObject
    {
        [Serializable]
        public class Condition
        {
            public StatType stat;
            [Range(0,100)] public int min, max = 100;
        }

        [Serializable]
        public class Effect
        {
            public StatType stat;
            [Tooltip("Zmiana na jeden poziom trudności. Kara ma znak minus.")]
            public int win = 2, skip = -2;
            public bool customLoss;
            public int loss = -1;

            public int Delta(Outcome result, int level)
            {
                if (result == Outcome.Win) return win * level;
                if (result == Outcome.Skip) return skip * level;
                return customLoss ? loss * level : skip * level / 2;
            }
        }

        [SerializeField] string id;
        public string Id => id;
        [TextArea] public string description = "Co robisz?";
        [TextArea(1, 5)] public string skip = "Odpuszczam", fight = "Podejmuję próbę";

        [Serializable]
        public class ExtraChoice
        {
            [TextArea(1, 5), Tooltip("Pusta etykieta ukrywa opcję.")]
            public string label;
            [Tooltip("Puste pole oznacza odpuszczenie. Przypisz minigrę, aby podjąć próbę.")]
            public MinigameBase minigame;
        }

        public ExtraChoice option3 = new ExtraChoice();
        public ExtraChoice option4 = new ExtraChoice();

        [Header("Dźwięki wyboru")]
        public AudioClip moveSound;
        public AudioClip confirmSound;
        [Range(0f, 1f)] public float choiceVolume = 1f;

        [Header("Wydarzenie")]
        public MinigameBase minigamePrefab;
        [Range(1,5)] public int difficulty = 1;
        [Min(0)] public int storyDay;
        [Min(1)] public int firstDay = 1, lastDay = 100, weight = 1;
        [Min(0)] public int cooldown = 10;
        public bool once, positive;
        public string[] excludedScenes = Array.Empty<string>();
        public Condition[] conditions = Array.Empty<Condition>();
        public Effect[] effects = { new Effect() };

        public bool Eligible(GameState state, string scene)
        {
            int day = state.day;
            if (!minigamePrefab || string.IsNullOrEmpty(id) || day < firstDay || day > lastDay ||
                (storyDay != 0 && day != storyDay) || Array.IndexOf(excludedScenes, scene) >= 0)
                return false;
            foreach (var c in conditions)
            {
                int value = state.GetStat(c.stat);
                if (value < c.min || value > c.max) return false;
            }
            return !state.obstacles.history.Exists(h => h.id == id && (once || day - h.day < cooldown));
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            string path = UnityEditor.AssetDatabase.GetAssetPath(this);
            if (!string.IsNullOrEmpty(path)) id = UnityEditor.AssetDatabase.AssetPathToGUID(path);
        }
#endif
    }
}
