using UnityEngine;

[RequireComponent(typeof(Animator))]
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
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        // Jeśli masz starsze Unity niż Unity 6, zamień linearVelocity na velocity
        Vector2 velocity = rb.linearVelocity;
        float speed = velocity.magnitude;

        animator.SetFloat(SpeedHash, speed);

        // Aktualizujemy kierunek tylko wtedy, gdy postać faktycznie się porusza
        if (speed > 0.1f)
        {
            Vector2 direction = velocity.normalized;
            animator.SetFloat(MoveXHash, direction.x);
            animator.SetFloat(MoveYHash, direction.y);
        }
    }
}
