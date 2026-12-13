using System;
using System.Collections.Generic;
using OneHundredDays.Core;

namespace OneHundredDays.Data
{
    public enum CondType
    {
        Fact,       // Np. "kuba_ignored", "met_bartek"
        Stat,       // Forma, Zdrowie, Nastroj, Dyscyplina, Rozwoj, Samoakceptacja, Relacje
        Bond,       // Kuba, Bartek, Mama, Natalia
        Day,        // Aktualny dzień (1-100)
        Energy      // Aktualna Energia (1-5)
    }

    public enum CompareOp
    {
        AtLeast,    // >=
        AtMost,     // <=
        Equal,      // ==
        NotEqual    // !=
    }

    [Serializable]
    public class Condition
    {
        public CondType type = CondType.Fact;
        public string key;          // Nazwa faktu lub nazwa z enuma StatType / CharacterId (np. "Kuba", "Nastroj")
        public CompareOp op = CompareOp.AtLeast;
        public int value;
    }

    public static class ConditionChecker
    {
        public static bool CheckAll(List<Condition> conditions, GameState state)
        {
            if (conditions == null || conditions.Count == 0) return true;
            if (state == null) return false;

            foreach (var cond in conditions)
            {
                if (!CheckSingle(cond, state))
                    return false;
            }
            return true;
        }

        public static bool CheckSingle(Condition cond, GameState state)
        {
            int actualValue = GetActualValue(cond, state);

            return cond.op switch
            {
                CompareOp.AtLeast  => actualValue >= cond.value,
                CompareOp.AtMost   => actualValue <= cond.value,
                CompareOp.Equal    => actualValue == cond.value,
                CompareOp.NotEqual => actualValue != cond.value,
                _ => false
            };
        }

        private static int GetActualValue(Condition cond, GameState state)
        {
            switch (cond.type)
            {
                case CondType.Fact:
                    return state.GetFact(cond.key);

                case CondType.Day:
                    return state.day;

                case CondType.Energy:
                    return state.energy;

                case CondType.Stat:
                    if (cond.key.Equals("Relacje", StringComparison.OrdinalIgnoreCase))
                        return state.GetRelationsStat();

                    if (Enum.TryParse(cond.key, ignoreCase: true, out StatType statType))
                        return state.GetStat(statType);
                    return 0;

                case CondType.Bond:
                    if (Enum.TryParse(cond.key, ignoreCase: true, out CharacterId charId))
                        return state.GetBond(charId);
                    return 0;

                default:
                    return 0;
            }
        }
    }
}
