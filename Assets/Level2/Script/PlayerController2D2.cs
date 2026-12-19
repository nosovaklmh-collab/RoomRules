using UnityEngine;

public class PlayerController2D2 : MonoBehaviour
{
    public float moveSpeed = 4f;
    public float jumpForce = 7f;
    public LayerMask groundLayer;
    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;
    public Animator animator;
    public RoomRuleManager2 ruleManager;
    public Transform visualRoot;

    private Rigidbody2D rb;
    private bool isGrounded;
    private float facingDirection = 1f;
    private float jumpBuffer = 0f;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        float move = Input.GetAxisRaw("Horizontal");
        if (move == 0f) move = TouchInput3.Horizontal;
        rb.linearVelocity = new Vector2(move * moveSpeed, rb.linearVelocity.y);

        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);

        if (Input.GetKeyDown(KeyCode.Space) || TouchInput3.jumpDown) jumpBuffer = 0.2f;
        TouchInput3.jumpDown = false;
        jumpBuffer -= Time.deltaTime;

        if (isGrounded && jumpBuffer > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            jumpBuffer = 0f;
        }

        animator.SetBool("IsJumping", !isGrounded);
        animator.SetFloat("Speed", Mathf.Abs(move));

        if (move > 0) facingDirection = 1f;
        else if (move < 0) facingDirection = -1f;

        bool inverted = (ruleManager != null && ruleManager.isInverted);

        Vector3 scale = visualRoot.localScale;
        scale.x = -facingDirection * Mathf.Abs(scale.x);
        scale.y = inverted ? -Mathf.Abs(scale.y) : Mathf.Abs(scale.y);
        visualRoot.localScale = scale;

        Vector3 visualPos = visualRoot.localPosition;
        visualPos.y = inverted ? 0.2f : 0f;
        visualRoot.localPosition = visualPos;
    }
}