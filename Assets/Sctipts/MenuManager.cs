using UnityEngine;
using UnityEngine.SceneManagement;
using OneHundredDays.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class MenuManager : MonoBehaviour
{
    [Header("Podepnij swoje panele ze sceny")]
    public GameObject panelGlowne;
    public GameObject panelPauzy;

    [Header("Ustawienia")]
    public string nazwaScenyGry = ""; // puste = zostajemy na obecnej scenie

    public static bool IsMenuOrPauseOpen =>
        (instance != null) &&
        ((instance.panelGlowne != null && instance.panelGlowne.activeSelf) ||
         (instance.panelPauzy != null && instance.panelPauzy.activeSelf));

    static MenuManager instance;

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;

        Time.timeScale = 1f;
        if (panelGlowne != null) panelGlowne.SetActive(true);
        if (panelPauzy != null) panelPauzy.SetActive(false);
    }

    void Update()
    {
        if (OneHundredDays.Core.ObstacleManager.Active) return;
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

        if (GameManager.Instance != null && GameManager.Instance.State == null)
        {
            GameManager.Instance.StartNewGame();
        }
    }

    public void WczytajGre()
    {
        var manager = GameManager.Instance;
        if (!manager) manager = new GameObject("GameManager").AddComponent<GameManager>();
        manager.ContinueGame();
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
