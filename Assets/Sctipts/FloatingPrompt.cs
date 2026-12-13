using UnityEngine;

public class FloatingPrompt : MonoBehaviour
{
    [Header("Unoszenie się (Lewitacja)")]
    [Tooltip("Jak wysoko (w jednostkach Unity) dymek faluje w górę i w dół")]
    [SerializeField] private float floatAmplitude = 0.06f;
    [Tooltip("Szybkość falowania")]
    [SerializeField] private float floatFrequency = 3.5f;

    [Header("Animacja pojawiania się (Pop-in)")]
    [Tooltip("Czas wyskoczenia dymku po podejściu gracza w sekundach")]
    [SerializeField] private float popDuration = 0.15f;

    private Vector3 initialLocalPosition;
    private Vector3 targetScale;
    private float popTimer;
    private float randomOffset;

    private void Awake()
    {
        // Zapamiętujemy pozycję i skalę ustawioną przez Ciebie w edytorze
        initialLocalPosition = transform.localPosition;
        targetScale = transform.localScale;

        // Losowe przesunięcie fazy, żeby kilka dymków obok siebie nie falowało identycznie
        randomOffset = Random.Range(0f, Mathf.PI * 2f);
    }

    private void OnEnable()
    {
        // Przy każdym włączeniu dymku (podejściu gracza) resetujemy efekt wyskoczenia
        popTimer = 0f;
        transform.localScale = Vector3.zero;
        transform.localPosition = initialLocalPosition;
    }

    private void Update()
    {
        // 1. Płynne falowanie góra-dół (używamy unscaledTime, żeby działało płynnie)
        float newY = initialLocalPosition.y + Mathf.Sin((Time.time * floatFrequency) + randomOffset) * floatAmplitude;
        transform.localPosition = new Vector3(initialLocalPosition.x, newY, initialLocalPosition.z);

        // 2. Efekt dynamicznego wyskoczenia (Pop-in) z lekkim sprężynowaniem
        if (popTimer < popDuration)
        {
            popTimer += Time.deltaTime;
            float progress = Mathf.Clamp01(popTimer / popDuration);

            // Krzywa "OutBack" (lekko powiększa ponad docelową skalę i wraca)
            float c1 = 1.70158f;
            float c3 = c1 + 1f;
            float easeOutBack = 1f + c3 * Mathf.Pow(progress - 1f, 3f) + c1 * Mathf.Pow(progress - 1f, 2f);

            transform.localScale = targetScale * easeOutBack;
        }
        else
        {
            transform.localScale = targetScale;
        }
    }
}
