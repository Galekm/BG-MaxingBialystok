using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerAnimator : MonoBehaviour
{
    private Animator animator;
    private Rigidbody2D rb;

    private static readonly int MoveXHash = Animator.StringToHash("MoveX");
    private static readonly int MoveYHash = Animator.StringToHash("MoveY");
    private static readonly int SpeedHash = Animator.StringToHash("Speed");

    private void Awake()
    {
        // Szuka Animatora na obiekcie Player LUB na jego dziecku (np. obiekcie z grafiką)
        animator = GetComponentInChildren<Animator>();
        rb = GetComponent<Rigidbody2D>();

        if (animator == null)
        {
            Debug.LogError("[PlayerAnimator] Brak komponentu Animator na graczu ani jego dzieciach!");
        }
    }

    private void Update()
    {
        if (animator == null) return;

#if UNITY_6000_0_OR_NEWER
        Vector2 velocity = rb.linearVelocity;
#else
        Vector2 velocity = rb.velocity;
#endif
        float speed = velocity.magnitude;
        animator.SetFloat(SpeedHash, speed);

        // Aktualizujemy kierunek w Blend Tree tylko podczas ruchu
        if (speed > 0.1f)
        {
            Vector2 direction = velocity.normalized;
            animator.SetFloat(MoveXHash, direction.x);
            animator.SetFloat(MoveYHash, direction.y);
        }
    }
}
