using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using OneHundredDays.Core;
#endif

public class MenuManager : MonoBehaviour
{
    [Header("Panele UI (zostaw puste, aby wygenerować automatycznie)")]
    public GameObject panelGlowne;
    public GameObject panelPauzy;

    [Header("Ustawienia")]
    public string nazwaScenyGry = ""; // puste = zostajemy na obecnej scenie

    public static bool IsMenuOrPauseOpen =>
        (instance != null) &&
        ((instance.panelGlowne != null && instance.panelGlowne.activeSelf) ||
         (instance.panelPauzy != null && instance.panelPauzy.activeSelf));

    static MenuManager instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        if (instance != null) return;

        var go = new GameObject("MenuManager");
        instance = go.AddComponent<MenuManager>();
        DontDestroyOnLoad(go);
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);

        EnsureEventSystem();
        BuildUI();
    }

    void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;

        var esGo = new GameObject("EventSystem");
        esGo.AddComponent<EventSystem>();
        DontDestroyOnLoad(esGo);

#if ENABLE_INPUT_SYSTEM
        esGo.AddComponent<InputSystemUIInputModule>();
#else
        esGo.AddComponent<StandaloneInputModule>();
#endif
    }

    void BuildUI()
    {
        if (panelGlowne == null || panelPauzy == null)
        {
            var canvasGo = new GameObject("MenuCanvas");
            // Przypinamy Canvas pod MenuManager, żeby przetrwał zmianę sceny!
            canvasGo.transform.SetParent(transform, false);

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100; // Zawsze na wierzchu innych UI

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(640, 360); // Zgodnie z Waszym GDD!

            canvasGo.AddComponent<GraphicRaycaster>();

            // Panel główny
            panelGlowne = CreatePanel(canvasGo.transform, "PanelGlowne", true, new Color(0.1f, 0.1f, 0.14f, 0.95f));
            CreateButton(panelGlowne.transform, "Start gry", WczytajGre, new Vector2(0, 30));
            CreateButton(panelGlowne.transform, "Wyjdź", Wyjdz, new Vector2(0, -30));

            // Panel pauzy
            panelPauzy = CreatePanel(canvasGo.transform, "PanelPauzy", false, new Color(0f, 0f, 0f, 0.7f));
            CreateButton(panelPauzy.transform, "Wznów", Wznow, new Vector2(0, 50));
            CreateButton(panelPauzy.transform, "Menu główne", WrocDoMenu, new Vector2(0, 0));
            CreateButton(panelPauzy.transform, "Wyjdź", Wyjdz, new Vector2(0, -50));
        }

        Time.timeScale = 1f;
        if (panelGlowne != null) panelGlowne.SetActive(true);
        if (panelPauzy != null) panelPauzy.SetActive(false);
    }

    GameObject CreatePanel(Transform parent, string name, bool active, Color bgColor)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);

        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var img = go.AddComponent<Image>();
        img.color = bgColor;

        go.SetActive(active);
        return go;
    }

    void CreateButton(Transform parent, string buttonText, UnityAction action, Vector2 anchoredPos)
    {
        var go = new GameObject("Btn_" + buttonText);
        go.transform.SetParent(parent, false);

        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(180, 36);

        // WAŻNE: Przycisk musi mieć Image, żeby był widoczny i klikalny!
        var img = go.AddComponent<Image>();
        img.color = Color.white;

        var btn = go.AddComponent<Button>();
        var colors = btn.colors;
        colors.normalColor = new Color(0.24f, 0.43f, 0.61f, 1f);     // Błękit z palety GDD
        colors.highlightedColor = new Color(0.31f, 0.82f, 0.77f, 1f); // Turkus Echa przy najechaniu
        colors.pressedColor = new Color(0.17f, 0.23f, 0.40f, 1f);
        btn.colors = colors;

        btn.onClick.AddListener(action);

        var textGo = new GameObject("Text");
        textGo.transform.SetParent(go.transform, false);
        var trt = textGo.AddComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        var txt = textGo.AddComponent<Text>();
        txt.text = buttonText;
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = 16;
        txt.color = Color.white;
        txt.alignment = TextAnchor.MiddleCenter;
    }

    void Update()
    {
        if (panelGlowne != null && panelGlowne.activeSelf)
            return;

        if (WasEscapePressed())
        {
            if (panelPauzy != null && panelPauzy.activeSelf)
                Wznow();
            else
                Pauza();
        }
    }

    bool WasEscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

   public void StartGry()
{
    if (panelGlowne != null) panelGlowne.SetActive(false);
    if (panelPauzy != null) panelPauzy.SetActive(false);
    Time.timeScale = 1f;

    // Uruchamiamy Dzień 1 i cały silnik gry, jeśli nie jest jeszcze uruchomiony
    if (GameManager.Instance != null && GameManager.Instance.State == null)
    {
        GameManager.Instance.StartNewGame();
    }
}

    public void WczytajGre()
    {
        if (!string.IsNullOrEmpty(nazwaScenyGry) && SceneManager.GetActiveScene().name != nazwaScenyGry)
            SceneManager.LoadScene(nazwaScenyGry);

        StartGry();
    }

    public void WrocDoMenu()
    {
        if (panelPauzy != null) panelPauzy.SetActive(false);
        if (panelGlowne != null) panelGlowne.SetActive(true);
        Time.timeScale = 1f;
    }

    public void Pauza()
    {
        if (panelPauzy != null) panelPauzy.SetActive(true);
        Time.timeScale = 0f;
    }

    public void Wznow()
    {
        if (panelPauzy != null) panelPauzy.SetActive(false);
        Time.timeScale = 1f;
    }

    public void Wyjdz()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
