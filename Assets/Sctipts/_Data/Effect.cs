using System;
using System.Collections.Generic;
using UnityEngine;
using OneHundredDays.Core;
using OneHundredDays.Systems;

namespace OneHundredDays.Data
{
    public enum EffectType
    {
        AddStat,        // key: nazwa StatType (np. "Forma"), value: +/- delta
        AddBond,        // key: nazwa CharacterId (np. "Kuba"), value: +/- delta
        AddFact,        // key: nazwa faktu (np. "kuba_ignored"), value: +/- delta
        SetFact,        // key: nazwa faktu, value: dokładna wartość
        ScheduleEcho,   // key: ID wydarzenia do odpalenia, delayMin, delayMax, echoCause
        UnlockOption,   // key: ID opcji dnia (ustawia fakt "opt_unlocked_<key>" = 1)
        LockOption,     // key: ID opcji dnia (ustawia fakt "opt_locked_<key>" = 1)
        AddResilience,  // value: dodaje +1 do odporności (W6)
        NotebookLine    // echoCause: wymuszona linia wpisu do wieczornego notatnika
    }

    [Serializable]
    public class Effect
    {
        public EffectType type;
        public string key;
        public int value;

        [Header("Tylko dla typu ScheduleEcho")]
        public int delayMin = 5;
        public int delayMax = 10;
        [Tooltip("Tekst wyświetlany na turkusowej pieczątce Echa, np. 'dzień 8 · zignorowana wiadomość od Kuby'")]
        public string echoCause;
    }

    public static class EffectRunner
    {
        public static void ApplyAll(
            List<Effect> effects,
            GameState state,
            StatsManager statsManager,
            ConsequenceManager consequenceManager)
        {
            if (effects == null || effects.Count == 0 || state == null) return;

            foreach (var effect in effects)
            {
                ApplySingle(effect, state, statsManager, consequenceManager);
            }
        }

        public static void ApplySingle(
            Effect effect,
            GameState state,
            StatsManager statsManager,
            ConsequenceManager consequenceManager)
        {
            switch (effect.type)
            {
                case EffectType.AddStat:
                    if (Enum.TryParse(effect.key, ignoreCase: true, out StatType statType))
                    {
                        if (statsManager != null)
                            statsManager.ModifyStat(statType, effect.value);
                        else
                            state.AddStat(statType, effect.value);
                    }
                    else
                    {
                        Debug.LogWarning($"[EffectRunner] Nieznana statystyka: {effect.key}");
                    }
                    break;

                case EffectType.AddBond:
                    if (Enum.TryParse(effect.key, ignoreCase: true, out CharacterId charId))
                    {
                        if (statsManager != null)
                            statsManager.ModifyBond(charId, effect.value);
                        else
                            state.AddBond(charId, effect.value);
                    }
                    else
                    {
                        Debug.LogWarning($"[EffectRunner] Nieznana postać: {effect.key}");
                    }
                    break;

                case EffectType.AddFact:
                    state.AddFact(effect.key, effect.value);
                    break;

                case EffectType.SetFact:
                    state.SetFact(effect.key, effect.value);
                    break;

                case EffectType.ScheduleEcho:
                    if (consequenceManager != null)
                        consequenceManager.Schedule(effect);
                    break;

                case EffectType.UnlockOption:
                    state.SetFact($"opt_unlocked_{effect.key}", 1);
                    state.SetFact($"opt_locked_{effect.key}", 0);
                    break;

                case EffectType.LockOption:
                    state.SetFact($"opt_locked_{effect.key}", 1);
                    break;

                case EffectType.AddResilience:
                    state.resilience += effect.value;
                    break;

                case EffectType.NotebookLine:
                    if (!string.IsNullOrEmpty(effect.echoCause))
                        state.SetFact("forced_notebook_line_hash", effect.echoCause.GetHashCode());
                    break;
            }
        }
    }
}
