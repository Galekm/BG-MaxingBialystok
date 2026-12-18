using System;
using UnityEngine;
using OneHundredDays.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace OneHundredDays.Systems
{
    public class DebugPanel : MonoBehaviour
    {
        [Header("Ustawienia")]
        [SerializeField] private bool startVisible = false;

        private bool isVisible;
        private Vector2 scrollPos;
        private string jumpDayInput = "1";
        private string newFactKey = "";
        private string newFactValue = "1";

        private void Start()
        {
            isVisible = startVisible;
        }

        private void Update()
        {
            if (WasF1Pressed())
            {
                isVisible = !isVisible;
            }
        }

        private bool WasF1Pressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.F1);
#endif
        }

        private void OnGUI()
        {
            if (OneHundredDays.Core.ObstacleManager.Active) return;
            if (!isVisible) return;

            var gm = GameManager.Instance;
            if (gm == null || gm.State == null)
            {
                GUI.Box(new Rect(10, 10, 320, 60), "DEBUG (F1): GameManager nie został jeszcze zainicjowany.\nKliknij 'Start gry' w menu.");
                return;
            }

            GameState state = gm.State;

            GUILayout.BeginArea(new Rect(10, 10, 370, Screen.height - 20), "100 DAYS - PANEL DEBUGOWANIA (F1)", GUI.skin.window);
            scrollPos = GUILayout.BeginScrollView(scrollPos);

            // --- 1. CZAS I BUDŻET ---
            GUILayout.Label($"<b>DZIEŃ: {state.day}/100 ({gm.Day.GetFormattedCalendarDate()}) | Faza: {state.currentPhase}</b>");
            GUILayout.Label($"Energia: {state.GetStat(StatType.Energia)}/100 | Budżet: {state.money} zł | Waga: {state.currentWeight} kg");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("-100 zł")) gm.Stats.SpendMoney(100);
            if (GUILayout.Button("+100 zł")) gm.Stats.AddMoney(100);
            if (GUILayout.Button("+1 Dzień")) gm.Day.CompleteDayAndGoNext("[DEBUG] Pominięty dzień.");
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Następna faza")) gm.Day.AdvancePhase();
            if (GUILayout.Button("Test Zakończenia"))
            {
                EndingType ending = gm.Story.EvaluateEnding();
                Debug.Log($"[DEBUG] Symulowane zakończenie: {ending}");
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Skocz do dnia:", GUILayout.Width(90));
            jumpDayInput = GUILayout.TextField(jumpDayInput, GUILayout.Width(50));
            if (GUILayout.Button("Skocz"))
            {
                if (int.TryParse(jumpDayInput, out int targetDay))
                {
                    state.day = Mathf.Clamp(targetDay, 1, 100);
                    gm.Day.StartDay();
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(10);

            // --- 2. STATYSTYKI (0-100) ---
            GUILayout.Label("<b>6 STATYSTYK (0-100)</b>");
            foreach (StatType stat in Enum.GetValues(typeof(StatType)))
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{stat}: {state.GetStat(stat)}/100", GUILayout.Width(170));
                if (GUILayout.Button("-5", GUILayout.Width(35))) gm.Stats.ModifyStat(stat, -5);
                if (GUILayout.Button("-1", GUILayout.Width(35))) gm.Stats.ModifyStat(stat, -1);
                if (GUILayout.Button("+1", GUILayout.Width(35))) gm.Stats.ModifyStat(stat, +1);
                if (GUILayout.Button("+5", GUILayout.Width(35))) gm.Stats.ModifyStat(stat, +5);
                GUILayout.EndHorizontal();
            }
            GUILayout.Label($"Relacje (wyliczane): {state.GetRelationsStat()}/100");

            GUILayout.Space(10);

            // --- 3. WIĘZI Z POSTACIAMI (0-10) ---
            GUILayout.Label("<b>RELACJE Z POSTACIAMI (0-10)</b>");
            foreach (CharacterId person in Enum.GetValues(typeof(CharacterId)))
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{person}: {state.GetBond(person)}/10", GUILayout.Width(170));
                if (GUILayout.Button("-1", GUILayout.Width(45))) gm.Stats.ModifyBond(person, -1);
                if (GUILayout.Button("+1", GUILayout.Width(45))) gm.Stats.ModifyBond(person, +1);
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(10);

            // --- 4. ZAPLANOWANE ECHA ---
            GUILayout.Label($"<b>ZAPLANOWANE ECHA ({state.echoes.Count})</b>");
            if (state.echoes.Count == 0)
            {
                GUILayout.Label("<i>Brak oczekujących Ech w kolejce.</i>");
            }
            else
            {
                foreach (var echo in state.echoes)
                {
                    GUILayout.Label($"• [{echo.eventId}] Dzień {echo.dueDay} (max {echo.latestDay}) <- {echo.causeText}");
                }
            }

            GUILayout.Space(10);

            // --- 5. FAKTY I ZAPIS ---
            GUILayout.Label("<b>USTAW FAKT / FLAGĘ</b>");
            GUILayout.BeginHorizontal();
            newFactKey = GUILayout.TextField(newFactKey, GUILayout.Width(150));
            newFactValue = GUILayout.TextField(newFactValue, GUILayout.Width(40));
            if (GUILayout.Button("Ustaw"))
            {
                if (!string.IsNullOrEmpty(newFactKey) && int.TryParse(newFactValue, out int val))
                {
                    state.SetFact(newFactKey, val);
                    Debug.Log($"[DEBUG] Ustawiono fakt: {newFactKey} = {val}");
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(10);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Zapisz (save.json)")) SaveManager.SaveGame(state);
            if (GUILayout.Button("Wczytaj (save.json)")) gm.ContinueGame();
            GUILayout.EndHorizontal();

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
