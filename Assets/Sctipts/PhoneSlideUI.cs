using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PhoneSlideUI : MonoBehaviour
{
    [Header("Obiekt telefonu (RectTransform na Canvasie)")]
    [SerializeField] private RectTransform phoneRect;

    [Header("Pozycje wysuwania (w pikselach UI)")]
    [SerializeField] private float shownPosY = 10f;
    [SerializeField] private float hiddenPosY = -350f;
    [SerializeField] private float slideSpeed = 12f;

    [Header("Ekrany / Aplikacje wewnątrz telefonu")]
    [Tooltip("Ekran główny telefonu z ikonkami aplikacji")]
    [SerializeField] private GameObject homeScreenPanel;
    [Tooltip("Aplikacja ze wszystkimi 6 statystykami, budżetem i wagą")]
    [SerializeField] private GameObject statsAppPanel;
    [Tooltip("Opcjonalne inne aplikacje (np. Kontakty / Wiadomości)")]
    [SerializeField] private GameObject contactsAppPanel;
    [SerializeField] private GameObject messagesAppPanel;

    public static bool IsPhoneOpen { get; private set; }

    private Vector2 targetPosition;

    private void Start()
    {
        IsPhoneOpen = false;

        if (phoneRect != null)
        {
            targetPosition = new Vector2(phoneRect.anchoredPosition.x, hiddenPosY);
            phoneRect.anchoredPosition = targetPosition;
            phoneRect.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (MenuManager.IsMenuOrPauseOpen || Time.timeScale == 0f) return;

        if (WasTogglePressed())
        {
            TogglePhone();
        }
        else if (IsPhoneOpen && WasEscapePressed())
        {
            // Jeśli jesteśmy wewnątrz jakiejś aplikacji, Esc cofa najpierw na pulpit telefonu
            if (homeScreenPanel != null && !homeScreenPanel.activeSelf)
                ShowHomeScreen();
            else
                ClosePhone();
        }

        if (phoneRect != null && phoneRect.gameObject.activeSelf)
        {
            phoneRect.anchoredPosition = Vector2.Lerp(
                phoneRect.anchoredPosition,
                targetPosition,
                Time.deltaTime * slideSpeed
            );

            if (!IsPhoneOpen && Mathf.Abs(phoneRect.anchoredPosition.y - hiddenPosY) - 1f <= 0f)
            {
                phoneRect.anchoredPosition = targetPosition;
                phoneRect.gameObject.SetActive(false);
            }
        }
    }

    public void TogglePhone()
    {
        if (IsPhoneOpen)
            ClosePhone();
        else
            OpenPhone();
    }

    public void OpenPhone()
    {
        if (phoneRect == null) return;

        IsPhoneOpen = true;
        phoneRect.gameObject.SetActive(true);
        targetPosition = new Vector2(phoneRect.anchoredPosition.x, shownPosY);

        // Przy każdym wyciągnięciu telefonu pokazujemy ekran główny z ikonkami
        ShowHomeScreen();
    }

    public void ClosePhone()
    {
        if (phoneRect == null) return;

        IsPhoneOpen = false;
        targetPosition = new Vector2(phoneRect.anchoredPosition.x, hiddenPosY);
    }

    // --- Nawigacja między aplikacjami w telefonie ---

    public void ShowHomeScreen() => SwitchToScreen(homeScreenPanel);
    public void OpenStatsApp() => SwitchToScreen(statsAppPanel);
    public void OpenContactsApp() => SwitchToScreen(contactsAppPanel);
    public void OpenMessagesApp() => SwitchToScreen(messagesAppPanel);

    private void SwitchToScreen(GameObject targetScreen)
    {
        if (homeScreenPanel != null) homeScreenPanel.SetActive(homeScreenPanel == targetScreen);
        if (statsAppPanel != null) statsAppPanel.SetActive(statsAppPanel == targetScreen);
        if (contactsAppPanel != null) contactsAppPanel.SetActive(contactsAppPanel == targetScreen);
        if (messagesAppPanel != null) messagesAppPanel.SetActive(messagesAppPanel == targetScreen);
    }

    private bool WasTogglePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Q);
#endif
    }

    private bool WasEscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }
}
