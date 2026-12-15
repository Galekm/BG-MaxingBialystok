using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PhoneSlideUI : MonoBehaviour
{
    [Header("Obiekt telefonu (RectTransform na Canvasie)")]
    [SerializeField] private RectTransform phoneRect;

    [Header("Pozycje wysuwania (w pikselach UI)")]
    [Tooltip("Pozycja Y, gdy telefon jest wysunięty na ekran (np. 0 lub 20)")]
    [SerializeField] private float shownPosY = 10f;
    [Tooltip("Pozycja Y, gdy telefon jest schowany poniżej ekranu (np. -350)")]
    [SerializeField] private float hiddenPosY = -350f;
    [Tooltip("Szybkość wysuwania i chowania")]
    [SerializeField] private float slideSpeed = 12f;

    [Header("Zakładki wewnątrz telefonu (opcjonalne)")]
    [SerializeField] private GameObject messagesTab;
    [SerializeField] private GameObject contactsTab;
    [SerializeField] private GameObject calendarTab;

    [Header("Blokada ruchu gracza")]
    [SerializeField] private PlayerMovement playerMovement;

    public void TogglePhone()
    {
        if (IsPhoneOpen)
            ClosePhone();
        else
            OpenPhone();
    }


    public static bool IsPhoneOpen { get; private set; }

    private Vector2 targetPosition;

    private void Start()
    {
        if (playerMovement == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                playerMovement = player.GetComponent<PlayerMovement>();
        }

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
        // Blokada podczas otwartego Menu Głównego lub Pauzy
        if (MenuManager.IsMenuOrPauseOpen || Time.timeScale == 0f) return;

        if (WasTogglePressed())
        {
            if (IsPhoneOpen)
                ClosePhone();
            else
                OpenPhone();
        }
        else if (IsPhoneOpen && WasEscapePressed())
        {
            ClosePhone();
        }

        // Płynna animacja przesuwania telefonu w górę i w dół
        if (phoneRect != null && phoneRect.gameObject.activeSelf)
        {
            phoneRect.anchoredPosition = Vector2.Lerp(
                phoneRect.anchoredPosition,
                targetPosition,
                Time.deltaTime * slideSpeed
            );

            // Wyłączamy obiekt dopiero, gdy całkowicie schowa się pod ekranem
            if (!IsPhoneOpen && Mathf.Abs(phoneRect.anchoredPosition.y - hiddenPosY) - 1f <= 0f)
            {
                phoneRect.anchoredPosition = targetPosition;
                phoneRect.gameObject.SetActive(false);
            }
        }
    }

    public void OpenPhone()
    {
        if (phoneRect == null) return;

        IsPhoneOpen = true;
        phoneRect.gameObject.SetActive(true);
        targetPosition = new Vector2(phoneRect.anchoredPosition.x, shownPosY);

        if (playerMovement != null)
            playerMovement.enabled = false;

        ShowMessagesTab();
    }

    public void ClosePhone()
    {
        if (phoneRect == null) return;

        IsPhoneOpen = false;
        targetPosition = new Vector2(phoneRect.anchoredPosition.x, hiddenPosY);

        if (playerMovement != null)
            playerMovement.enabled = true;
    }

    public void ShowMessagesTab() => SetActiveTab(messagesTab);
    public void ShowContactsTab() => SetActiveTab(contactsTab);
    public void ShowCalendarTab() => SetActiveTab(calendarTab);

    private void SetActiveTab(GameObject activeTab)
    {
        if (messagesTab != null) messagesTab.SetActive(messagesTab == activeTab);
        if (contactsTab != null) contactsTab.SetActive(contactsTab == activeTab);
        if (calendarTab != null) calendarTab.SetActive(calendarTab == activeTab);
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
