using UnityEngine;
using UnityEngine.UI;
using TMPro;
using OneHundredDays.Core;

namespace OneHundredDays.UI
{
    public class HUDController : MonoBehaviour
    {
        [Header("Lewy górny róg - Czas i Energia")]
        [SerializeField] private TMP_Text dayAndDateText; // Np. "Dzień 1/100 · 01.03 · poranek"
        [SerializeField] private TMP_Text energyText;     // Np. "Energia: 3/5"
        [SerializeField] private Image phaseIconImage;
        [SerializeField] private Sprite[] phaseSprites;   // 0: Poranek, 1: PlanDnia, 2: Wykonanie, 3: Wieczor, 4: Podsumowanie

        [Header("Prawy górny róg - Telefon")]
        [SerializeField] private Button phoneButton;
        [SerializeField] private GameObject unreadBadgeObject;
        [SerializeField] private TMP_Text unreadCountText;

        [Header("Prawy dolny róg - Notatnik")]
        [SerializeField] private Button notebookButton;

        [Header("Cały kontener HUD (ukrywany przy Menu Głównym)")]
        [SerializeField] private GameObject hudContainer;

        private bool isSubscribed = false;

        private void Start()
        {
            TrySubscribeToManagers();
            RefreshAll();
        }

        private void Update()
        {
            // Ukrywamy HUD, gdy otwarte jest Menu Główne
            if (hudContainer != null)
            {
                bool shouldShow = !MenuManager.IsMenuOrPauseOpen &&
                                  GameManager.Instance != null &&
                                  GameManager.Instance.State != null;

                if (hudContainer.activeSelf != shouldShow)
                {
                    hudContainer.SetActive(shouldShow);
                    if (shouldShow)
                    {
                        TrySubscribeToManagers();
                        RefreshAll();
                    }
                }
            }
        }

        private void TrySubscribeToManagers()
        {
            if (isSubscribed || GameManager.Instance == null) return;

            var gm = GameManager.Instance;
            if (gm.Day != null)
            {
                gm.Day.OnDayStarted += HandleDayStarted;
                gm.Day.OnPhaseChanged += HandlePhaseChanged;
            }
            if (gm.Stats != null)
            {
                gm.Stats.OnEnergyChanged += HandleEnergyChanged;
            }

            isSubscribed = true;
        }

        private void OnDestroy()
        {
            if (!isSubscribed || GameManager.Instance == null) return;

            var gm = GameManager.Instance;
            if (gm.Day != null)
            {
                gm.Day.OnDayStarted -= HandleDayStarted;
                gm.Day.OnPhaseChanged -= HandlePhaseChanged;
            }
            if (gm.Stats != null)
            {
                gm.Stats.OnEnergyChanged -= HandleEnergyChanged;
            }
        }

        public void RefreshAll()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;

            UpdateDateAndPhaseDisplay();
            HandleEnergyChanged(gm.State.energy);
            UpdateUnreadMessagesCount(gm.State.GetFact("unread_messages", 0));
        }

        private void HandleDayStarted(int day)
        {
            UpdateDateAndPhaseDisplay();
        }

        private void HandlePhaseChanged(DayPhase newPhase)
        {
            UpdateDateAndPhaseDisplay();
        }

        private void UpdateDateAndPhaseDisplay()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null || dayAndDateText == null) return;

            string dateStr = gm.Day.GetFormattedCalendarDate();
            string phaseStr = GetPolishPhaseName(gm.State.currentPhase);

            dayAndDateText.text = $"Dzień {gm.State.day}/100 · {dateStr} · {phaseStr}";

            if (phaseIconImage != null && phaseSprites != null && phaseSprites.Length > (int)gm.State.currentPhase)
            {
                Sprite s = phaseSprites[(int)gm.State.currentPhase];
                if (s != null) phaseIconImage.sprite = s;
            }
        }

        private void HandleEnergyChanged(int currentEnergy)
        {
            if (energyText != null)
            {
                energyText.text = $"Energia: {currentEnergy}/5";
            }
        }

        // Kolega od telefonu może wywołać tę metodę po przyjściu lub przeczytaniu wiadomości
        public void UpdateUnreadMessagesCount(int count)
        {
            if (unreadBadgeObject != null)
                unreadBadgeObject.SetActive(count > 0);

            if (unreadCountText != null)
                unreadCountText.text = count.ToString();
        }

        private string GetPolishPhaseName(DayPhase phase)
        {
            return phase switch
            {
                DayPhase.Poranek => "rano",
                DayPhase.PlanDnia => "plan",
                DayPhase.Wykonanie => "dzień",
                DayPhase.Wieczor => "wieczór",
                DayPhase.Podsumowanie => "noc",
                _ => ""
            };
        }
    }
}
