using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Drzwi: po podejściu i wciśnięciu klawisza płynnie zmienia scenę.
/// Ten sam skrypt działa w obie strony (Schodova ↔ Dom), zmienia się tylko konfiguracja.
/// </summary>
public class SceneDoor : MonoBehaviour
{
    public enum InteractKey { Enter, E }

    [Header("Dokąd prowadzą drzwi")]
    [Tooltip("Nazwa sceny, musi być dodana w File > Build Profiles (Build Settings)")]
    public string targetScene = "Dom";
    [Tooltip("ID punktu SpawnPoint w nowej scenie, w którym pojawi się gracz")]
    public string targetSpawnId = "dom_wejscie";

    [Header("Ustawienia")]
    public InteractKey interactKey = InteractKey.Enter;
    [Min(0f)] public float interactDistance = 1.5f;
    [Tooltip("Czas wygaszania i rozjaśniania ekranu (sekundy)")]
    [Min(0f)] public float fadeTime = 0.4f;

    /// <summary>ID punktu startowego w następnej scenie (odczytuje go SpawnPoint).</summary>
    public static string PendingSpawnId;

    Transform player;
    PlayerMovement movement;

    void Update()
    {
        if (MenuManager.IsMenuOrPauseOpen || Time.timeScale == 0f || SceneFader.Busy) return;
        if (!KeyPressed()) return;

        // Ten sam Enter mógł właśnie zamknąć dialog
        if (NPCDialogue.LastClosedFrame == Time.frameCount) return;

        if (player == null) FindPlayer();
        if (player == null) return;

        // Wyłączony ruch = trwa dialog lub minigra
        if (movement != null && !movement.enabled) return;
        if (Vector2.Distance(transform.position, player.position) > interactDistance) return;

        Enter();
    }

    void FindPlayer()
    {
        var playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject == null) return;
        player = playerObject.transform;
        movement = playerObject.GetComponent<PlayerMovement>();
    }

    public void Enter()
    {
        if (!SceneInBuild(targetScene))
        {
            Debug.LogError("SceneDoor: sceny \"" + targetScene +
                           "\" nie ma w Build Settings (File > Build Profiles).", this);
            return;
        }

        if (movement != null) movement.enabled = false;
        PendingSpawnId = targetSpawnId;
        SceneFader.Load(targetScene, fadeTime);
    }

    // Sprawdza listę scen w Build Settings po samej nazwie
    static bool SceneInBuild(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return false;

        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            if (Path.GetFileNameWithoutExtension(path) == sceneName) return true;
        }
        return false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, interactDistance);
    }

    bool KeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb == null) return false;
        return interactKey == InteractKey.E
            ? kb.eKey.wasPressedThisFrame
            : kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
#else
        return interactKey == InteractKey.E
            ? Input.GetKeyDown(KeyCode.E)
            : Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
    }
}
