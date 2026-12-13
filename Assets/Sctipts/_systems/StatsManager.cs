using System;
using UnityEngine;
using OneHundredDays.Core;

namespace OneHundredDays.Systems
{
    public class StatsManager : MonoBehaviour
    {
        public event Action OnStatsChanged;
        public event Action<int> OnEnergyChanged;
        public event Action<CharacterId, int> OnBondChanged;

        private GameState state;

        // Klucze wewnętrznych faktów używanych przez reguły GDD (rozdział 5)
        private const string FactDaysWithoutFitness = "sys_days_no_fitness";
        private const string FactDaysWithoutGrowth = "sys_days_no_growth";
        private const string FactDaysWithoutContact = "sys_days_no_contact";
        private const string FactActiveDaysInLast5 = "sys_active_days_5";
        private const string FactIdenticalPlanStreak = "sys_identical_streak";
        private const string FactTouchedBodyThisWeek = "sys_week_body";
        private const string FactTouchedFoodThisWeek = "sys_week_food";
        private const string FactTouchedGrowthThisWeek = "sys_week_growth";
        private const string FactTouchedSocialThisWeek = "sys_week_social";
        private const string FactPhoneNightLastNight = "sys_phone_night";

        public void Initialize(GameState gameState)
        {
            state = gameState;
        }

        // --- 1. Obliczanie Energii rano (Rozdział 4: Energia dnia) ---
        public int CalculateMorningEnergy()
        {
            if (state == null) return 3;

            int energy = 3; // Baza: 3 punkty

            int health = state.GetStat(StatType.Zdrowie);
            int mood = state.GetStat(StatType.Nastroj);

            if (health >= 60) energy += 1;
            if (mood >= 60) energy += 1;
            if (health < 30) energy -= 1;

            if (state.GetFact(FactPhoneNightLastNight) == 1)
            {
                energy -= 1;
                state.SetFact(FactPhoneNightLastNight, 0); // Resetujemy po uwzględnieniu rano
            }

            if (state.isFatigued)
            {
                energy -= 1;
                state.isFatigued = false; // Flaga Przemęczenie działa na jeden następny dzień
            }

            state.energy = Mathf.Clamp(energy, 1, 5);
            OnEnergyChanged?.Invoke(state.energy);
            return state.energy;
        }

        public void SpendEnergy(int cost)
        {
            if (state == null) return;
            // Koszt ujemny oznacza odzyskanie energii (np. Odpoczynek: -1)
            state.energy = Mathf.Clamp(state.energy - cost, 0, 5);
            OnEnergyChanged?.Invoke(state.energy);
        }

        // --- 2. Modyfikacja Statystyk z uwzględnieniem reguł GDD ---
        public void ModifyStat(StatType type, int rawDelta, bool isTrainingAction = false)
        {
            if (state == null || rawDelta == 0) return;

            int finalDelta = rawDelta;

            if (finalDelta > 0)
            {
                // Reguła 1: Brak odpoczynku osłabia trening (trening przy Energii < 2 daje połowę Formy)
                if (isTrainingAction && type == StatType.Forma && state.energy < 2)
                {
                    finalDelta = Mathf.Max(1, finalDelta / 2);
                }

                // Reguła 2: Zły nastrój gasi radość (przy Nastroju < 30 dodatni przyrost mniejszy o 1, min. 0)
                if (state.GetStat(StatType.Nastroj) < 30)
                {
                    finalDelta = Mathf.Max(0, finalDelta - 1);
                }
            }

            state.AddStat(type, finalDelta);

            // Reguła 8: Ciało to za mało (gdy Rozwój i Relacje < 30, Samoakceptacja nie przekroczy 40)
            EnforceSelfAcceptanceCap();

            // Aktualizacja liczników aktywności pod reguły końca dnia
            if (finalDelta > 0)
            {
                if (type == StatType.Forma)
                {
                    state.SetFact(FactDaysWithoutFitness, 0);
                    state.SetFact(FactTouchedBodyThisWeek, 1);
                }
                else if (type == StatType.Rozwoj)
                {
                    state.SetFact(FactDaysWithoutGrowth, 0);
                    state.SetFact(FactTouchedGrowthThisWeek, 1);
                }
            }

            OnStatsChanged?.Invoke();
        }

        public void ModifyBond(CharacterId character, int delta)
        {
            if (state == null || delta == 0) return;

            state.AddBond(character, delta);

            if (delta > 0)
            {
                state.SetFact(FactDaysWithoutContact, 0);
                state.SetFact(FactTouchedSocialThisWeek, 1);
            }

            EnforceSelfAcceptanceCap();
            OnBondChanged?.Invoke(character, state.GetBond(character));
            OnStatsChanged?.Invoke();
        }

        public void MarkFoodChoiceMade()
        {
            state?.SetFact(FactTouchedFoodThisWeek, 1);
        }

        public void MarkPhysicalActivityToday()
        {
            if (state == null) return;
            state.AddFact(FactActiveDaysInLast5, 1);
        }

        public void RegisterDailyPlan(string slotA, string slotB, string slotC)
        {
            if (state == null) return;

            bool sameAsYesterday =
                state.lastPlan[0] == slotA &&
                state.lastPlan[1] == slotB &&
                state.lastPlan[2] == slotC;

            if (sameAsYesterday)
                state.AddFact(FactIdenticalPlanStreak, 1);
            else
                state.SetFact(FactIdenticalPlanStreak, 1);

            state.lastPlan[0] = slotA;
            state.lastPlan[1] = slotB;
            state.lastPlan[2] = slotC;
        }

        // --- 3. Koniec Dnia: Reguły 3, 5, 6, 7, 8 (Rozdział 5: EndOfDay) ---
        public void EndOfDay()
        {
            if (state == null) return;

            // Reguła 5: Zaniedbanie się mści (spadki po określonej liczbie dni bez postępu)
            int noFitnessDays = state.GetFact(FactDaysWithoutFitness) + 1;
            state.SetFact(FactDaysWithoutFitness, noFitnessDays);
            if (noFitnessDays >= 4)
            {
                state.AddStat(StatType.Forma, -1);
            }

            int noGrowthDays = state.GetFact(FactDaysWithoutGrowth) + 1;
            state.SetFact(FactDaysWithoutGrowth, noGrowthDays);
            if (noGrowthDays >= 7)
            {
                state.AddStat(StatType.Rozwoj, -1);
            }

            int noContactDays = state.GetFact(FactDaysWithoutContact) + 1;
            state.SetFact(FactDaysWithoutContact, noContactDays);
            if (noContactDays >= 10)
            {
                // Obniżamy więź o 1 wszystkim bliskim, jeśli przez 10 dni nie było żadnego kontaktu
                foreach (CharacterId person in Enum.GetValues(typeof(CharacterId)))
                {
                    state.AddBond(person, -1);
                }
                state.SetFact(FactDaysWithoutContact, 0);
            }

            // Reguła 6: Monotonia męczy (ten sam plan 7 dni z rzędu: Nastrój -2)
            if (state.GetFact(FactIdenticalPlanStreak) >= 7)
            {
                state.AddStat(StatType.Nastroj, -2);
                state.SetFact("monotony_triggered", 1); // Flaga dla notatnika ("Dzień świstaka")
            }
            else
            {
                state.SetFact("monotony_triggered", 0);
            }

            // Podsumowanie niedzielne (co 7 dni: dni 7, 14, 21... 98)
            if (state.day % 7 == 0)
            {
                ProcessSundayRules();
            }

            // Reguła 8: Ciało to za mało (weryfikacja limitu Samoakceptacji na koniec dnia)
            EnforceSelfAcceptanceCap();

            OnStatsChanged?.Invoke();
        }

        private void ProcessSundayRules()
        {
            // Reguła 3: Ruch poprawia nastrój (min. 3 dni aktywności w tygodniu -> Nastrój +2)
            if (state.GetFact(FactActiveDaysInLast5) >= 3)
            {
                state.AddStat(StatType.Nastroj, 2);
            }
            state.SetFact(FactActiveDaysInLast5, 0);

            // Reguła 7: Równowaga buduje akceptację (dotknięte: ciało, jedzenie, rozwój, ludzie -> Samoakceptacja +3)
            bool balancedWeek =
                state.GetFact(FactTouchedBodyThisWeek) == 1 &&
                state.GetFact(FactTouchedFoodThisWeek) == 1 &&
                state.GetFact(FactTouchedGrowthThisWeek) == 1 &&
                state.GetFact(FactTouchedSocialThisWeek) == 1;

            if (balancedWeek)
            {
                state.AddStat(StatType.Samoakceptacja, 3);
            }

            // Reset tygodniowych flag równowagi
            state.SetFact(FactTouchedBodyThisWeek, 0);
            state.SetFact(FactTouchedFoodThisWeek, 0);
            state.SetFact(FactTouchedGrowthThisWeek, 0);
            state.SetFact(FactTouchedSocialThisWeek, 0);
        }

        private void EnforceSelfAcceptanceCap()
        {
            // Reguła 8: Gdy Rozwój < 30 i Relacje < 30, Samoakceptacja nie przekroczy 40
            if (state.GetStat(StatType.Rozwoj) < 30 && state.GetRelationsStat() < 30)
            {
                if (state.GetStat(StatType.Samoakceptacja) > 40)
                {
                    state.SetStat(StatType.Samoakceptacja, 40);
                }
            }
        }

        // --- 4. Opis tekstowy Samoakceptacji dla UI (Rozdział 5: "Jak gracz to widzi") ---
        public string GetSelfAcceptanceLabel()
        {
            if (state == null) return "Trudno";
            int sa = state.GetStat(StatType.Samoakceptacja);

            if (sa < 30) return "Trudno";
            if (sa < 50) return "Bywa";
            if (sa < 70) return "OK";
            return "Spokój";
        }
    }
}
