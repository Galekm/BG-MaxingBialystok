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
            state = gameState ?? throw new ArgumentNullException(nameof(gameState));
            OnStatsChanged?.Invoke();
        }

        // --- 1. Obsługa Energii (najważniejsza statystyka) ---

        public bool HasEnoughEnergy(int requiredEnergy)
        {
            if (state == null || requiredEnergy < 0) return false;
            return state.GetStat(StatType.Energia) >= requiredEnergy;
        }

        public bool TrySpendEnergy(int cost)
        {
            if (state == null || cost < 0) return false;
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

            if (state.GetFact("sys_recovered_day") == state.day) return;
            state.SetFact("sys_recovered_day", state.day);
            RecoverTemporaryEffects();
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

            int scale = foughtAndWon ? difficultyLevel : -difficultyLevel;
            ModifyStat(StatType.Samopoczucie, 3 * scale);
            ModifyStat(StatType.Samoakceptacja, 2 * scale);
            RecordObstacleChoice(foughtAndWon);
        }

        // Rewards are applied separately so custom events never pay twice.
        public void RecordObstacleChoice(bool won)
        {
            if (state == null) return;
            if (won)
            {
                state.skippedObstaclesCount = 0;
                state.resilience++;
            }
            else state.skippedObstaclesCount++;

            RegisterDisciplineKept(won);
            if (!won && state.skippedObstaclesCount >= 2)
                OnMentorGigiTriggered?.Invoke();
        }

        // --- 4. Modyfikacja Statystyk i Kontuzje ---

        // Bez efektów treningu przy ręcznym ustawianiu wartości.
        public void SetStat(StatType type, int value)
        {
            if (state == null) return;
            int before = state.GetStat(type);
            state.SetStat(type, value);
            if (state.GetStat(type) != before) OnStatsChanged?.Invoke();
        }

        public void ModifyStat(StatType type, int delta)
        {
            if (state == null || delta == 0) return;

            state.AddStat(type, delta);

            if (delta > 0)
            {
                if (type == StatType.Kondycja) state.SetFact(FactDaysWithoutCardio, -1);
                if (type == StatType.Sila) state.SetFact(FactDaysWithoutStrength, -1);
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

        public void RegisterSleep(bool sufficientHours, bool goodQuality)
        {
            state.SetFact(FactGoodSleepQuality, sufficientHours && goodQuality ? 1 : 0);
            if (!sufficientHours) ModifyStat(StatType.Energia, -3);
            if (!goodQuality) ModifyStat(StatType.Energia, -2);
        }

        // Posiłki z własnymi efektami (np. pizza) ustawiają tylko bonus na poranek.
        public void SetDietQuality(bool goodQuality)
        {
            if (state == null) return;
            state.SetFact(FactGoodDietToday, goodQuality ? 1 : 0);
        }

        public void RegisterDiet(bool balanced, bool enoughCalories)
        {
            SetDietQuality(balanced && enoughCalories);
            ModifyStat(StatType.Zdrowie, balanced ? 2 : -2);
            if (!balanced) ModifyStat(StatType.Energia, -2);
            if (!enoughCalories) ModifyStat(StatType.Energia, -4);
        }

        public void RegisterTravel(bool active)
        {
            ModifyStat(StatType.Kondycja, active ? 1 : -1);
            if (active) RegisterActivity();
        }

        private void RegisterActivity()
        {
            state.SetFact("sys_active_day", state.day);
            ModifyStat(StatType.Zdrowie, 1);
        }

        // Poziomy 1–3. Dwa przeciążenia bez odpoczynku powodują kontuzję.
        public bool TryTrain(StatType target, int intensity)
        {
            if (state == null || state.isInjured || intensity < 1 || intensity > 3 ||
                (target != StatType.Sila && target != StatType.Kondycja)) return false;

            bool firstToday = state.GetFact("sys_training_day") != state.day;
            int cost = 4 * intensity;
            if (!TrySpendEnergy(cost)) return false;

            state.SetFact("sys_training_day", state.day);
            RegisterActivity();
            ModifyStat(target, intensity);
            if (intensity == 3)
            {
                if (++state.overloadCounter >= 2)
                {
                    state.overloadCounter = 0;
                    TriggerInjury();
                }
            }
            else
            {
                state.overloadCounter = 0;
                if (firstToday) ModifyStat(StatType.Energia, cost + 1);
            }
            return true;
        }

        public void TriggerInjury(int severity = 5, int days = 3)
        {
            if (state == null || severity <= 0 || days <= 0) return;
            state.isInjured = true;
            ApplyTemporaryLoss("injury", StatType.Zdrowie, severity, days);
            ModifyStat(StatType.Kondycja, -severity);
            TriggerHardEvent(3, days);
        }

        public void TriggerIllness(int severity = 3, int days = 2)
        {
            if (state == null || severity <= 0 || days <= 0) return;
            state.isSick = true;
            ApplyTemporaryLoss("illness", StatType.Zdrowie, severity, days);
        }

        public void TriggerHardEvent(int severity, int days = 1)
        {
            if (state == null || severity <= 0 || days <= 0) return;
            ApplyTemporaryLoss("event", StatType.Samopoczucie, severity, days);
        }

        private void ApplyTemporaryLoss(string key, StatType stat, int amount, int days)
        {
            // Zwracamy tylko faktycznie utracone punkty przy dolnym limicie 0.
            int loss = Math.Min(amount, state.GetStat(stat));
            state.AddFact("sys_loss_" + key, loss);
            string until = "sys_until_" + key;
            state.SetFact(until, Math.Max(state.GetFact(until), state.day + days));
            ModifyStat(stat, -loss);
        }

        private bool RestoreIfDue(string key, StatType stat)
        {
            string until = "sys_until_" + key;
            int day = state.GetFact(until);
            if (day <= 0 || state.day < day) return false;
            state.AddStat(stat, state.GetFact("sys_loss_" + key));
            state.SetFact("sys_loss_" + key, 0);
            state.SetFact(until, 0);
            return true;
        }

        private void RecoverTemporaryEffects()
        {
            if (RestoreIfDue("injury", StatType.Zdrowie)) state.isInjured = false;
            if (RestoreIfDue("illness", StatType.Zdrowie)) state.isSick = false;
            RestoreIfDue("event", StatType.Samopoczucie);
        }

        // --- 5. Koniec Dnia ---

        public void EndOfDay()
        {
            if (state == null) return;

            if (state.GetFact("sys_finished_day") == state.day) return;
            state.SetFact("sys_finished_day", state.day);
            if (state.GetFact("sys_training_day") != state.day) state.overloadCounter = 0;
            if (state.GetFact("sys_active_day") != state.day)
            {
                state.AddStat(StatType.Zdrowie, -1);
            }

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

    }
}
