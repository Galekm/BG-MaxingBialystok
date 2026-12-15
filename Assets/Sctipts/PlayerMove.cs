using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Ruch postaci w grze 2D z widokiem z góry w 8 kierunkach (WASD / strzałki), ze stałą prędkością.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Ruch")]
    [Min(0f)] public float moveSpeed = 4f;

    [Header("Opcje")]
    [Tooltip("Wyłączone = pełny ruch w 8 kierunkach (również po skosie)")]
    public bool fourDirectionsOnly = false;
    [Tooltip("Wyłączone, ponieważ masz osobne animacje na lewo i prawo")]
    public bool flipSprite = false;

    /// <summary>Ostatni kierunek ruchu (przydatny do animacji i interakcji).</summary>
    public Vector2 FacingDirection { get; private set; } = Vector2.down;
    public bool IsMoving => input != Vector2.zero;

    Rigidbody2D body;
    SpriteRenderer sprite;
    Vector2 input;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        sprite = GetComponentInChildren<SpriteRenderer>();

        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
    }

        void Update()
    {
        if (MenuManager.IsMenuOrPauseOpen || PhoneSlideUI.IsPhoneOpen || Time.timeScale == 0f)
        {
            input = Vector2.zero;
            return;
        }

        input = ReadInput();

        if (input == Vector2.zero) return;

        FacingDirection = input;

        if (flipSprite && sprite != null && input.x != 0f)
            sprite.flipX = input.x < 0f;
    }


    void FixedUpdate()
    {
        SetVelocity(input * moveSpeed);
    }

    void OnDisable()
    {
        input = Vector2.zero;
        if (body != null) SetVelocity(Vector2.zero);
    }

    void SetVelocity(Vector2 value)
    {
#if UNITY_6000_0_OR_NEWER
        body.linearVelocity = value;
#else
        body.velocity = value;
#endif
    }

    Vector2 ReadInput()
    {
        Vector2 move = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb == null) return move;

        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
#else
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move.x -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move.x += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move.y -= 1f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move.y += 1f;
#endif

        if (fourDirectionsOnly && move.x != 0f) move.y = 0f;

        // Normalizacja sprawia, że postać idzie po skosie dokładnie z tą samą prędkością co na wprost
        return move.normalized;
    }
}
