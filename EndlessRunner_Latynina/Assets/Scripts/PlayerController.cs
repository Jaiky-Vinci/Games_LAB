using UnityEngine;

/// <summary>
/// Контроллер персонажа: проверка касания земли и прыжок по тапу/клику.
/// </summary>
public class PlayerController : MonoBehaviour
{
    [SerializeField] private float jumpForce = 12f;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundRadius = 0.15f;
    [SerializeField] private LayerMask groundLayer;

    private Rigidbody2D rb;
    private bool isGrounded;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void FixedUpdate()
    {
        // Проверяем, стоит ли персонаж на земле, через круг в ногах игрока
        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundRadius, groundLayer);
    }

    private void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsRunning) return;

        // Прыжок по тапу/клику, только если персонаж на земле
        if (isGrounded && Input.GetMouseButtonDown(0))
        {
            rb.velocity = new Vector2(0f, jumpForce);
        }
    }
}
