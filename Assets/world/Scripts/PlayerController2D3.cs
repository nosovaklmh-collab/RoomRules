using UnityEngine;

public class PlayerController2D3 : MonoBehaviour
{
    public float moveSpeed = 4f;
    public float jumpForce = 5f;
    public LayerMask groundLayer;
    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;
    public Animator animator;
    public RoomRuleManager2 ruleManager;
    public Transform visualRoot;

    private Rigidbody2D rb;
    private Collider2D col;
    private bool isGrounded;
    private float facingDirection = 1f;
    private float jumpBuffer = 0f;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
    }

    void Update()
    {
        float move = Input.GetAxisRaw("Horizontal");
        if (move == 0f) move = TouchInput3.Horizontal;

        float dir = rb.gravityScale < 0f ? -1f : 1f; // -1 = ходим по потолку

        rb.linearVelocity = new Vector2(move * moveSpeed, rb.linearVelocity.y);

        Vector2 check = groundCheck.position;
        if (dir < 0f)
        {
            float cy = col.bounds.center.y;
            check.y = 2f * cy - check.y; // проверка «земли» зеркально, сверху
        }
        isGrounded = Physics2D.OverlapCircle(check, groundCheckRadius, groundLayer);

        if (Input.GetKeyDown(KeyCode.Space) || TouchInput3.jumpDown) jumpBuffer = 0.2f;
        TouchInput3.jumpDown = false;
        jumpBuffer -= Time.deltaTime;

        if (isGrounded && jumpBuffer > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce * dir);
            jumpBuffer = 0f;
        }

        if (animator != null)
        {
            animator.SetBool("IsJumping", !isGrounded);
            animator.SetFloat("Speed", Mathf.Abs(move));
        }

        if (move > 0) facingDirection = 1f;
        else if (move < 0) facingDirection = -1f;

        if (visualRoot != null)
        {
            Vector3 scale = visualRoot.localScale;
            scale.x = -facingDirection * Mathf.Abs(scale.x);
            scale.y = dir < 0f ? -Mathf.Abs(scale.y) : Mathf.Abs(scale.y);
            visualRoot.localScale = scale;

            Vector3 vp = visualRoot.localPosition;
            vp.y = dir < 0f ? 0.2f : 0f;
            visualRoot.localPosition = vp;
        }
    }
}