using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(PlayerMovement))]
[RequireComponent(typeof(Rigidbody2D))]
public class FootstepDust : MonoBehaviour
{
    [Header("Referencje")]
    [SerializeField] private ParticleSystem dustParticles;
    [SerializeField] private Transform feetPoint;

    [Header("Wykrywanie podłoża i widoczność")]
    [SerializeField] private LayerMask groundLayer = ~0;
    [SerializeField] private float checkRadius = 0.2f;
    [Tooltip("Jak mocno kurz ma odcinać się od koloru podłogi (0.25 - 0.45 działa najlepiej)")]
    [Range(0f, 0.8f)] [SerializeField] private float contrastStrength = 0.35f;
    [Range(0f, 1f)] [SerializeField] private float dustAlpha = 0.9f;
    [SerializeField] private Color fallbackColor = new Color(0.9f, 0.9f, 0.9f, 0.85f);

    [Header("Częstotliwość i gęstość")]
    [SerializeField] private float spawnInterval = 0.1f;
    [SerializeField] private int particlesPerStep = 7;
    [SerializeField] private float minMoveThreshold = 0.001f;

    private PlayerMovement playerMovement;
    private Rigidbody2D rb;
    private Vector2 lastPosition;
    private float spawnTimer;

    private readonly Collider2D[] hitColliders = new Collider2D[8];

    private void Awake()
    {
        playerMovement = GetComponent<PlayerMovement>();
        rb = GetComponent<Rigidbody2D>();

        if (feetPoint == null)
            feetPoint = transform;
    }

    private void Start()
    {
        lastPosition = rb.position;
    }

    private void FixedUpdate()
    {
        if (dustParticles == null || Time.timeScale == 0f) return;

        float distanceMoved = Vector2.Distance(rb.position, lastPosition);
        lastPosition = rb.position;

        bool isActuallyWalking = playerMovement.IsMoving && distanceMoved > minMoveThreshold;

        if (isActuallyWalking)
        {
            spawnTimer -= Time.fixedDeltaTime;

            if (spawnTimer <= 0f)
            {
                SpawnDust();
                spawnTimer = spawnInterval;
            }
        }
        else
        {
            spawnTimer = 0.03f;
        }
    }

    private void SpawnDust()
    {
        dustParticles.transform.position = feetPoint.position;

        var main = dustParticles.main;
        main.startColor = GetSurfaceColor();

        dustParticles.Emit(particlesPerStep);
    }

    private Color GetSurfaceColor()
    {
        int count = Physics2D.OverlapCircleNonAlloc(feetPoint.position, checkRadius, hitColliders, groundLayer);

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = hitColliders[i];
            if (hit.gameObject == gameObject) continue;

            if (hit.TryGetComponent(out GroundSurface surface))
            {
                return MakeVisibleAgainstGround(surface.dustColor);
            }

            if (hit.TryGetComponent(out SpriteRenderer sr))
            {
                return MakeVisibleAgainstGround(sr.color);
            }

            if (hit.TryGetComponent(out Tilemap tilemap))
            {
                return MakeVisibleAgainstGround(tilemap.color);
            }
        }

        return fallbackColor;
    }

    private Color MakeVisibleAgainstGround(Color baseColor)
    {
        // Jeśli podłoga jest bardzo jasna (np. > 0.75), przyciemniamy kurz; w przeciwnym razie wyraźnie rozjaśniamy
        Color target = (baseColor.grayscale > 0.75f) ? Color.black : Color.white;
        Color contrasted = Color.Lerp(baseColor, target, contrastStrength);
        contrasted.a = dustAlpha;
        return contrasted;
    }
}
