using UnityEngine;
using UnityEngine.UI;
using TMPro;
using OneHundredDays.Core;

namespace OneHundredDays.UI
{
    public class PhoneStatsDisplay : MonoBehaviour
    {
        [Header("Budżet i Waga")]
        [SerializeField] private TMP_Text moneyText;  // Np. "Budżet: 1800 zł"
        [SerializeField] private TMP_Text weightText; // Np. "Waga: 90.0 kg"

        [Header("Teksty statystyk (0-100)")]
        [SerializeField] private TMP_Text samopoczucieText;
        [SerializeField] private TMP_Text kondycjaText;
        [SerializeField] private TMP_Text samoakceptacjaText;
        [SerializeField] private TMP_Text silaText;
        [SerializeField] private TMP_Text zdrowieText;
        [SerializeField] private TMP_Text energiaText;

        [Header("Paski wypełnienia (opcjonalne - Image typu Filled)")]
        [SerializeField] private Image samopoczucieBar;
        [SerializeField] private Image kondycjaBar;
        [SerializeField] private Image samoakceptacjaBar;
        [SerializeField] private Image silaBar;
        [SerializeField] private Image zdrowieBar;
        [SerializeField] private Image energiaBar;

        private bool isSubscribed;

        private void OnEnable()
        {
            TrySubscribe();
            RefreshUI();
        }

        private void Start()
        {
            TrySubscribe();
            RefreshUI();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void OnDestroy()
        {
            Unsubscribe();
        }

        private void TrySubscribe()
        {
            if (isSubscribed || GameManager.Instance == null || GameManager.Instance.Stats == null) return;

            GameManager.Instance.Stats.OnStatsChanged += RefreshUI;
            GameManager.Instance.Stats.OnMoneyChanged += HandleMoneyChanged;
            isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!isSubscribed || GameManager.Instance == null || GameManager.Instance.Stats == null) return;

            GameManager.Instance.Stats.OnStatsChanged -= RefreshUI;
            GameManager.Instance.Stats.OnMoneyChanged -= HandleMoneyChanged;
            isSubscribed = false;
        }

        private void HandleMoneyChanged(int currentMoney)
        {
            if (this == null) return;
            if (moneyText != null)
                moneyText.text = $"Budżet: {currentMoney} zł";
        }

        public void RefreshUI()
        {
            if (this == null) return;

            var gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;

            GameState s = gm.State;

            HandleMoneyChanged(s.money);

            if (weightText != null)
                weightText.text = $"Waga: {s.currentWeight:F1} kg";

            UpdateSingleStat(s, StatType.Samopoczucie, "Samopoczucie", samopoczucieText, samopoczucieBar);
            UpdateSingleStat(s, StatType.Kondycja, "Kondycja", kondycjaText, kondycjaBar);
            UpdateSingleStat(s, StatType.Samoakceptacja, "Samoakceptacja", samoakceptacjaText, samoakceptacjaBar);
            UpdateSingleStat(s, StatType.Sila, "Siła", silaText, silaBar);
            UpdateSingleStat(s, StatType.Zdrowie, "Zdrowie", zdrowieText, zdrowieBar);
            UpdateSingleStat(s, StatType.Energia, "Energia", energiaText, energiaBar);
        }

        private void UpdateSingleStat(GameState s, StatType type, string label, TMP_Text textField, Image barImage)
        {
            int val = s.GetStat(type);

            if (textField != null)
                textField.text = $"{label}: {val}/100";

            if (barImage != null)
                barImage.fillAmount = val / 100f;
        }
    }
}
