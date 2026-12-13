using UnityEngine;

[RequireComponent(typeof(AudioSource))]
[RequireComponent(typeof(PlayerMovement))]
[RequireComponent(typeof(Rigidbody2D))]
public class FootstepAudio : MonoBehaviour
{
    [Header("Dźwięki kroków")]
    [SerializeField] private AudioClip[] footstepClips;

    [Header("Ustawienia rytmu i brzmienia")]
    [Tooltip("Co ile sekund ma zagrać kolejny krok przy ciągłym chodzeniu")]
    [SerializeField] private float stepInterval = 0.35f;
    [Tooltip("Minimalna przerwa między krokami (chroni przed efektem karabinu przy spamowaniu klawisza)")]
    [SerializeField] private float minTimeBetweenSteps = 0.22f;
    [Range(0f, 1f)] [SerializeField] private float volume = 0.5f;
    [SerializeField] private float minPitch = 0.9f;
    [SerializeField] private float maxPitch = 1.1f;

    [Header("Płynne wyciszanie (brak trzasków)")]
    [SerializeField] private float fadeOutDuration = 0.08f;

    [Header("Wykrywanie ściany")]
    [SerializeField] private float minMoveThreshold = 0.001f;

    private AudioSource audioSource;
    private PlayerMovement playerMovement;
    private Rigidbody2D rb;
    private Vector2 lastPosition;
    
    private float stepTimer;
    private float cooldownTimer;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        playerMovement = GetComponent<PlayerMovement>();
        rb = GetComponent<Rigidbody2D>();

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
    }

    private void Start()
    {
        lastPosition = rb.position;
    }

    private void FixedUpdate()
    {
        if (MenuManager.IsMenuOrPauseOpen || Time.timeScale == 0f)
{
    if (audioSource.isPlaying) audioSource.Stop();
    return;
}
        if (footstepClips == null || footstepClips.Length == 0) return;

        // Odliczamy czas od ostatniego kroku nawet wtedy, gdy gracz stoi
        if (cooldownTimer > 0f)
        {
            cooldownTimer -= Time.fixedDeltaTime;
        }

        float distanceMoved = Vector2.Distance(rb.position, lastPosition);
        lastPosition = rb.position;

        bool isActuallyWalking = playerMovement.IsMoving && distanceMoved > minMoveThreshold;

        if (isActuallyWalking)
        {
            stepTimer -= Time.fixedDeltaTime;

            // Krok zagra tylko wtedy, gdy minął interwał ORAZ nie trwa cooldown ze spamowania klawisza
            if (stepTimer <= 0f && cooldownTimer <= 0f)
            {
                PlayFootstep();
                stepTimer = stepInterval;
                cooldownTimer = minTimeBetweenSteps;
            }
        }
        else
        {
            if (audioSource.isPlaying)
            {
                float fadeSpeed = (fadeOutDuration > 0f) ? (volume / fadeOutDuration) : 100f;
                audioSource.volume = Mathf.MoveTowards(audioSource.volume, 0f, fadeSpeed * Time.fixedDeltaTime);

                if (audioSource.volume <= 0.001f)
                {
                    audioSource.Stop();
                }
            }
            // Resetujemy timer do 0, ale o bezpieczeństwo dba teraz cooldownTimer!
            stepTimer = 0f;
        }
    }

    private void PlayFootstep()
    {
        audioSource.clip = footstepClips[Random.Range(0, footstepClips.Length)];
        audioSource.volume = volume;
        audioSource.pitch = Random.Range(minPitch, maxPitch);
        audioSource.Play();
    }
}
