using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Events;

public class MenuManager : MonoBehaviour
{
    [Header("Panels (leave empty to auto-create)")]
    public GameObject panelGlowne;
    public GameObject panelPauzy;

    [Header("Settings")]
    public string nazwaScenyGry = ""; // np. "SampleScene" — puste = zostajemy w tej scenie

    static MenuManager instance;

    // Automatycznie tworzy MenuManager i caly UI przy starcie gry
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        if (instance != null) return;

        var go = new GameObject("MenuManager");
        instance = go.AddComponent<MenuManager>();
        DontDestroyOnLoad(go);
        instance.BuildUI();

        Debug.Log("[MenuManager] Automatyczne menu wlaczone.");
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

        BuildUI();
    }

    void BuildUI()
    {
        // Canvas
        if (panelGlowne == null || panelPauzy == null)
        {
            var canvasGo = new GameObject("Canvas");
            canvasGo.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.AddComponent<CanvasScaler>();
            canvasGo.AddComponent<GraphicRaycaster>();

            // Panel glowne
            panelGlowne = CreatePanel(canvasGo.transform, "PanelGlowne", true);

            // Panel pauzy
            panelPauzy = CreatePanel(canvasGo.transform, "PanelPauzy", false);

            // Przyciski w panelu glownym
            CreateButton(panelGlowne.transform, "Start gry", () => StartGry(), new Vector2(0, 60));
            CreateButton(panelGlowne.transform, "Wyjdz", () => Wyjdz(), new Vector2(0, -20));

            // Przyciski w panelu pauzy
            CreateButton(panelPauzy.transform, "Wznow", () => Wznow(), new Vector2(0, 40));
            CreateButton(panelPauzy.transform, "Menu glowne", () => StartGry(), new Vector2(0, -20));
            CreateButton(panelPauzy.transform, "Wyjdz", () => Wyjdz(), new Vector2(0, -80));
        }

        Time.timeScale = 1f;
        if (panelGlowne != null) panelGlowne.SetActive(true);
        if (panelPauzy != null) panelPauzy.SetActive(false);
    }

    GameObject CreatePanel(Transform parent, string name, bool active)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);

        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var img = go.AddComponent<Image>();
        img.color = new Color(0, 0, 0, 0.6f);

        go.SetActive(active);
        return go;
    }

    void CreateButton(Transform parent, string buttonName, UnityAction action, Vector2 anchoredPos)
    {
        var go = new GameObject(buttonName);
        go.transform.SetParent(parent, false);

        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(200, 40);

        var btn = go.AddComponent<Button>();
        var colors = btn.colors;
        colors.normalColor = new Color(0.2f, 0.6f, 1f, 1f);
        colors.highlightedColor = new Color(0.3f, 0.7f, 1f, 1f);
        colors.pressedColor = new Color(0.1f, 0.5f, 0.8f, 1f);
        btn.colors = colors;

        btn.onClick.AddListener(action);

        // Tekst na przycisku
        var textGo = new GameObject("Text");
        textGo.transform.SetParent(go.transform, false);
        var trt = textGo.AddComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        var txt = textGo.AddComponent<Text>();
        txt.text = buttonName;
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = 18;
        txt.alignment = TextAnchor.MiddleCenter;
    }

    void Update()
    {
        if (panelGlowne != null && panelGlowne.activeSelf)
            return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (panelPauzy != null && panelPauzy.activeSelf)
                Wznow();
            else
                Pauza();
        }
    }

    public void StartGry()
    {
        if (panelGlowne != null) panelGlowne.SetActive(false);
        Time.timeScale = 1f;
    }

    public void WczytajGre()
    {
        if (!string.IsNullOrEmpty(nazwaScenyGry))
            SceneManager.LoadScene(nazwaScenyGry);
        else
            StartGry();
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
