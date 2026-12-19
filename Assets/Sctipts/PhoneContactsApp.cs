using UnityEngine;
using UnityEngine.UI;
using TMPro;
using OneHundredDays.Core;

namespace OneHundredDays.UI
{
    public class PhoneContactsApp : MonoBehaviour
    {
        [Header("Przyciski kontaktów")]
        [SerializeField] private Button callGrandmaButton;
        [SerializeField] private Button orderPizzaButton;

        [Header("Komunikat zwrotny na ekranie telefonu")]
        [SerializeField] private TMP_Text statusFeedbackText;

        [Header("Ustawienia Pizzy Diavola (ulubione danie Adama)")]
        [SerializeField] private int pizzaCost = 45;

        private void OnEnable()
        {
            RefreshButtons();
            if (statusFeedbackText != null)
                statusFeedbackText.text = "Wybierz kontakt:";
        }

        public void RefreshButtons()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;

            bool isSaturday = IsSaturday(gm.State.day);
            bool alreadyBooked = gm.State.grandmaVisitUnlocked;

            // Przycisk Babci jest klikalny tylko w sobotę, jeśli jeszcze nie umówiono wizyty
            if (callGrandmaButton != null)
            {
                callGrandmaButton.interactable = isSaturday && !alreadyBooked;
            }
        }

        // --- Akcja 1: Dzwonienie do Babci Bogusi ---
        public void CallGrandma()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;

            GameState state = gm.State;

            if (state.grandmaVisitUnlocked)
            {
                ShowFeedback("Jesteś już umówiony do Babci na niedzielę!");
                return;
            }

            if (!IsSaturday(state.day))
            {
                ShowFeedback("Do Babci o niedzielny obiad dzwonimy w sobotę!");
                return;
            }

            // Odblokowujemy wizytę u Babci Bogusi w niedzielę
            state.grandmaVisitUnlocked = true;
            gm.Stats.ModifyBond(CharacterId.BabciaBogusia, 1);
            gm.Stats.ModifyStat(StatType.Samopoczucie, 3);

            ShowFeedback("Babcia Bogusia: 'Przyjdź jutro na rosół, synku!' (Odblokowano dom babci)");
            RefreshButtons();
        }

        // --- Akcja 2: Zamówienie Pizzy Diavola (opcjonalny kontakt z GDD) ---
        public void OrderPizza()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;

            if (!gm.Stats.CanAfford(pizzaCost))
            {
                ShowFeedback($"Za mało pieniędzy na Pizzę Diavola (koszt: {pizzaCost} zł)!");
                return;
            }

            gm.Stats.SpendMoney(pizzaCost);
            gm.Stats.ModifyStat(StatType.Samopoczucie, 5);
            gm.Stats.ModifyStat(StatType.Energia, 10);
            gm.Stats.ModifyStat(StatType.Zdrowie, -3); // Niezdrowe jedzenie obniża zdrowie
            gm.Stats.SetDietQuality(false);
            

            ShowFeedback($"Zamówiono Pizzę Diavola (-{pizzaCost} zł, +5 Samopoczucie, -3 Zdrowie)");
        }

        // Dzień 6 = Sobota, Dzień 7 = Niedziela (zgodnie z harmonogramem z Części 3 dokumentu)
        private bool IsSaturday(int day)
        {
            return day % 7 == 6;
        }

        private void ShowFeedback(string message)
        {
            if (statusFeedbackText != null)
                statusFeedbackText.text = message;

            Debug.Log($"[Telefon - Kontakty] {message}");
        }
    }
}