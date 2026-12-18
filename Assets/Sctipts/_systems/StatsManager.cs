using System;
using UnityEngine;
using OneHundredDays.Core;

namespace OneHundredDays.Systems
{
    public class StatsManager : MonoBehaviour
    {
        public event Action OnStatsChanged;
        public event Action<int> OnMoneyChanged;
        public event Action OnMentorGigiTriggered;

        private GameState state;

        private const string FactDaysWithoutCardio = "sys_days_no_cardio";
        private const string FactDaysWithoutStrength = "sys_days_no_strength";
        private const string FactDisciplineStreak = "sys_discipline_streak";
        private const string FactGoodSleepQuality = "sys_good_sleep";
        private const string FactGoodDietToday = "sys_good_diet";

        public void Initialize(GameState gameState)
        {
            state = gameState;
        }

        // --- 1. Obsługa Energii (najważniejsza statystyka) ---

        public bool HasEnoughEnergy(int requiredEnergy)
        {
            if (state == null) return false;
            return state.GetStat(StatType.Energia) >= requiredEnergy;
        }

        public bool TrySpendEnergy(int cost)
        {
            if (!HasEnoughEnergy(cost))
            {
                Debug.LogWarning($"[StatsManager] Za mało Energii ({state.GetStat(StatType.Energia)}/{cost})!");
                return false;
            }

            ModifyStat(StatType.Energia, -cost);
            return true;
        }

        public void ProcessMorningEnergyRecovery()
        {
            if (state == null) return;

            int recovery = 15; // Baza poranna

            if (state.GetFact(FactGoodSleepQuality) == 1)
            {
                recovery += 10;
                state.SetFact(FactGoodSleepQuality, 0);
            }
            else
            {
                recovery -= 5; // Złe czynności przed snem
            }

            if (state.GetFact(FactGoodDietToday) == 1)
            {
                recovery += 5;
                state.SetFact(FactGoodDietToday, 0);
            }

            if (state.isSick) recovery -= 8;
            if (state.GetStat(StatType.Zdrowie) < 20) recovery -= 5;

            ModifyStat(StatType.Energia, recovery);
        }

        // --- 2. Budżet miesięczny (1800 zł) ---

        public bool CanAfford(int amount) => state != null && state.money >= amount;

        public void SpendMoney(int amount)
        {
            if (state == null) return;
            state.money -= amount;
            OnMoneyChanged?.Invoke(state.money);
        }

        public void AddMoney(int amount)
        {
            if (state == null) return;
            state.money += amount;
            OnMoneyChanged?.Invoke(state.money);
        }

        // Wywoływane co 30 dni (rozliczenie miesiąca z dokumentu)
        private void ProcessMonthlyBudgetBalance()
        {
            if (state.money < 0)
            {
                // Adam musiał sprzedać akcje, żeby spiąć budżet -> spadek samopoczucia
                ModifyStat(StatType.Samopoczucie, -6);
                Debug.Log("[Budżet] Deficyt na koniec miesiąca! Adam musiał sprzedać akcje (-6 Samopoczucie).");
            }
            else if (state.money > 0)
            {
                // Zostały oszczędności na koniec miesiąca -> wzrost samopoczucia
                ModifyStat(StatType.Samopoczucie, +4);
                Debug.Log("[Budżet] Dodatni bilans miesiąca (+4 Samopoczucie).");
            }

            // Wypłata na kolejny miesiąc po opłaceniu rachunków (+1800 zł)
            AddMoney(1800);
        }

        // --- 3. Mechanika Przeszkód i Mentora Gigi ---

        public void ResolveObstacle(bool foughtAndWon, int difficultyLevel = 1)
        {
            if (state == null) return;

            if (foughtAndWon)
            {
                // Walka i wygrana minigierka: nagrody do statystyk, reset uników
                state.skippedObstaclesCount = 0;
                state.resilience += 1;
                ModifyStat(StatType.Samopoczucie, 3 * difficultyLevel);
                ModifyStat(StatType.Samoakceptacja, 2 * difficultyLevel);
                RegisterDisciplineKept(true);
            }
            else
            {
                // Ominięcie przeszkody: kara tym większa, im cięższa przeszkoda
                state.skippedObstaclesCount += 1;
                ModifyStat(StatType.Samopoczucie, -3 * difficultyLevel);
                ModifyStat(StatType.Samoakceptacja, -2 * difficultyLevel);
                RegisterDisciplineKept(false);

                // Jeśli gracz nadmiernie unika przeszkód, pojawia się mentor Gigi
                if (state.skippedObstaclesCount >= 2)
                {
                    OnMentorGigiTriggered?.Invoke();
                }
            }
        }

        // --- 4. Modyfikacja Statystyk i Kontuzje ---

        public void ModifyStat(StatType type, int delta)
        {
            if (state == null || delta == 0) return;

            state.AddStat(type, delta);

            if (delta > 0)
            {
                if (type == StatType.Kondycja) state.SetFact(FactDaysWithoutCardio, 0);
                if (type == StatType.Sila) state.SetFact(FactDaysWithoutStrength, 0);
            }

            OnStatsChanged?.Invoke();
        }

        public void ModifyBond(CharacterId character, int delta)
        {
            if (state == null || delta == 0) return;
            state.AddBond(character, delta);

            if (delta > 0)
                state.AddStat(StatType.Samopoczucie, 1);

            OnStatsChanged?.Invoke();
        }

        public void RegisterDisciplineKept(bool kept)
        {
            if (state == null) return;

            if (kept)
            {
                int streak = state.GetFact(FactDisciplineStreak) + 1;
                state.SetFact(FactDisciplineStreak, streak);

                if (streak % 3 == 0)
                {
                    state.AddStat(StatType.Samoakceptacja, 2);
                    state.AddStat(StatType.Samopoczucie, 2);
                }
            }
            else
            {
                state.SetFact(FactDisciplineStreak, 0);
                state.AddStat(StatType.Samopoczucie, -2);
                state.AddStat(StatType.Samoakceptacja, -1);
            }

            OnStatsChanged?.Invoke();
        }

        public void TriggerInjury(int severity = 5)
        {
            if (state == null) return;
            state.isInjured = true;
            ModifyStat(StatType.Kondycja, -severity);
            ModifyStat(StatType.Zdrowie, -severity);
            ModifyStat(StatType.Samopoczucie, -3);
        }

        // --- 5. Koniec Dnia ---

        public void EndOfDay()
        {
            if (state == null) return;

            // Niska Energia i Zdrowie obniżają Samopoczucie oraz Siłę
            if (state.GetStat(StatType.Energia) < 15 || state.GetStat(StatType.Zdrowie) < 15)
            {
                state.AddStat(StatType.Samopoczucie, -2);
                state.AddStat(StatType.Sila, -1);
            }

            // Brak treningów cardio obniża Kondycję
            int noCardio = state.GetFact(FactDaysWithoutCardio) + 1;
            state.SetFact(FactDaysWithoutCardio, noCardio);
            if (noCardio >= 3) state.AddStat(StatType.Kondycja, -1);

            // Brak treningów siłowych obniża Siłę
            int noStrength = state.GetFact(FactDaysWithoutStrength) + 1;
            state.SetFact(FactDaysWithoutStrength, noStrength);
            if (noStrength >= 4) state.AddStat(StatType.Sila, -1);

            // Choroba tymczasowo zmniejsza Zdrowie
            if (state.isSick) state.AddStat(StatType.Zdrowie, -2);

            // Widoczne postępy fizyczne podnoszą Samoakceptację
            if (state.GetStat(StatType.Sila) >= 40 && state.GetStat(StatType.Kondycja) >= 35)
            {
                state.AddStat(StatType.Samoakceptacja, 1);
            }

            // Rozliczenie miesięcznego budżetu (co 30 dni)
            if (state.day % 30 == 0)
            {
                ProcessMonthlyBudgetBalance();
            }

            OnStatsChanged?.Invoke();
        }

        public void SetSleepQuality(bool goodSleep) => state?.SetFact(FactGoodSleepQuality, goodSleep ? 1 : 0);
        public void SetDietQuality(bool goodDiet) => state?.SetFact(FactGoodDietToday, goodDiet ? 1 : 0);

    }
}
