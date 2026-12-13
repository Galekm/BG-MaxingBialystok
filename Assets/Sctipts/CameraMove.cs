using UnityEngine;

[RequireComponent(typeof(Camera))]
public class Move : MonoBehaviour
{
    [Header("Cel")]
    [Tooltip("Puste = obiekt z tagiem Player")]
    public Transform target;
    public Vector2 offset = Vector2.zero;

    [Header("Ruch kamery")]
    [Tooltip("0 = kamera sztywno przyklejona do gracza")]
    [Min(0f)] public float smoothTime = 0.15f;

    [Header("Przybliżenie")]
    [Tooltip("Mniejsza wartość = bliżej. Wyłącz przy Pixel Perfect Camera")]
    public bool overrideZoom = true;
    [Min(0.1f)] public float orthographicSize = 4f;

    [Header("Granice mapy")]
    public bool useBounds = false;
    public Vector2 minBounds = new Vector2(-12f, -10f);
    public Vector2 maxBounds = new Vector2(12f, 10f);

    Camera cam;
    Vector3 velocity;

    void Awake()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = true;
    }

    void Start()
    {
        if (target == null)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
        }

        if (target == null)
        {
            Debug.LogWarning("CameraFollow: brak celu. Przypisz gracza w Inspectorze.", this);
            return;
        }

        ApplyZoom();
        transform.position = DesiredPosition(); // bez "dojazdu" na starcie
    }

    void LateUpdate()
    {
        if (target == null) return;

        ApplyZoom();
        Vector3 desired = DesiredPosition();

        transform.position = smoothTime > 0f
            ? Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime)
            : desired;
    }

    void ApplyZoom()
    {
        if (overrideZoom) cam.orthographicSize = orthographicSize;
    }

    Vector3 DesiredPosition()
    {
        Vector2 pos = (Vector2)target.position + offset;

        if (useBounds)
        {
            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;
            pos.x = ClampAxis(pos.x, minBounds.x, maxBounds.x, halfWidth);
            pos.y = ClampAxis(pos.y, minBounds.y, maxBounds.y, halfHeight);
        }

        return new Vector3(pos.x, pos.y, -10f);
    }

    static float ClampAxis(float value, float min, float max, float half)
    {
        // Mapa mniejsza niż widok: wyśrodkuj
        if (max - min <= half * 2f) return (min + max) * 0.5f;
        return Mathf.Clamp(value, min + half, max - half);
    }

    void OnDrawGizmosSelected()
    {
        if (!useBounds) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube((minBounds + maxBounds) * 0.5f, maxBounds - minBounds);
    }
}