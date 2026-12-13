using System;
using System.Collections.Generic;
using UnityEngine;
using OneHundredDays.Core;
using OneHundredDays.Data;

namespace OneHundredDays.Systems
{
    public class ConsequenceManager : MonoBehaviour
    {
        public event Action<ScheduledEcho> OnEchoTriggered;

        private GameState state;
        private System.Random rng;

        public void Initialize(GameState gameState)
        {
            state = gameState;
            // Deterministyczne ziarno z zapisu gry (wczytanie zapisu daje te same terminy Ech)
            rng = new System.Random(state.rngSeed);
        }

        // Planuje nowe Echo na przyszły dzień (wywoływane przez EffectRunner)
        public void Schedule(Effect effect)
        {
            if (state == null || effect == null) return;

            int min = Mathf.Max(1, effect.delayMin);
            int max = Mathf.Max(min, effect.delayMax);
            int delay = rng.Next(min, max + 1);

            int due = state.day + delay;
            string causeLabel = string.IsNullOrEmpty(effect.echoCause)
                ? $"dzień {state.day}"
                : $"dzień {state.day} · {effect.echoCause}";

            var newEcho = new ScheduledEcho
            {
                eventId = effect.key,
                dueDay = due,
                latestDay = due + 3, // Maksymalne przesunięcie o 3 dni z GDD
                causeDay = state.day,
                causeText = causeLabel
            };

            state.echoes.Add(newEcho);
            Debug.Log($"[ConsequenceManager] Zaplanowano Echo '{newEcho.eventId}' na dzień {due} (przyczyna: {causeLabel})");
        }

        // Rano: usuwa przeterminowane Echa, zwraca te, które przypadają na dzisiejszy dzień
        public List<ScheduledEcho> TakeDueEchoes(int today)
        {
            if (state == null) return new List<ScheduledEcho>();

            // Usuwamy Echa, których okno ważności minęło
            int removed = state.echoes.RemoveAll(e => e.latestDay < today);
            if (removed > 0)
            {
                Debug.Log($"[ConsequenceManager] Przepadło przeterminowanych Ech: {removed}");
            }

            return state.echoes.FindAll(e => e.dueDay <= today);
        }

        // Wywoływane, gdy Echo zostało odpalone graczowi (rejestruje nić na Mapie 100 dni i w profilu)
        public void TriggerEcho(ScheduledEcho echo, DayRecord todayRecord = null)
        {
            if (state == null || echo == null) return;

            state.echoes.Remove(echo);

            // Zapisujemy połączenie dni na Mapie 100 dni
            if (todayRecord != null && !todayRecord.echoCauseDays.Contains(echo.causeDay))
            {
                todayRecord.echoCauseDays.Add(echo.causeDay);
            }

            // Rejestrujemy odkrytą nić w profilu gracza (do licznika X/35 w Menu Głównym)
            RegisterDiscoveredEchoInProfile(echo.eventId);

            OnEchoTriggered?.Invoke(echo);
        }

        // Wywoływane po cichu, gdy gracz w międzyczasie naprawił swój błąd i warunki Echa przestały być spełnione
        public void CancelEchoSilently(ScheduledEcho echo)
        {
            if (state == null || echo == null) return;
            state.echoes.Remove(echo);
            Debug.Log($"[ConsequenceManager] Echo '{echo.eventId}' zniknęło po cichu (warunki przestały być spełnione).");
        }

        private void RegisterDiscoveredEchoInProfile(string echoEventId)
        {
            if (string.IsNullOrEmpty(echoEventId)) return;

            PlayerProfile profile = SaveManager.LoadProfile();
            if (!profile.discoveredEchoIds.Contains(echoEventId))
            {
                profile.discoveredEchoIds.Add(echoEventId);
                SaveManager.SaveProfile(profile);
            }
        }
    }
}
