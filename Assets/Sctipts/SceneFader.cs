using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Czarne wygaszanie ekranu podczas zmiany sceny. Tworzy się samo, nic nie trzeba dodawać.</summary>
public class SceneFader : MonoBehaviour
{
    public static bool Busy { get; private set; }

    static SceneFader instance;
    Image overlay;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Busy = false;
        instance = null;
    }

    public static void Load(string scene, float fadeTime)
    {
        if (Busy) return;
        if (instance == null) instance = Create();
        instance.StartCoroutine(instance.Run(scene, fadeTime));
    }

    static SceneFader Create()
    {
        var go = new GameObject("SceneFader");
        DontDestroyOnLoad(go);

        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200; // nad menu (100) i dialogiem (50)

        var fader = go.AddComponent<SceneFader>();

        var imageObject = new GameObject("Overlay", typeof(RectTransform));
        imageObject.transform.SetParent(go.transform, false);
        var rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        fader.overlay = imageObject.AddComponent<Image>();
        fader.SetAlpha(0f);
        return fader;
    }

    IEnumerator Run(string scene, float fadeTime)
    {
        Busy = true;
        yield return Fade(0f, 1f, fadeTime);

        AsyncOperation load = SceneManager.LoadSceneAsync(scene);
        while (!load.isDone) yield return null;
        yield return null; // jedna klatka na ustawienie gracza i kamery

        if (!string.IsNullOrEmpty(SceneDoor.PendingSpawnId))
        {
            Debug.LogWarning("SceneFader: w scenie \"" + scene + "\" nie ma SpawnPoint o ID \"" +
                             SceneDoor.PendingSpawnId + "\".");
            SceneDoor.PendingSpawnId = null;
        }

        yield return Fade(1f, 0f, fadeTime);
        Busy = false;
    }

    IEnumerator Fade(float from, float to, float time)
    {
        float t = 0f;
        while (t < time)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(from, to, t / time));
            yield return null;
        }
        SetAlpha(to);
    }

    void SetAlpha(float alpha)
    {
        overlay.color = new Color(0f, 0f, 0f, alpha);
    }
}
