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

        // Właściwości pomocnicze do łatwego sprawdzania dat i wydarzeń cyklicznych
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

        // --- Rozpoczęcie nowego dnia (Faza 1: Poranek) ---
        public void StartDay()
        {
            if (state == null) return;

            // 1. Obliczamy poranną Energię (1-5)
            statsManager.CalculateMorningEnergy();

            // 2. Tworzymy wpis w historii pod Mapę 100 dni
            storyManager.GetOrCreateTodayRecord();

            // 3. Autozapis na początku każdego dnia (zgodnie z GDD)
            SaveManager.SaveGame(state);

            // 4. Pobieramy dzisiejsze Echa z ConsequenceManager
            List<ScheduledEcho> dueEchoes = consequenceManager.TakeDueEchoes(state.day);

            SetPhase(DayPhase.Poranek);
            OnDayStarted?.Invoke(state.day);

            if (dueEchoes.Count > 0)
            {
                OnMorningEchoesReady?.Invoke(dueEchoes);
            }

            Debug.Log($"[DayManager] Rozpoczęto Dzień {state.day}/100 ({GetFormattedCalendarDate()}) | Energia: {state.energy}/5");
        }

        // --- Przechodzenie między fazami dnia ---
        public void AdvancePhase()
        {
            if (state == null) return;

            switch (state.currentPhase)
            {
                case DayPhase.Poranek:
                    SetPhase(DayPhase.PlanDnia);
                    break;

                case DayPhase.PlanDnia:
                    SetPhase(DayPhase.Wykonanie);
                    // Jeśli to dzień Lustra (10, 20, 30... 90), powiadamiamy UI/EventManager
                    if (IsMirrorDay)
                        OnMirrorSceneTriggered?.Invoke();
                    break;

                case DayPhase.Wykonanie:
                    SetPhase(DayPhase.Wieczor);
                    break;

                case DayPhase.Wieczor:
                    // Przeliczamy 8 reguł końca dnia (spadki za zaniedbanie, monotonia, niedziele)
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

        // --- Zakończenie dnia i przejście do kolejnego (lub finału w Dniu 100) ---
        public void CompleteDayAndGoNext(string eveningNotebookLine = "")
        {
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

        // Zwraca dokładną datę kalendarzową gry (Dzień 1 = 1.03, Dzień 100 = 8.06)
        public string GetFormattedCalendarDate()
        {
            DateTime startDate = new DateTime(2026, 3, 1);
            DateTime currentDate = startDate.AddDays(CurrentDay - 1);
            return currentDate.ToString("dd.MM");
        }
    }
}
