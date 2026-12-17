using System;
using UnityEngine;
using OneHundredDays.Core;

namespace OneHundredDays.Systems
{
    public class StoryManager : MonoBehaviour
    {
        private GameState state;

        public void Initialize(GameState gameState)
        {
            state = gameState;
        }

        public void RecordChoiceDirection(int rawDirection, bool isRestAction = false)
        {
            if (state == null) return;

            int finalDirection = rawDirection;

            if (isRestAction)
            {
                if (state.GetStat(StatType.Energia) <= 25 || state.isSick)
                {
                    finalDirection = 1;
                }
            }

            state.pathScore = Mathf.Clamp(state.pathScore + finalDirection, -300, 300);

            DayRecord todayRecord = GetOrCreateTodayRecord();
            todayRecord.direction = Mathf.Clamp(todayRecord.direction + finalDirection, -1, 1);
        }

        public DayRecord GetOrCreateTodayRecord()
        {
            DayRecord record = state.history.Find(r => r.day == state.day);
            if (record == null)
            {
                record = new DayRecord { day = state.day, direction = 0, notebookLine = "" };
                state.history.Add(record);
            }
            return record;
        }

        public EndingType EvaluateEnding()
        {
            if (state == null) return EndingType.B_PozostanieWMiejscu;

            float stan = (
                state.GetStat(StatType.Samopoczucie) +
                state.GetStat(StatType.Kondycja) +
                state.GetStat(StatType.Sila) +
                state.GetStat(StatType.Zdrowie) +
                state.GetStat(StatType.Energia) +
                state.GetRelationsStat() +
                (2 * state.GetStat(StatType.Samoakceptacja))
            ) / 8f;

            float droga = (state.pathScore + 300f) / 6f;

            int p24Bonus = (state.GetFact("P24_constructive") == 1) ? 25 : 0;
            float momenty = Mathf.Min(100f, (15f * state.resilience) + p24Bonus);

            float totalScore = (0.4f * stan) + (0.4f * droga) + (0.2f * momenty);

            int selfAcceptance = state.GetStat(StatType.Samoakceptacja);
            int mood = state.GetStat(StatType.Samopoczucie);
            int relations = state.GetRelationsStat();

            bool hasStrongBond = false;
            foreach (CharacterId person in Enum.GetValues(typeof(CharacterId)))
            {
                if (state.GetBond(person) >= 7)
                {
                    hasStrongBond = true;
                    break;
                }
            }

            EndingType result;

            if (totalScore < 38f || (mood < 25 && relations < 25))
            {
                result = EndingType.A_PograzanieSie;
            }
            else if (totalScore >= 62f && selfAcceptance >= 55 && hasStrongBond)
            {
                result = EndingType.C_OsiagniecieCelu;
            }
            else if (totalScore >= 62f && selfAcceptance < 55)
            {
                result = EndingType.B2_FormaBezSpokoju;
            }
            else
            {
                result = EndingType.B_PozostanieWMiejscu;
            }

            SaveEndingToProfile(result);
            Debug.Log($"[StoryManager] Finał Dnia 100 -> Wynik: {totalScore:F1} => Zakończenie: {result}");
            return result;
        }

        private void SaveEndingToProfile(EndingType ending)
        {
            PlayerProfile profile = SaveManager.LoadProfile();
            string endingKey = ending.ToString();

            if (!profile.unlockedEndings.Contains(endingKey))
                profile.unlockedEndings.Add(endingKey);

            if (state.history.Count > 0)
            {
                string lastEntry = state.history[state.history.Count - 1].notebookLine;
                if (!string.IsNullOrEmpty(lastEntry))
                    profile.lastNotebookEntryForNGPlus = lastEntry;
            }

            SaveManager.SaveProfile(profile);
        }
    }
}
