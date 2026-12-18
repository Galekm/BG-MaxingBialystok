using System;
using System.Collections.Generic;
using UnityEngine;
using OneHundredDays.Systems;

namespace OneHundredDays.Core
{
    public class DayManager : MonoBehaviour
    {
        public event Action<int> OnDayStarted;
        public event Action<DayPhase> OnPhaseChanged;
        public event Action<List<ScheduledEcho>> OnMorningEchoesReady;
        public event Action OnMirrorSceneTriggered;
        public event Action OnSundaySummaryTriggered;
        public event Action<EndingType> OnGameFinished;

        private GameState state;
        private StatsManager statsManager;
        private ConsequenceManager consequenceManager;
        private StoryManager storyManager;

        public int CurrentDay => state != null ? state.day : 1;
        public DayPhase CurrentPhase => state != null ? state.currentPhase : DayPhase.Poranek;
        public bool IsSunday => CurrentDay % 7 == 0;
        public bool IsMirrorDay => CurrentDay % 10 == 0 && CurrentDay < 100;

        public void Initialize(
            GameState gameState,
            StatsManager stats,
            ConsequenceManager consequences,
            StoryManager story)
        {
            state = gameState;
            statsManager = stats;
            consequenceManager = consequences;
            storyManager = story;
        }

        public void StartDay()
        {
            if (state == null) return;

            if (state.day > 1) statsManager.ProcessMorningEnergyRecovery();
            storyManager.GetOrCreateTodayRecord();


            List<ScheduledEcho> dueEchoes = consequenceManager.TakeDueEchoes(state.day);

            SetPhase(DayPhase.Poranek);
            ObstacleManager.Instance?.Schedule(state);
            SaveManager.SaveGame(state);
            OnDayStarted?.Invoke(state.day);

            if (dueEchoes.Count > 0)
            {
                OnMorningEchoesReady?.Invoke(dueEchoes);
            }

            Debug.Log($"[DayManager] Rozpoczęto Dzień {state.day}/100 ({GetFormattedCalendarDate()}) | Energia: {state.GetStat(StatType.Energia)}/100 | Budżet: {state.money} zł");
        }

        public void AdvancePhase()
        {
            if (ObstacleManager.Active) return;
            if (state == null) return;

            switch (state.currentPhase)
            {
                case DayPhase.Poranek:
                    SetPhase(DayPhase.PlanDnia);
                    break;

                case DayPhase.PlanDnia:
                    SetPhase(DayPhase.Wykonanie);
                    if (IsMirrorDay)
                        OnMirrorSceneTriggered?.Invoke();
                    break;

                case DayPhase.Wykonanie:
                    SetPhase(DayPhase.Wieczor);
                    break;

                case DayPhase.Wieczor:
                    statsManager.EndOfDay();
                    SetPhase(DayPhase.Podsumowanie);

                    if (IsSunday)
                        OnSundaySummaryTriggered?.Invoke();
                    break;

                case DayPhase.Podsumowanie:
                    CompleteDayAndGoNext();
                    break;
            }
        }

        public void SetPhase(DayPhase newPhase)
        {
            if (state == null) return;
            state.currentPhase = newPhase;
            OnPhaseChanged?.Invoke(newPhase);
        }

        public void CompleteDayAndGoNext(string eveningNotebookLine = "")
        {
            if (ObstacleManager.Active) return;
            if (state == null) return;

            if (!string.IsNullOrEmpty(eveningNotebookLine))
            {
                DayRecord record = storyManager.GetOrCreateTodayRecord();
                record.notebookLine = eveningNotebookLine;
            }

            if (state.day >= 100)
            {
                EndingType ending = storyManager.EvaluateEnding();
                SaveManager.SaveGame(state);
                OnGameFinished?.Invoke(ending);
                return;
            }

            state.day++;
            StartDay();
        }

        public string GetFormattedCalendarDate()
        {
            DateTime startDate = new DateTime(2026, 3, 1);
            DateTime currentDate = startDate.AddDays(CurrentDay - 1);
            return currentDate.ToString("dd.MM");
        }
    }
}
