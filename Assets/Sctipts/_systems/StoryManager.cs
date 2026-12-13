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

        // Rejestruje kierunek wyboru gracza (+1, 0, -1) pod wynik drogi i kolor dnia na Mapie 100 dni
        public void RecordChoiceDirection(int rawDirection, bool isRestAction = false)
        {
            if (state == null) return;

            int finalDirection = rawDirection;

            // Reguła z rozdziału 10 GDD: Odpoczynek liczy się jako +1, gdy Energia <= 2 albo Adam jest chory
            if (isRestAction)
            {
                bool isSick = state.GetFact("is_sick") == 1 || state.GetStat(StatType.Zdrowie) < 40;
                if (state.energy <= 2 || isSick)
                {
                    finalDirection = 1;
                }
            }

            state.pathScore = Mathf.Clamp(state.pathScore + finalDirection, -300, 300);

            // Aktualizujemy kierunek bieżącego dnia w historii (dla Mapy 100 dni)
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

        // --- Wyliczanie jednego z 4 zakończeń w dniu 100 (Rozdział 10 GDD) ---
        public EndingType EvaluateEnding()
        {
            if (state == null) return EndingType.B_PozostanieWMiejscu;

            // 1. Stan (40%): (Forma + Zdrowie + Nastrój + Dyscyplina + Rozwój + Relacje + 2 * Samoakceptacja) / 8
            float stan = (
                state.GetStat(StatType.Forma) +
                state.GetStat(StatType.Zdrowie) +
                state.GetStat(StatType.Nastroj) +
                state.GetStat(StatType.Dyscyplina) +
                state.GetStat(StatType.Rozwoj) +
                state.GetRelationsStat() +
                (2 * state.GetStat(StatType.Samoakceptacja))
            ) / 8f;

            // 2. Droga (40%): (pathScore + 300) / 6
            float droga = (state.pathScore + 300f) / 6f;

            // 3. Momenty (20%): min(100, 15 * resilience + 25 za konstruktywny wybór w dniu 88 [P24])
            int p24Bonus = (state.GetFact("P24_constructive") == 1) ? 25 : 0;
            float momenty = Mathf.Min(100f, (15f * state.resilience) + p24Bonus);

            // Wynik końcowy (0 - 100)
            float totalScore = (0.4f * stan) + (0.4f * droga) + (0.2f * momenty);

            int selfAcceptance = state.GetStat(StatType.Samoakceptacja);
            int mood = state.GetStat(StatType.Nastroj);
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

            // Warunki z tabeli w rozdziale 10 GDD:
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
            Debug.Log($"[StoryManager] Finał Dnia 100 -> Wynik: {totalScore:F1} (Stan:{stan:F1}, Droga:{droga:F1}, Momenty:{momenty:F1}) => Zakończenie: {result}");
            return result;
        }

        private void SaveEndingToProfile(EndingType ending)
        {
            PlayerProfile profile = SaveManager.LoadProfile();
            string endingKey = ending.ToString();

            if (!profile.unlockedEndings.Contains(endingKey))
                profile.unlockedEndings.Add(endingKey);

            // Zapisujemy ostatni wpis notatnika pod Nową Grę+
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
